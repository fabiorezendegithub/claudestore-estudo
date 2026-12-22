#Requires -Version 7.3
<#
  Roteiro 8.5 (mudança impedir-exclusao-categoria-com-lancamentos): falha inesperada na exclusão de
  categoria, com o banco do Docker parado e a API no ar.

  Como rodar (na raiz do repositório, com a aplicação já no ar):
      pwsh -File estudo/d10/roteiro-8.5-falha-inesperada.ps1

  ATENÇÃO: o script PARA o PostgreSQL por alguns segundos (docker compose stop postgres) e o religa no
  finally (docker compose start postgres), mesmo se algo falhar. Só usa stop e start desse serviço, que
  não apagam contêiner, rede nem volume. Se o terminal for fechado à força no meio, o finally pode não
  rodar; o conserto é, na raiz do repositório:
      docker compose start postgres

  O SQL é somente leitura (SELECT). Cria um usuário de teste novo a cada execução; a conta e os dados
  ficam no banco local. Senha e cookie existem apenas em memória.

  Por que o pedido chega ao handler com o banco parado: o cookie é validado sem banco. O Identity só
  relê o usuário no banco quando o cookie tem mais de 30 minutos (ValidationInterval padrão, não
  alterado no projeto), e aqui o login é feito segundos antes. O registro do IFailureLog, com o
  CategoryHandler.DeleteAsync na pilha, confirma isso em execução.

  O log é lido ANTES de religar o banco, para a espera do religamento não se misturar à evidência.
  E-mail no restante do log NÃO é falha do script: é resultado destacado, para decisão do PO (1.4).
  E-mail no registro do IFailureLog é falha (spec, "Registro de falha sem dados pessoais").

  Evidência: estudo/d10/roteiro-8.5-resultado.md (sobrescrita a cada execução).
  Saída: 0 se todas as verificações passarem; 1 caso contrário.
#>

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$PSNativeCommandUseErrorActionPreference = $false
$PSNativeCommandArgumentPassing = 'Standard'
# psql e docker logs escrevem em UTF-8; sem isto, os acentos chegam corrompidos.
[Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)
$OutputEncoding = [System.Text.UTF8Encoding]::new($false)

$ApiUrl = 'http://localhost:5500'
$ApiContainer = 'claudestore-api'
$DbContainer = 'claudestore-postgres'
$DbService = 'postgres'   # nome do serviço no docker-compose.yml
$ComposeFile = Join-Path (Split-Path (Split-Path $PSScriptRoot)) 'docker-compose.yml'
$ResultPath = Join-Path $PSScriptRoot 'roteiro-8.5-resultado.md'
$FailureLogCategory = 'ClaudeStore.Api.Common.Logging.FailureLog'
$FailureMessage = 'Não foi possível remover a categoria'
$EmailPattern = '[A-Za-z0-9._%+\-]+@[A-Za-z0-9\-]+(?:\.[A-Za-z0-9\-]+)+'
$Withdraw = 2   # ETransactionType.Withdraw

$Evidence = [System.Text.StringBuilder]::new()
$Summary = [System.Collections.Generic.List[string]]::new()
$script:Failures = 0
$script:Checks = 0
$script:CurrentCase = 'Preparação'
$script:EmailFinding = 'não verificado (a execução parou antes)'
$script:StopRequested = $false
$email = $null
$session = $null

#region Saída e evidência

# As marcas daqui são diferentes do "***" do IFailureLog, para a evidência mostrar quem mascarou.
function Hide-Sensitive([string] $Text) {
    $Text = $Text -replace 'roteiro85-[0-9a-f]+@teste\.local', '(e-mail do usuário de teste)'
    $Text = $Text -replace $EmailPattern, '(e-mail oculto pelo roteiro)'
    $Text = $Text -replace '(?i)\b(Host|Server|Username|User Id|Password|Pwd)\s*=\s*[^;\s]+', '$1=(oculto)'
    $Text = $Text -replace "tcp://[^'\s]+", 'tcp://(oculto)'
    $Text -replace '\b[A-Za-z0-9.\-]+:5432\b', '(servidor do banco)'
}

