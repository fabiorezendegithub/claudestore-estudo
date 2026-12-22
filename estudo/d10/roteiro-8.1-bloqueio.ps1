#Requires -Version 7.3
<#
  Roteiro 8.1 (mudança impedir-exclusao-categoria-com-lancamentos): bloqueio da exclusão de categoria
  contra o PostgreSQL do Docker, com consulta SQL antes e depois.

  Como rodar (na raiz do repositório, com a aplicação já no ar):
      pwsh -File estudo/d10/roteiro-8.1-bloqueio.ps1

  O script NÃO sobe, para nem reconstrói contêineres. O SQL é somente leitura (SELECT).
  Cria um usuário de teste novo a cada execução; a conta e os dados criados ficam no banco local.
  Senha e cookie existem apenas em memória. O e-mail é mascarado na tela e na evidência.

  Evidência: estudo/d10/roteiro-8.1-resultado.md (sobrescrita a cada execução).
  Saída: 0 se todas as verificações passarem; 1 caso contrário.

  Marcadores do registro de falha (IFailureLog) procurados no log da API, obtidos de
  ClaudeStore.Api/Common/Logging/FailureLog.cs:
    - o início do MessageTemplate: "Registro de falha. Data e hora (UTC):"
    - a categoria do ILogger<FailureLog>, que o console do .NET escreve junto de cada entrada:
      "ClaudeStore.Api.Common.Logging.FailureLog"
  Os dois são ASCII, portanto não dependem da codificação do terminal.
#>

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$PSNativeCommandUseErrorActionPreference = $false
$PSNativeCommandArgumentPassing = 'Standard'
# psql e docker logs escrevem em UTF-8; sem isto, "Salário" chega corrompido.
[Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)
$OutputEncoding = [System.Text.UTF8Encoding]::new($false)

$ApiUrl = 'http://localhost:5500'
$ApiContainer = 'claudestore-api'
$DbContainer = 'claudestore-postgres'
$ResultPath = Join-Path $PSScriptRoot 'roteiro-8.1-resultado.md'
$LogMarkers = @('Registro de falha. Data e hora (UTC):', 'ClaudeStore.Api.Common.Logging.FailureLog')
$Deposit = 1    # ETransactionType.Deposit
$Withdraw = 2   # ETransactionType.Withdraw

$Evidence = [System.Text.StringBuilder]::new()
$Summary = [System.Collections.Generic.List[string]]::new()
$script:Failures = 0
$script:Checks = 0
$script:CurrentCase = 'Preparação'
$session = $null

#region Saída e evidência

# UserId é o e-mail do usuário: todo texto é mascarado só na hora de exibir ou gravar.
function Hide-Email([string] $Text) {
    $Text -replace 'roteiro81-[0-9a-f]+@teste\.local', 'roteiro81-***@teste.local'
}

function Add-Line([string] $Text = '') {
    [void] $Evidence.AppendLine((Hide-Email $Text))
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
    Write-Host (Hide-Email "  ${mark}: $Name$suffix") -ForegroundColor ($(if ($Ok) { 'Green' } else { 'Red' }))
}

#endregion

#region API