function Add-Line([string] $Text = '') {
    [void] $Evidence.AppendLine((Hide-Sensitive $Text))
}

function Add-Block([string] $Title, [string] $Content, [string] $Language = 'json') {
    Add-Line "**$Title**"
    Add-Line
    Add-Line "``````$Language"
    Add-Line ($(if ($Content) { $Content } else { '(nenhuma linha)' }))
    Add-Line '```'
    Add-Line
}

function Start-Case([string] $Title) {
    $script:CurrentCase = $Title
    Add-Line "## $Title"
    Add-Line
    Write-Host "`n== $Title"
}

function Test-Check([string] $Name, [bool] $Ok, [string] $Detail = '') {
    $script:Checks++
    $mark = if ($Ok) { 'OK' } else { 'FALHOU' }
    if (-not $Ok) {
        $script:Failures++
        $Summary.Add("$($script:CurrentCase): $Name")
    }
    $suffix = if ($Detail -and -not $Ok) { " ($Detail)" } else { '' }
    Add-Line "- ${mark}: $Name$suffix"
    Write-Host (Hide-Sensitive "  ${mark}: $Name$suffix") -ForegroundColor ($(if ($Ok) { 'Green' } else { 'Red' }))
}

function Add-Failure([string] $Message) {
    $script:Failures++
    $Summary.Add($Message)
    Add-Line
    Add-Line "- FALHOU: $Message"
    Add-Line
    Write-Host (Hide-Sensitive "FALHOU: $Message") -ForegroundColor Red
}

function Format-YesNo([bool] $Value) { if ($Value) { 'SIM' } else { 'não' } }

#endregion

#region API

function Invoke-Api {
    param([string] $Method, [string] $Path, $Body, $WebSession, [int] $TimeoutSec = 30)

    $parameters = @{
        Method             = $Method
        Uri                = "$ApiUrl$Path"
        # Faz o Identity responder 401 em vez de redirecionar se o cookie faltar.
        Headers            = @{ 'X-Requested-With' = 'XMLHttpRequest' }
        SkipHttpErrorCheck = $true
        TimeoutSec         = $TimeoutSec
    }
    if ($null -ne $WebSession) { $parameters.WebSession = $WebSession }
    if ($null -ne $Body) {
        $parameters.ContentType = 'application/json; charset=utf-8'
        $parameters.Body = [System.Text.Encoding]::UTF8.GetBytes(($Body | ConvertTo-Json -Compress))
    }
    Invoke-WebRequest @parameters
}

function Assert-Status($Response, [int] $Expected, [string] $Action) {
    if ([int] $Response.StatusCode -ne $Expected) {
        throw "Falha ao ${Action}: status $($Response.StatusCode) (esperado $Expected). Corpo: $($Response.Content)"
    }
}

function New-Category([string] $Title) {
    $response = Invoke-Api -Method Post -Path '/v1/categories' -WebSession $session `
        -Body @{ title = $Title; description = 'Criada pelo roteiro 8.5' }
    Assert-Status $response 201 "criar a categoria $Title"
    [long] (($response.Content | ConvertFrom-Json).data.id)
}

# Amount sempre positivo no pedido: para saque (Withdraw) a API grava o valor negativo.
function New-Transaction([long] $CategoryId, [string] $Title, [decimal] $Amount) {
    $response = Invoke-Api -Method Post -Path '/v1/transactions' -WebSession $session -Body @{
        title = $Title; amount = $Amount; type = $Withdraw; paidOrReceivedAt = $null; categoryId = $CategoryId
    }
    Assert-Status $response 201 "criar o lançamento $Title"
}

# Hora do servidor da API, em UTC, pelo cabeçalho Date (precisão de 1 segundo). O contêiner do banco,
# usado como relógio nos outros roteiros, está parado durante os pedidos.
function Get-ServerDate($Response) {
    [DateTimeOffset]::Parse("$($Response.Headers['Date'])", [cultureinfo]::InvariantCulture).UtcDateTime
}

#endregion

#region Banco (somente SELECT)

# O SQL vai por stdin; usuário e banco vêm das variáveis do próprio contêiner.
function Invoke-Sql([string] $Sql) {
    $output = $Sql | docker exec -i $DbContainer sh -c 'psql -X -q -A -t -v ON_ERROR_STOP=1 -U $POSTGRES_USER -d $POSTGRES_DB' 2>&1
    if ($LASTEXITCODE -ne 0) {
        throw "A consulta SQL falhou (código $LASTEXITCODE): $(($output | ForEach-Object { "$_" }) -join ' ')"
    }
    @($output | ForEach-Object { "$_" } | Where-Object { $_.Trim() })
}

# TODAS as categorias e lançamentos do usuário de teste. O e-mail é gerado pelo próprio script
# (letras, dígitos, "-", "@" e "."), por isso pode ser interpolado no SQL.
function Get-Snapshot {
    [pscustomobject] @{
        Categories   = @(Invoke-Sql @"
SELECT row_to_json(t) FROM (
    SELECT "Id", "Title", "Description", "UserId", "CreatedAtUtc", "UpdateAtUtc"
    FROM "Category" WHERE "UserId" = '$email' ORDER BY "Id") t;
"@)
        Transactions = @(Invoke-Sql @"
SELECT row_to_json(t) FROM (
    SELECT "Id", "Title", "Type", "Amount", "PaidOrReceivedAt", "CategoryId", "UserId", "CreatedAtUtc", "UpdateAtUtc"
    FROM "Transaction" WHERE "UserId" = '$email' ORDER BY "Id") t;
"@)
    }
}

function Add-Snapshot([string] $Title, $Snapshot) {
    Add-Block "$Title - tabela ""Category"" (todas do usuário)" ($Snapshot.Categories -join "`n")
    Add-Block "$Title - tabela ""Transaction"" (todos do usuário)" ($Snapshot.Transactions -join "`n")
}

#endregion

#region Contêineres (só stop e start do serviço do banco)

function Invoke-ComposeDb([ValidateSet('stop', 'start')] [string] $Verb) {
    $output = docker compose -f $ComposeFile $Verb $DbService 2>&1
    if ($LASTEXITCODE -ne 0) {
        throw "docker compose $Verb $DbService falhou (código $LASTEXITCODE): $(($output | ForEach-Object { "$_" }) -join ' ')"
    }
}

function Get-ContainerField([string] $Container, [string] $Format) {
    $value = docker inspect -f $Format $Container 2>&1
    if ($LASTEXITCODE -ne 0) { throw "Não foi possível inspecionar o contêiner $Container." }
    "$value".Trim()
}

# Religa e espera, por até 90 s, o banco responder e a API consultá-lo três vezes seguidas: o pool do
# Npgsql ainda pode ter conexões derrubadas, que falham uma vez cada. Devolve o erro, ou $null.
function Restore-Database {
    try {
        Write-Host '  religando o banco (docker compose start postgres)...'
        Invoke-ComposeDb 'start'
        $watch = [System.Diagnostics.Stopwatch]::StartNew()
        $inARow = 0
        while ($watch.Elapsed.TotalSeconds -lt 90) {
            try {
                $null = Invoke-Sql 'SELECT 1;'
                # Sem sessão (falha na preparação), basta o banco responder.
                if ($null -eq $session) { return $null }
                $list = Invoke-Api -Method Get -Path '/v1/categories' -WebSession $session
                $inARow = if ([int] $list.StatusCode -eq 200) { $inARow + 1 } else { 0 }
                if ($inARow -ge 3) { return $null }
            }
            catch { $inARow = 0 }
            Start-Sleep -Milliseconds 500
        }
        'o banco foi religado, mas a aplicação não voltou a consultá-lo em 90 s'
    }
    catch { $_.Exception.Message }
}

#endregion

#region Log da API