function Invoke-Api {
    param([string] $Method, [string] $Path, $Body, $WebSession)

    $parameters = @{
        Method             = $Method
        Uri                = "$ApiUrl$Path"
        # Faz o Identity responder 401 em vez de redirecionar se o cookie faltar.
        Headers            = @{ 'X-Requested-With' = 'XMLHttpRequest' }
        SkipHttpErrorCheck = $true
        TimeoutSec         = 30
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
        -Body @{ title = $Title; description = 'Criada pelo roteiro 8.1' }
    Assert-Status $response 201 "criar a categoria $Title"
    [long] (($response.Content | ConvertFrom-Json).data.id)
}

# Amount sempre positivo no pedido: para saque (Withdraw) a API grava o valor negativo.
function Get-TransactionBody([long] $CategoryId, [string] $Title, [decimal] $Amount, [int] $Type, $PaidOrReceivedAt) {
    @{
        title            = $Title
        amount           = $Amount
        type             = $Type
        paidOrReceivedAt = $PaidOrReceivedAt   # texto ISO 8601 em UTC, ou nulo
        categoryId       = $CategoryId
    }
}

function New-Transaction([long] $CategoryId, [string] $Title, [decimal] $Amount, [int] $Type, $PaidOrReceivedAt) {
    $response = Invoke-Api -Method Post -Path '/v1/transactions' -WebSession $session `
        -Body (Get-TransactionBody $CategoryId $Title $Amount $Type $PaidOrReceivedAt)
    Assert-Status $response 201 "criar o lançamento $Title"
    [long] (($response.Content | ConvertFrom-Json).data.id)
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

function Get-CategoryRows([long[]] $CategoryIds) {
    $ids = $CategoryIds -join ', '
    Invoke-Sql @"
SELECT row_to_json(t) FROM (
    SELECT "Id", "Title", "Description", "UserId", "CreatedAtUtc", "UpdateAtUtc"
    FROM "Category" WHERE "Id" IN ($ids) ORDER BY "Id") t;
"@
}

# Busca pela categoria E pelos ids criados: um lançamento excluído ou movido aparece na comparação.
function Get-TransactionRows([long[]] $CategoryIds, [long[]] $TransactionIds) {
    $categories = $CategoryIds -join ', '
    $transactions = $TransactionIds -join ', '
    Invoke-Sql @"
SELECT row_to_json(t) FROM (
    SELECT "Id", "Title", "Type", "Amount", "PaidOrReceivedAt", "CategoryId", "UserId", "CreatedAtUtc", "UpdateAtUtc"
    FROM "Transaction" WHERE "CategoryId" IN ($categories) OR "Id" IN ($transactions) ORDER BY "Id") t;
"@
}

function Get-Snapshot([long[]] $CategoryIds, [long[]] $TransactionIds) {
    [pscustomobject] @{
        Categories   = @(Get-CategoryRows $CategoryIds)
        Transactions = @(Get-TransactionRows $CategoryIds $TransactionIds)
    }
}

function Add-Snapshot([string] $Title, $Snapshot) {
    Add-Block "$Title - tabela ""Category""" ($Snapshot.Categories -join "`n")
    Add-Block "$Title - tabela ""Transaction""" ($Snapshot.Transactions -join "`n")
}

#endregion

#region Casos de bloqueio

# Monta a categoria e os lançamentos, consulta antes, pede a exclusão, consulta depois e confere.
# Items: lista de hashtables com Title, Amount (positivo), Type e PaidOrReceivedAt.
function Test-BlockedDeletion {
    param([string] $CaseName, [string] $CategoryTitle, [object[]] $Items, [string] $Note = '')

    Start-Case $CaseName
    if ($Note) { Add-Line $Note; Add-Line }

    $categoryId = New-Category $CategoryTitle
    $transactionIds = [long[]] @(foreach ($item in $Items) {
            New-Transaction $categoryId $item.Title $item.Amount $item.Type $item.PaidOrReceivedAt
        })

    $before = Get-Snapshot @($categoryId) $transactionIds
    Add-Snapshot 'ANTES' $before

    $response = Invoke-Api -Method Delete -Path "/v1/categories/$categoryId" -WebSession $session
    $status = [int] $response.StatusCode
    Add-Line "**Pedido:** ``DELETE /v1/categories/$categoryId`` - **status da resposta:** $status"
    Add-Line
    Add-Block 'Corpo da resposta (bruto)' $response.Content

    $after = Get-Snapshot @($categoryId) $transactionIds
    Add-Snapshot 'DEPOIS' $after

    $expectedMessage = "Não é possível excluir a categoria ${CategoryTitle}: ela possui lançamentos. Exclua ou mova os lançamentos antes."
    $body = $response.Content | ConvertFrom-Json
    $properties = (@($body.PSObject.Properties.Name) | Sort-Object) -join ','
    Add-Line "Mensagem decodificada: ""$($body.message)"""
    Add-Line

    Test-Check 'ANTES: a categoria existe' ($before.Categories.Count -eq 1)
    Test-Check "ANTES: $($Items.Count) lançamento(s) na categoria" ($before.Transactions.Count -eq $Items.Count) "encontrados: $($before.Transactions.Count)"

    for ($i = 0; $i -lt $Items.Count; $i++) {
        $item = $Items[$i]
        $line = @($before.Transactions | Where-Object { [long] ($_ | ConvertFrom-Json).Id -eq $transactionIds[$i] })
        $stored = if ($item.Type -eq $Withdraw) { - [decimal] $item.Amount } else { [decimal] $item.Amount }
        $datePattern = if ($item.PaidOrReceivedAt) {
            '"PaidOrReceivedAt":"' + $item.PaidOrReceivedAt.Substring(0, 10) + 'T'
        }
        else { '"PaidOrReceivedAt":null' }

        $ok = $false
        if ($line.Count -eq 1) {
            $row = $line[0] | ConvertFrom-Json
            $ok = [decimal] $row.Amount -eq $stored -and [int] $row.Type -eq $item.Type -and
                [long] $row.CategoryId -eq $categoryId -and $line[0].Contains($datePattern)
        }
        $dateText = if ($item.PaidOrReceivedAt) { $item.PaidOrReceivedAt.Substring(0, 10) } else { 'sem data' }
        Test-Check "ANTES: lançamento '$($item.Title)' gravado com valor $stored, tipo $($item.Type), data $dateText" $ok
    }

    Test-Check 'status da resposta 409' ($status -eq 409) "recebido: $status"
    Test-Check 'campo code igual a 409' ($body.code -eq 409) "recebido: $($body.code)"
    Test-Check 'mensagem exatamente igual à mensagem de bloqueio da spec' ($body.message -ceq $expectedMessage) "recebida: $($body.message)"
    Test-Check 'corpo só com os campos code, data, errors e message' ($properties -ceq 'code,data,errors,message') "campos: $properties"
    Test-Check 'campo data nulo' ($null -eq $body.data)
    Test-Check 'campo errors nulo' ($null -eq $body.errors)
    Test-Check 'corpo sem texto de exceção, pilha ou mensagem do banco' (
        $response.Content -notmatch '(?i)exception|stack ?trace|npgsql|23503|violates|constraint|foreign key|FK_|\bat (ClaudeStore|Microsoft|System)\.')
    Test-Check 'categoria idêntica antes e depois' (($before.Categories -join "`n") -ceq ($after.Categories -join "`n") -and $after.Categories.Count -eq 1)
    Test-Check 'lançamentos idênticos antes e depois (mesma categoria e mesmos valores)' (
        ($before.Transactions -join "`n") -ceq ($after.Transactions -join "`n") -and $after.Transactions.Count -eq $Items.Count)

    $list = Invoke-Api -Method Get -Path '/v1/categories' -WebSession $session
    $listed = @(($list.Content | ConvertFrom-Json).data | Where-Object { [long] $_.id -eq $categoryId })
    Test-Check 'categoria continua na lista do usuário (GET /v1/categories)' ([int] $list.StatusCode -eq 200 -and $listed.Count -eq 1)
    Add-Line

    [pscustomobject] @{ CategoryId = $categoryId; TransactionIds = $transactionIds }
}

#endregion

try {
    Add-Line '# Roteiro 8.1 - bloqueio da exclusão de categoria com lançamentos'
    Add-Line
    Add-Line "- Início: $([DateTime]::UtcNow.ToString('yyyy-MM-dd HH:mm:ss')) UTC ($(Get-Date -Format 'yyyy-MM-dd HH:mm:ss zzz') local)"
    Add-Line "- API: $ApiUrl; contêineres: $ApiContainer e $DbContainer"
    Add-Line '- Script: `estudo/d10/roteiro-8.1-bloqueio.ps1`'
    Add-Line

    #region Pré-requisitos

    if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
        throw 'O comando docker não foi encontrado.'
    }
    foreach ($container in $ApiContainer, $DbContainer) {
        $running = docker inspect -f '{{.State.Running}}' $container 2>&1
        if ($LASTEXITCODE -ne 0 -or "$running".Trim() -ne 'true') {
            throw "O contêiner $container não está rodando. Suba a aplicação antes de executar o roteiro."
        }
    }
    try {
        $health = Invoke-Api -Method Get -Path '/'
    }
    catch {
        throw "A API não respondeu em $ApiUrl. $($_.Exception.Message)"
    }
    Assert-Status $health 200 'consultar a API'
    if (@(Invoke-Sql 'SELECT 1;')[0] -ne '1') {
        throw 'O banco não respondeu à consulta de verificação.'
    }

    # Relógio da VM do Docker (o mesmo que carimba o log), que pode divergir do relógio do Windows.
    $logSince = "$(docker exec $DbContainer date -u +%Y-%m-%dT%H:%M:%SZ)".Trim()
    if ($LASTEXITCODE -ne 0 -or $logSince -notmatch '^\d{4}-\d{2}-\d{2}T') {
        throw 'Não foi possível ler o instante UTC no contêiner do banco.'
    }
    Add-Line "- Instante inicial do log da API (relógio do Docker): $logSince"
    Add-Line

    #endregion

    #region Usuário de teste

    $id = [Guid]::NewGuid().ToString('N')
    $credentials = @{ email = "roteiro81-$id@teste.local"; password = "Senha#1$([Guid]::NewGuid().ToString('N'))" }

    Assert-Status (Invoke-Api -Method Post -Path '/v1/Identity/register' -Body $credentials) 200 'criar a conta de teste'

    $login = Invoke-WebRequest -Method Post -Uri "$ApiUrl/v1/Identity/login?useCookies=true" `
        -Headers @{ 'X-Requested-With' = 'XMLHttpRequest' } -ContentType 'application/json' `
        -Body ($credentials | ConvertTo-Json -Compress) -SessionVariable session -SkipHttpErrorCheck -TimeoutSec 30
    Assert-Status $login 200 'entrar com a conta de teste'
    Add-Line "- Usuário de teste: $($credentials.email) (senha e cookie não são gravados)"
    Add-Line
    $credentials = $null

    # Se a API usar outro banco (ConnectionStrings__DefaultConnection externa), as consultas locais
    # viriam vazias e "antes igual a depois" não provaria nada.
    $probeId = New-Category 'Conferência do banco'
    if (@(Get-CategoryRows @($probeId) | Where-Object { $_ -match "roteiro81-$id@teste\.local" }).Count -ne 1) {
        throw "A categoria criada pela API não apareceu no PostgreSQL do contêiner $DbContainer. A API está usando outro banco?"
    }
    Add-Line "- A categoria de conferência (id $probeId) criada pela API aparece no PostgreSQL do Docker."
    Add-Line

    #endregion

    $null = Test-BlockedDeletion -CaseName 'Caso 1 - Categoria com exatamente um lançamento antigo' -CategoryTitle 'Salário' `
        -Items @(@{ Title = 'Salário de março'; Amount = [decimal] 3000; Type = $Deposit; PaidOrReceivedAt = '2023-03-15T12:00:00Z' }) `
        -Note '"Março de 2023" está na data de recebimento; a API não permite escolher a data de criação.'

    $lazer = Test-BlockedDeletion -CaseName 'Caso 2 - Lançamento sem data de pagamento' -CategoryTitle 'Lazer' `
        -Items @(@{ Title = 'Cinema'; Amount = [decimal] 80; Type = $Withdraw; PaidOrReceivedAt = $null })

    $futureDate = [DateTime]::new(2027, 1, 10, 12, 0, 0, [DateTimeKind]::Utc)
    $futureNote = 'Data de recebimento da spec: 10/01/2027, ainda futura nesta execução.'
    if ($futureDate -le [DateTime]::UtcNow) {
        $futureDate = [DateTime]::UtcNow.Date.AddDays(30).AddHours(12)
        $futureNote = "A data da spec (10/01/2027) já passou; usada $($futureDate.ToString('dd/MM/yyyy')) para manter o recebimento futuro."
    }
    $null = Test-BlockedDeletion -CaseName 'Caso 3 - Depósito com recebimento futuro' -CategoryTitle 'Freelance' `
        -Items @(@{ Title = 'Projeto'; Amount = [decimal] 1500; Type = $Deposit
            PaidOrReceivedAt = $futureDate.ToString("yyyy-MM-ddTHH:mm:ss'Z'", [cultureinfo]::InvariantCulture) }) `
        -Note $futureNote

    $today = [DateTime]::UtcNow.ToString("yyyy-MM-dd'T12:00:00Z'", [cultureinfo]::InvariantCulture)
    $null = Test-BlockedDeletion -CaseName 'Caso 4 - Bloqueio preserva os lançamentos' -CategoryTitle 'Mercado' `
        -Items @(
            @{ Title = 'Compra 1'; Amount = [decimal] 50.00; Type = $Withdraw; PaidOrReceivedAt = $today }
            @{ Title = 'Compra 2'; Amount = [decimal] 120.00; Type = $Withdraw; PaidOrReceivedAt = $today }
            @{ Title = 'Compra 3'; Amount = [decimal] 35.90; Type = $Withdraw; PaidOrReceivedAt = $today }
        ) `
        -Note 'Os três lançamentos são saques; o banco grava saque com valor negativo.'

    #region Categoria que perdeu o único lançamento (NÃO recebe bloqueio)

    Start-Case 'Caso 5 - Categoria que perdeu o único lançamento (não recebe bloqueio)'
    Add-Line 'Pela spec, o resultado esperado é exclusão concluída. O lançamento é movido para "Lazer" (caso 2) antes do pedido.'
    Add-Line

    $tripId = New-Category 'Viagem'
    $ticketId = New-Transaction $tripId 'Passagem' ([decimal] 200) $Withdraw $today

    $beforeMove = Get-Snapshot @($tripId) @($ticketId)
    Add-Snapshot 'ANTES DE MOVER' $beforeMove

    $move = Invoke-Api -Method Put -Path "/v1/transactions/$ticketId" -WebSession $session `
        -Body (Get-TransactionBody $lazer.CategoryId 'Passagem' ([decimal] 200) $Withdraw $today)
    Assert-Status $move 200 'mover o lançamento para Lazer'

    $lazerTransactionIds = [long[]] @($lazer.TransactionIds + $ticketId)
    $before = Get-Snapshot @($tripId, $lazer.CategoryId) $lazerTransactionIds
    Add-Snapshot 'ANTES (depois de mover)' $before

    $response = Invoke-Api -Method Delete -Path "/v1/categories/$tripId" -WebSession $session
    $status = [int] $response.StatusCode
    Add-Line "**Pedido:** ``DELETE /v1/categories/$tripId`` - **status da resposta:** $status"
    Add-Line
    Add-Block 'Corpo da resposta (bruto)' $response.Content

    $after = Get-Snapshot @($tripId, $lazer.CategoryId) $lazerTransactionIds
    Add-Snapshot 'DEPOIS' $after

    $body = $response.Content | ConvertFrom-Json
    $tripPattern = '^\{"Id":' + $tripId + ','
    $movedPattern = '^\{"Id":' + $ticketId + ',.*"CategoryId":' + $lazer.CategoryId + ','

    Test-Check 'ANTES DE MOVER: Viagem tem exatamente 1 lançamento' ($beforeMove.Transactions.Count -eq 1)
    Test-Check 'ANTES: Viagem existe e tem 0 lançamentos' (
        @($before.Categories -match $tripPattern).Count -eq 1 -and
        @($before.Transactions -match ('"CategoryId":' + $tripId + ',')).Count -eq 0)
    Test-Check 'ANTES: o lançamento movido está em Lazer' (@($before.Transactions -match $movedPattern).Count -eq 1)
    Test-Check 'status da resposta 200 (sem bloqueio)' ($status -eq 200) "recebido: $status"
    Test-Check 'campo code igual a 200' ($body.code -eq 200) "recebido: $($body.code)"
    Test-Check 'resposta sem a mensagem de bloqueio' ($body.message -notlike 'Não é possível excluir a categoria*') "recebida: $($body.message)"
    Test-Check 'campo errors nulo' ($null -eq $body.errors)
    Test-Check 'DEPOIS: Viagem não existe mais' (@($after.Categories -match $tripPattern).Count -eq 0)
    Test-Check 'DEPOIS: a categoria Lazer está idêntica' (
        (@($before.Categories -notmatch $tripPattern) -join "`n") -ceq ($after.Categories -join "`n") -and
        $after.Categories.Count -eq 1)
    Test-Check 'lançamentos de Lazer, inclusive o movido, idênticos antes e depois' (
        ($before.Transactions -join "`n") -ceq ($after.Transactions -join "`n") -and
        $after.Transactions.Count -eq $lazerTransactionIds.Count)
    Add-Line

    #endregion

    #region Ausência de registro de falha no log da API

    Start-Case 'Bloqueio não gera registro de falha (log da API)'
    Start-Sleep -Seconds 2   # o logger de console grava de forma assíncrona

    $log = @(docker logs --since $logSince $ApiContainer 2>&1 | ForEach-Object { "$_" })
    $logExitCode = $LASTEXITCODE
    $logText = $log -join "`n"

    Add-Line "Comando: ``docker logs --since $logSince $ApiContainer`` (o log não é copiado para a evidência)."
    Add-Line
    Add-Line "- Código de saída: $logExitCode; linhas lidas: $($log.Count)"
    foreach ($marker in $LogMarkers) {
        Add-Line "- Ocorrências de ``$marker``: $([regex]::Matches($logText, [regex]::Escape($marker)).Count)"
    }
    Add-Line

    Test-Check 'leitura do log teve código 0' ($logExitCode -eq 0)
    Test-Check 'log do período não está vazio' ($logText.Trim().Length -gt 0)
    # Controle positivo: os comandos SQL do EF são registrados em Information. O DELETE do caso 5
    # precisa aparecer, senão a janela lida não cobre os pedidos e a ausência não vale.
    Test-Check 'log do período contém comandos do EF' ($logText.Contains('Microsoft.EntityFrameworkCore.Database.Command'))
    Test-Check 'log do período contém o DELETE de categoria do caso 5' ($logText.Contains('DELETE FROM "Category"'))
    foreach ($marker in $LogMarkers) {
        Test-Check "nenhum registro de falha: marcador '$marker' ausente" (-not $logText.Contains($marker))
    }
    Add-Line

    #endregion
}
catch {
    $script:Failures++
    $message = "$($script:CurrentCase): execução interrompida - $($_.Exception.Message) (linha $($_.InvocationInfo.ScriptLineNumber))"
    $Summary.Add($message)
    Add-Line
    Add-Line "- FALHOU: $message"
    Add-Line
    Write-Host (Hide-Email "FALHOU: $message") -ForegroundColor Red
}
finally {
    Add-Line '## Resumo final'
    Add-Line
    Add-Line "- Verificações executadas: $($script:Checks)"
    Add-Line "- Falhas: $($script:Failures)"
    Add-Line "- Resultado: $(if ($script:Failures -eq 0) { 'OK' } else { 'FALHOU' })"
    foreach ($item in $Summary) { Add-Line "  - $item" }

    [System.IO.File]::WriteAllText($ResultPath, $Evidence.ToString(), [System.Text.UTF8Encoding]::new($false))
    Write-Host "`nVerificações: $($script:Checks); falhas: $($script:Failures). Evidência: $ResultPath"
}

if ($script:Failures -gt 0) { exit 1 }
exit 0