# Um bloco vai da linha "nivel: Categoria[evento]" até a próxima linha desse tipo.
function Get-LogBlocks([string[]] $Lines) {
    $current = $null
    foreach ($line in $Lines) {
        if ($line -match '^(trce|dbug|info|warn|fail|crit): (\S+)\[(\d+)\]') {
            if ($current) { $current }
            $current = [pscustomobject] @{
                Level = $Matches[1]; Category = $Matches[2]; Event = $Matches[3]
                Lines = [System.Collections.Generic.List[string]]::new()
            }
        }
        if ($current) { $current.Lines.Add($line) }
    }
    if ($current) { $current }
}

function Test-HasEmail([string] $Text) { $Text -match $EmailPattern }
# Só a parte antes do "@": acha o usuário de teste mesmo se o "@" vier codificado.
function Test-HasTestUser([string] $Text) { $Text.Contains($email.Split('@')[0]) }

# Tipo e mensagem da exceção e das exceções internas, sem as linhas de pilha.
function Get-InnerLines([object[]] $Blocks) {
    @($Blocks | ForEach-Object { $_.Lines } | Where-Object { $_ -match '^\s*---> ' } |
            ForEach-Object { $_.Trim() } | Sort-Object -Unique)
}

# Confere um registro de falha com o pedido que o gerou. EfBlocks: erros do EF gravados logo antes.
function Test-FailureRecord($Record, $Request, [object[]] $EfBlocks) {
    # Record.Lines[0] é o cabeçalho; o console do .NET recua a mensagem em 6 espaços.
    $text = (@($Record.Lines | Select-Object -Skip 1) -replace '^ {6}', '') -join "`n"
    $pattern = '(?s)^Registro de falha\. Data e hora \(UTC\): (?<when>\S+); categoria: (?<category>\d+); usuário: (?<user>\d+); erro completo: (?<error>.+)$'
    $match = [regex]::Match($text.Trim(), $pattern)
    Test-Check 'o registro tem só os campos data e hora, categoria, usuário e erro completo' $match.Success
    if (-not $match.Success) { return }

    $when = $match.Groups['when'].Value
    $parsed = [DateTimeOffset]::MinValue
    $isUtc = $when.EndsWith('Z') -and
        [DateTimeOffset]::TryParse($when, [cultureinfo]::InvariantCulture, [System.Globalization.DateTimeStyles]::None, [ref] $parsed)
    Test-Check 'data e hora em UTC (sufixo Z)' $isUtc "lida: $when"
    # Folga de 2 s: o cabeçalho Date tem precisão de 1 s e o Kestrel o atualiza uma vez por segundo.
    Test-Check 'data e hora entre o início e o fim do pedido, pelo relógio do servidor' (
        $isUtc -and $parsed.UtcDateTime -ge $Request.StartedAt.AddSeconds(-2) -and $parsed.UtcDateTime -le $Request.EndedAt.AddSeconds(2)) `
        "registro: $when; pedido: $($Request.StartedAt.ToString('O')) a $($Request.EndedAt.ToString('O'))"
    Test-Check "identificador da categoria igual a $($Request.CategoryId)" ([long] $match.Groups['category'].Value -eq $Request.CategoryId)
    Test-Check "identificador do usuário igual ao Id numérico lido por SELECT ($userNumericId)" (
        [long] $match.Groups['user'].Value -eq $userNumericId) "lido: $($match.Groups['user'].Value)"

    $errorLines = @($match.Groups['error'].Value -split "`n" | Where-Object { $_.Trim() })
    $inner = @($errorLines | Where-Object { $_ -match '^\s*---> ' })
    $innerEnd = @($errorLines | Where-Object { $_ -match 'End of inner exception stack trace' })
    Test-Check 'erro completo começa pelo tipo e pela mensagem da exceção' ($errorLines[0] -match '^[\w.`+]+(Exception|Error)\b.*: \S')
    # ToString() termina no método que capturou a exceção: se for a última linha, a pilha não foi cortada.
    Test-Check 'erro completo termina na pilha em CategoryHandler.DeleteAsync (sem corte; o pedido chegou ao handler)' (
        $errorLines[-1] -match '^\s+at ClaudeStore\.Api\.Handlers\.CategoryHandler\.DeleteAsync\(')
    # Nem toda exceção escreve o marcador de fim: ExternalException (base de DbException, portanto de
    # NpgsqlException) sobrescreve ToString() e não o grava para a própria exceção interna. Ela se
    # reconhece pelo "(0x........)" no cabeçalho. O esperado é um fim por exceção que tem interna e não
    # é desse tipo.
    $headers = @($errorLines[0]) + $inner
    $expectedEnd = @($headers | Select-Object -SkipLast 1 | Where-Object { $_ -notmatch '\(0x[0-9A-Fa-f]{8}\)' }).Count
    Test-Check 'cada exceção interna do erro completo está inteira (início e fim)' ($innerEnd.Count -eq $expectedEnd) "inícios: $($inner.Count); fins: $($innerEnd.Count); fins esperados: $expectedEnd"
    $missing = @(Get-InnerLines $EfBlocks | Where-Object { ($errorLines | ForEach-Object Trim) -cnotcontains $_ })
    Test-Check 'as exceções internas vistas pelo EF Core neste pedido estão no erro completo' ($missing.Count -eq 0) ($missing -join ' | ')
    Test-Check 'registro de falha sem nenhum e-mail' (-not (Test-HasEmail $text) -and -not (Test-HasTestUser $text))

    Add-Line
    Add-Line "Exceções internas no erro completo: $($inner.Count). Trechos trocados por ``***`` pelo IFailureLog: $([regex]::Matches($text, '\*\*\*').Count)."
    Add-Line
    $kept = @($Record.Lines | Where-Object { $_ -notmatch '^\s+at ' -or $_ -match 'CategoryHandler\.DeleteAsync' })
    Add-Block "Registro de falha ($($Record.Lines.Count - $kept.Count) linha(s) de pilha omitida(s) só na evidência)" ($kept -join "`n") 'text'
}

#endregion

#region Pedido com o banco parado

function Invoke-FailedDelete([long] $CategoryId, [string] $Title) {
    Start-Case "DELETE com o banco parado: categoria ""$Title"""
    $startedAt = Get-ServerDate (Invoke-Api -Method Get -Path '/')
    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    $response = Invoke-Api -Method Delete -Path "/v1/categories/$CategoryId" -WebSession $session -TimeoutSec 90
    $watch.Stop()
    $status = [int] $response.StatusCode

    Add-Line "**Pedido:** ``DELETE /v1/categories/$CategoryId`` - **status da resposta:** $status - tempo: $([Math]::Round($watch.Elapsed.TotalSeconds, 1)) s"
    Add-Line
    Add-Block 'Corpo da resposta (bruto)' $response.Content

    $body = try { $response.Content | ConvertFrom-Json } catch { $null }
    $properties = if ($body) { (@($body.PSObject.Properties.Name) | Sort-Object) -join ',' } else { '' }
    Test-Check 'status da resposta 500' ($status -eq 500) "recebido: $status"
    Test-Check 'campo code igual a 500' ($body.code -eq 500) "recebido: $($body.code)"
    Test-Check "mensagem exatamente '$FailureMessage' (texto fixo da API)" ($body.message -ceq $FailureMessage) "recebida: $($body.message)"
    Test-Check 'corpo só com os campos code, data, errors e message' ($properties -ceq 'code,data,errors,message') "campos: $properties"
    Test-Check 'campos data e errors nulos' ($null -ne $body -and $null -eq $body.data -and $null -eq $body.errors)
    Test-Check 'corpo sem texto de exceção, pilha ou mensagem do banco' (
        $response.Content -notmatch '(?i)exception|stack ?trace|npgsql|postgres|57P0\d|refused|terminating|transient|failed to connect|socket|name or service|timeout|\bat (ClaudeStore|Microsoft|System)\.')
    Add-Line

    [pscustomobject] @{ CategoryId = $CategoryId; Title = $Title; StartedAt = $startedAt; EndedAt = Get-ServerDate $response }
}

function Test-ApiLog([object[]] $Requests, [string] $Since) {
    Start-Case 'Registro de falha e log da API com o banco parado'
    Start-Sleep -Seconds 2   # o logger de console grava de forma assíncrona
    $lines = @(docker logs --since $Since $ApiContainer 2>&1 | ForEach-Object { "$_" -replace '\x1b\[[0-9;]*m', '' })
    $exitCode = $LASTEXITCODE
    $text = $lines -join "`n"
    Add-Line "Comando: ``docker logs --since $Since $ApiContainer``, lido antes de religar o banco. Linhas: $($lines.Count). Só os trechos relevantes são copiados."
    Add-Line
    Test-Check 'leitura do log teve código 0' ($exitCode -eq 0)

    $errors = @(Get-LogBlocks $lines | Where-Object { $_.Level -in 'fail', 'crit' })
    $records = @($errors | Where-Object Category -CEQ $FailureLogCategory)
    Test-Check "exatamente um registro de falha por pedido ($($Requests.Count))" ($records.Count -eq $Requests.Count) "encontrados: $($records.Count)"
    Add-Line

    # Os pedidos são feitos um de cada vez: os registros saem na mesma ordem.
    $start = 0
    for ($i = 0; $i -lt [Math]::Min($records.Count, $Requests.Count); $i++) {
        $end = $errors.IndexOf($records[$i])
        $efBlocks = @($errors | Select-Object -Skip $start -First ($end - $start) | Where-Object Category -Like 'Microsoft.EntityFrameworkCore*')
        $start = $end + 1
        Add-Line "### Registro do pedido da categoria ""$($Requests[$i].Title)"" (id $($Requests[$i].CategoryId))"
        Add-Line
        Test-FailureRecord $records[$i] $Requests[$i] $efBlocks
    }

    Add-Line '### Todos os erros (fail/crit) do período'
    Add-Line
    Add-Line '| Categoria | Evento | Nível | Ocorrências | Contém e-mail |'
    Add-Line '|---|---|---|---|---|'
    foreach ($group in ($errors | Group-Object Category, Event, Level | Sort-Object Name)) {
        $groupText = ($group.Group | ForEach-Object { $_.Lines -join "`n" }) -join "`n"
        $first = $group.Group[0]
        Add-Line "| ``$($first.Category)`` | $($first.Event) | $($first.Level) | $($group.Count) | $(Format-YesNo ((Test-HasEmail $groupText) -or (Test-HasTestUser $groupText))) |"
    }
    Add-Line

    $hasUser = Test-HasTestUser $text
    $hasEmail = $hasUser -or (Test-HasEmail $text)
    $script:EmailFinding = if ($hasEmail) { 'HÁ e-mail no log do período: levar ao PO a mitigação da tarefa 1.4' }
    else { 'não há e-mail em nenhum trecho do log do período; a 1.4 continua sem acionamento' }
    Add-Line '### Resultado: e-mail no log inteiro do período (decisão do PO, tarefa 1.4)'
    Add-Line
    Add-Line "- E-mail do usuário de teste: **$(Format-YesNo $hasUser)**; qualquer e-mail: **$(Format-YesNo $hasEmail)** (todos os níveis e categorias)."
    Add-Line "- **Conclusão: $($script:EmailFinding).**"
    Add-Line
    Write-Host "  RESULTADO: $($script:EmailFinding)." -ForegroundColor Yellow
}

#endregion

try {
    Add-Line '# Roteiro 8.5 - falha inesperada na exclusão de categoria (banco parado)'
    Add-Line
    Add-Line "- Início: $([DateTime]::UtcNow.ToString('yyyy-MM-dd HH:mm:ss')) UTC ($(Get-Date -Format 'yyyy-MM-dd HH:mm:ss zzz') local)"
    Add-Line "- API: $ApiUrl; contêineres: $ApiContainer e $DbContainer (serviço ``$DbService``)"
    Add-Line '- Script: `estudo/d10/roteiro-8.5-falha-inesperada.ps1`'

    #region Pré-requisitos

    if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
        throw 'O comando docker não foi encontrado.'
    }
    if (-not (Test-Path $ComposeFile)) { throw 'O docker-compose.yml não foi encontrado na raiz do repositório.' }
    foreach ($container in $ApiContainer, $DbContainer) {
        if ((Get-ContainerField $container '{{.State.Running}}') -ne 'true') {
            throw "O contêiner $container não está rodando. Suba a aplicação antes de executar o roteiro."
        }
    }
    # O serviço que será parado tem de ser o contêiner consultado por este roteiro.
    $serviceId = "$(docker compose -f $ComposeFile ps -q $DbService 2>$null)".Trim()
    if (-not $serviceId -or -not (Get-ContainerField $DbContainer '{{.Id}}').StartsWith($serviceId)) {
        throw "O serviço $DbService do docker-compose.yml não corresponde ao contêiner $DbContainer. Nada foi parado."
    }
    try {
        $health = Invoke-Api -Method Get -Path '/'
    }
    catch {
        throw "A API não respondeu em $ApiUrl. $($_.Exception.Message)"
    }
    Assert-Status $health 200 'consultar a API'

    #endregion

    #region Usuário e dados

    $email = "roteiro85-$([Guid]::NewGuid().ToString('N'))@teste.local"
    $credentials = @{ email = $email; password = "Senha#1$([Guid]::NewGuid().ToString('N'))" }
    Assert-Status (Invoke-Api -Method Post -Path '/v1/Identity/register' -Body $credentials) 200 'criar a conta de teste'
    $login = Invoke-WebRequest -Method Post -Uri "$ApiUrl/v1/Identity/login?useCookies=true" `
        -Headers @{ 'X-Requested-With' = 'XMLHttpRequest' } -ContentType 'application/json' `
        -Body ($credentials | ConvertTo-Json -Compress) -SessionVariable session -SkipHttpErrorCheck -TimeoutSec 30
    Assert-Status $login 200 'entrar com a conta de teste'
    $credentials = $null

    $testId = New-Category 'Teste'
    $marketId = New-Category 'Mercado'
    New-Transaction $marketId 'Compra 1' 50.00
    New-Transaction $marketId 'Compra 2' 120.00
    New-Transaction $marketId 'Compra 3' 35.90

    # Se a API usar outro banco, parar o do Docker não provocaria a falha.
    $before = Get-Snapshot
    if ($before.Categories.Count -ne 2 -or $before.Transactions.Count -ne 3) {
        throw "Os dados criados pela API não apareceram no PostgreSQL do contêiner $DbContainer. A API está usando outro banco?"
    }
    $userRows = @(Invoke-Sql "SELECT ""Id"" FROM ""IdentityUser"" WHERE ""Email"" = '$email';")
    if ($userRows.Count -ne 1) { throw 'O usuário de teste não foi encontrado na tabela "IdentityUser".' }
    $userNumericId = [long] $userRows[0]

    Add-Line "- Usuário de teste: identificador numérico **$userNumericId**, lido por SELECT em ""IdentityUser"" antes de parar o banco (e-mail, senha e cookie não são gravados)"
    Add-Line "- Categorias: ""Teste"" (id $testId, vazia) e ""Mercado"" (id $marketId, com 3 lançamentos)"
    Add-Line
    Add-Line '**O que este roteiro cobre e o que não cobre**'
    Add-Line
    Add-Line '- O banco é parado antes do pedido, e a falha ocorre durante o processamento, na primeira consulta do handler. O texto real do erro pode ser outro que não o "Connection refused" do exemplo da spec.'
    Add-Line '- **Mensagem genérica na tela:** não é conferida aqui, porque o roteiro só chama a API. Está coberta pelos testes Playwright da 7.9a (`ClaudeStore.E2E/Falhas/ContainersParadosTests.cs`), que passaram no D9 (`estudo/d9/05-e2e-etapa-b.md`): "Falha inesperada mostra somente a mensagem genérica" e "Falha inesperada não é anunciada como exclusão".'
    Add-Line '- **Troca de e-mail por `***`:** só acontece se o texto do erro trouxer e-mail, o que este cenário não força. Aqui se confere que o registro não tem e-mail; a troca está coberta por unidade (`EmailMaskTests` e `FailureLogTests`).'
    Add-Line '- **UTC e não horário local:** se o contêiner estiver em UTC, os dois coincidem. A diferença está coberta por unidade (`FailureLogTests`, `Write_RelogioComHorarioLocalDeBrasilia_...`).'
    Add-Line

    #endregion

    Start-Case 'Banco parado, API no ar'
    Add-Snapshot 'ANTES' $before
    # Relógio do Docker, o mesmo que carimba o log.
    $logSince = "$(docker exec $DbContainer date -u +%Y-%m-%dT%H:%M:%SZ)".Trim()
    if ($LASTEXITCODE -ne 0 -or $logSince -notmatch '^\d{4}-\d{2}-\d{2}T') {
        throw 'Não foi possível ler o instante UTC no contêiner do banco.'
    }
    $apiStart = Get-ContainerField $ApiContainer '{{.State.StartedAt}}'

    try {
        Write-Host '  parando o banco (docker compose stop postgres)...'
        $script:StopRequested = $true   # antes do comando: se ele falhar no meio, o finally religa
        Invoke-ComposeDb 'stop'
        $dbDown = (Get-ContainerField $DbContainer '{{.State.Running}}') -eq 'false'
        Test-Check 'contêiner do banco parado' $dbDown
        $apiUp = [int] (Invoke-Api -Method Get -Path '/').StatusCode -eq 200
        Test-Check 'API continua respondendo (GET / com 200)' $apiUp
        if (-not $dbDown -or -not $apiUp) { throw 'O cenário não foi montado: é preciso o banco parado e a API no ar.' }
        Add-Line

        $requests = @(
            Invoke-FailedDelete $testId 'Teste'
            Invoke-FailedDelete $marketId 'Mercado'
        )
        Test-ApiLog $requests $logSince
    }
    finally {
        $restoreError = Restore-Database
        if ($null -eq $restoreError) { $script:StopRequested = $false }
    }

    Start-Case 'Depois de religar o banco'
    Test-Check 'banco religado e aplicação consultando o banco' ($null -eq $restoreError) "$restoreError"
    if ($null -ne $restoreError) { throw 'Sem o banco no ar, não é possível conferir os dados.' }
    Test-Check 'a API não reiniciou durante o roteiro' ((Get-ContainerField $ApiContainer '{{.State.StartedAt}}') -ceq $apiStart)
    $after = Get-Snapshot
    Test-Check 'as 2 categorias estão idênticas antes e depois' (($before.Categories -join "`n") -ceq ($after.Categories -join "`n"))
    Test-Check 'os 3 lançamentos estão idênticos antes e depois' (($before.Transactions -join "`n") -ceq ($after.Transactions -join "`n"))
    Add-Line
    Add-Snapshot 'DEPOIS' $after
}
catch {
    Add-Failure "$($script:CurrentCase): execução interrompida - $($_.Exception.Message) (linha $($_.InvocationInfo.ScriptLineNumber))"
}
finally {
    if ($script:StopRequested) {
        Add-Failure 'O banco pode ter ficado parado. Rode na raiz do repositório: docker compose start postgres (nunca down -v).'
    }

    Add-Line '## Resumo final'
    Add-Line
    Add-Line "- Verificações executadas: $($script:Checks)"
    Add-Line "- Falhas: $($script:Failures)"
    Add-Line "- Resultado: $(if ($script:Failures -eq 0) { 'OK' } else { 'FALHOU' })"
    foreach ($item in $Summary) { Add-Line "  - $item" }
    Add-Line "- **E-mail no log (decisão do PO, tarefa 1.4; não conta como falha):** $($script:EmailFinding)."

    [System.IO.File]::WriteAllText($ResultPath, $Evidence.ToString(), [System.Text.UTF8Encoding]::new($false))
    Write-Host "`nVerificações: $($script:Checks); falhas: $($script:Failures). Evidência: $ResultPath"
}

if ($script:Failures -gt 0) { exit 1 }
exit 0
