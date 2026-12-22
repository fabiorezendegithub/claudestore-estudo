#Requires -Version 7.3
<#
  Roteiro da corrida (tarefa 5.2 da mudança informar-quantidade-no-bloqueio-de-categoria): corrida entre
  a exclusão da categoria e o registro de um lançamento nela, contra o PostgreSQL do Docker. Confere que
  a mensagem de bloqueio informa "1 lançamento". Feito a partir de estudo/d10/roteiro-8.4-corrida.ps1.

  Como rodar (na raiz do repositório, com a aplicação já no ar):
      pwsh -File estudo/d11/roteiro-corrida.ps1

  O script NÃO sobe, para nem reconstrói contêineres. Cria um usuário de teste novo a cada execução;
  a conta e os dados criados ficam no banco local. Senha e cookies existem apenas em memória.

  Caso A - corrida FORÇADA (sempre passa pelo 23503):
    1. uma sessão psql separada faz BEGIN e INSERT de um lançamento, SEM commit. A checagem de chave
       estrangeira do INSERT trava a linha da categoria (FOR KEY SHARE);
    2. a API recebe o DELETE da categoria. A checagem prévia não vê o lançamento sem commit, e o
       DELETE no banco fica esperando a trava;
    3. o script confirma em pg_stat_activity, pg_locks e pg_blocking_pids que o DELETE espera por
       aquela sessão psql, e só então manda o COMMIT (nenhum tempo fixo decide a corrida);
    4. o DELETE continua, a FK em RESTRICT o recusa (23503), a API conta de novo e deve responder 409
       com "ela possui 1 lançamento" (a checagem prévia tinha contado 0).

  ESCRITA SQL DIRETA: o INSERT do passo 1 é a única escrita por SQL do roteiro, só em categoria do
  usuário de teste e só para abrir a janela da corrida, que a API não permite segurar aberta. Todo o
  resto do SQL é SELECT. A sessão psql é sempre encerrada no finally (ROLLBACK se não houve COMMIT) e
  tem statement_timeout e idle_in_transaction_session_timeout como última proteção.

  Caso B - corrida NATURAL: duas sessões da mesma conta mandam o DELETE e o POST quase ao mesmo tempo,
  só pela API. Cada repetição deve terminar em um dos dois finais aceitos pela spec. Não é falha se o
  caminho do 23503 não aparecer aqui.

  E-mail nos logs do EF Core NÃO é falha do script: é resultado destacado, a relatar ao PO.

  Evidência: estudo/d11/roteiro-corrida-resultado.md (sobrescrita a cada execução), só com os trechos
  relevantes do log, com e-mails e dados de conexão mascarados.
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
$ResultPath = Join-Path $PSScriptRoot 'roteiro-corrida-resultado.md'
$Repetitions = 30
# Marcadores do IFailureLog (ClaudeStore.Api/Common/Logging/FailureLog.cs), como no roteiro 8.1.
$LogMarkers = @('Registro de falha. Data e hora (UTC):', 'ClaudeStore.Api.Common.Logging.FailureLog')
# Categorias do EF Core acompanhadas no log.
$EfCategories = @(
    'Microsoft.EntityFrameworkCore.Database.Command'
    'Microsoft.EntityFrameworkCore.Update'
    'Microsoft.EntityFrameworkCore.Query'
    'Microsoft.EntityFrameworkCore.Database.Connection'
)
$EmailPattern = '[A-Za-z0-9._%+\-]+@[A-Za-z0-9\-]+(?:\.[A-Za-z0-9\-]+)+'
$SuccessMessage = 'Categoria removida com sucesso'
$Withdraw = 2   # ETransactionType.Withdraw

$Evidence = [System.Text.StringBuilder]::new()
$Summary = [System.Collections.Generic.List[string]]::new()
$script:Failures = 0
$script:Checks = 0
$script:CurrentCase = 'Preparação'
$script:EmailFinding = 'não verificado (a execução parou antes)'
$email = $null
$deleteClient = $null
$postClient = $null

#region Saída e evidência

# Mascara QUALQUER e-mail (o log pode trazer outros) e pedaços de connection string.
function Hide-Email([string] $Text) {
    $Text = $Text -replace 'corrida-[0-9a-f]+@teste\.local', 'corrida-***@teste.local'
    $Text = $Text -replace $EmailPattern, '***'
    $Text -replace '(?i)\b(Host|Server|Username|User Id|Password|Pwd)\s*=\s*[^;\s]+', '$1=***'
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

function New-LoginSession($Credentials) {
    $login = Invoke-WebRequest -Method Post -Uri "$ApiUrl/v1/Identity/login?useCookies=true" `
        -Headers @{ 'X-Requested-With' = 'XMLHttpRequest' } -ContentType 'application/json' `
        -Body ($Credentials | ConvertTo-Json -Compress) -SessionVariable newSession -SkipHttpErrorCheck -TimeoutSec 30
    Assert-Status $login 200 'entrar com a conta de teste'
    $newSession
}

# Invoke-WebRequest bloqueia o script; o HttpClient permite dois pedidos em andamento.
function New-HttpClient($WebSession) {
    $handler = [System.Net.Http.HttpClientHandler]::new()
    $handler.AllowAutoRedirect = $false
    $handler.CookieContainer = $WebSession.Cookies
    $client = [System.Net.Http.HttpClient]::new($handler)
    $client.Timeout = [TimeSpan]::FromSeconds(60)
    $client.DefaultRequestHeaders.Add('X-Requested-With', 'XMLHttpRequest')
    $client
}

function New-Category([string] $Title) {
    $response = Invoke-Api -Method Post -Path '/v1/categories' -WebSession $session `
        -Body @{ title = $Title; description = 'Criada pelo roteiro da corrida (D11)' }
    Assert-Status $response 201 "criar a categoria $Title"
    [long] (($response.Content | ConvertFrom-Json).data.id)
}

# Amount sempre positivo no pedido: para saque (Withdraw) a API grava o valor negativo.
function Get-TransactionJson([long] $CategoryId, [string] $Title, [decimal] $Amount) {
    @{
        title            = $Title
        amount           = $Amount
        type             = $Withdraw
        paidOrReceivedAt = $null
        categoryId       = $CategoryId
    } | ConvertTo-Json -Compress
}

function New-Transaction([long] $CategoryId, [string] $Title, [decimal] $Amount) {
    $response = Invoke-Api -Method Post -Path '/v1/transactions' -WebSession $session `
        -Body (Get-TransactionJson $CategoryId $Title $Amount | ConvertFrom-Json)
    Assert-Status $response 201 "criar o lançamento $Title"
    [long] (($response.Content | ConvertFrom-Json).data.id)
}

function Start-DeleteRequest([long] $CategoryId) {
    # A vírgula evita que o PowerShell desmonte o valor devolvido.
    , $deleteClient.DeleteAsync("$ApiUrl/v1/categories/$CategoryId")
}

function Start-PostRequest([string] $Json) {
    $content = [System.Net.Http.StringContent]::new($Json, [System.Text.Encoding]::UTF8, 'application/json')
    , $postClient.PostAsync("$ApiUrl/v1/transactions", $content)
}

function Wait-Response($Task) {
    $response = $Task.GetAwaiter().GetResult()
    $content = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    $body = try { $content | ConvertFrom-Json } catch { $null }
    [pscustomobject] @{ Status = [int] $response.StatusCode; Content = $content; Body = $body }
}

# Nos dois casos, todo bloqueio aceito tem exatamente 1 lançamento na categoria.
function Get-BlockedMessage([string] $Title) {
    "Não é possível excluir a categoria ${Title}: ela possui 1 lançamento. Exclua ou mova o lançamento antes."
}

function Test-CleanBody([string] $Content) {
    $Content -notmatch '(?i)exception|stack ?trace|npgsql|23503|violates|constraint|foreign key|FK_|\bat (ClaudeStore|Microsoft|System)\.'
}

#endregion

#region Banco (SELECT)

$PsqlCommand = 'psql -X -q -A -t -v ON_ERROR_STOP=1 -U $POSTGRES_USER -d $POSTGRES_DB'

# O SQL vai por stdin; usuário e banco vêm das variáveis do próprio contêiner.
function Invoke-Sql([string] $Sql) {
    $output = $Sql | docker exec -i $DbContainer sh -c $PsqlCommand 2>&1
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

# Relógio da VM do Docker (o mesmo que carimba o log), que pode divergir do relógio do Windows.
function Get-DockerTime {
    $time = "$(docker exec $DbContainer date -u +%Y-%m-%dT%H:%M:%SZ)".Trim()
    if ($LASTEXITCODE -ne 0 -or $time -notmatch '^\d{4}-\d{2}-\d{2}T') {
        throw 'Não foi possível ler o instante UTC no contêiner do banco.'
    }
    $time
}

# Repete a consulta até ela devolver alguma linha; devolve $null se o prazo acabar.
function Wait-SqlRow([string] $Sql, [int] $TimeoutSeconds) {
    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    do {
        $rows = @(Invoke-Sql $Sql)
        if ($rows.Count -gt 0) { return $rows[0] }
        Start-Sleep -Milliseconds 100
    } while ($watch.Elapsed.TotalSeconds -lt $TimeoutSeconds)
    $null
}

#endregion

#region Sessão psql com o INSERT sem commit (única escrita SQL do roteiro)

# O INSERT ... SELECT só grava se a categoria for do usuário de teste.
function Start-InsertSession([long] $CategoryId, [string] $AppName) {
    $info = [System.Diagnostics.ProcessStartInfo]::new()
    $info.FileName = (Get-Command docker -CommandType Application | Select-Object -First 1).Source
    foreach ($argument in 'exec', '-i', $DbContainer, 'sh', '-c', $PsqlCommand) { $info.ArgumentList.Add($argument) }
    $info.UseShellExecute = $false
    $info.CreateNoWindow = $true
    $info.RedirectStandardInput = $true
    $info.RedirectStandardOutput = $true
    $info.RedirectStandardError = $true
    $info.StandardInputEncoding = [System.Text.UTF8Encoding]::new($false)
    $info.StandardOutputEncoding = [System.Text.UTF8Encoding]::new($false)
    $info.StandardErrorEncoding = [System.Text.UTF8Encoding]::new($false)

    $process = [System.Diagnostics.Process]::Start($info)
    $insertSession = [pscustomobject] @{
        Process = $process
        Stdout  = $process.StandardOutput.ReadToEndAsync()
        Stderr  = $process.StandardError.ReadToEndAsync()
        Closed  = $false
    }
    $sql = @"
SET application_name = '$AppName';
SET statement_timeout = '15s';
SET idle_in_transaction_session_timeout = '60s';
BEGIN;
INSERT INTO "Transaction" ("Title", "Type", "Amount", "PaidOrReceivedAt", "UserId", "CreatedAtUtc", "UpdateAtUtc", "CategoryId") SELECT 'Lançamento da corrida', $Withdraw, -20.00, NULL, "UserId", now(), now(), "Id" FROM "Category" WHERE "Id" = $CategoryId AND "UserId" = '$email';

"@
    try {
        $process.StandardInput.Write(($sql -replace "`r", ''))
        $process.StandardInput.Flush()
    }
    catch {
        # Quem chama ainda não tem o objeto da sessão: encerra aqui.
        $null = Stop-InsertSession $insertSession 'ROLLBACK'
        throw
    }
    $insertSession
}

# Manda COMMIT ou ROLLBACK, fecha o stdin e espera o psql sair. O fim do stdin já encerra o psql, e
# conexão encerrada sem COMMIT é desfeita pelo PostgreSQL. Kill só se o cliente docker não terminar.
function Stop-InsertSession($InsertSession, [ValidateSet('COMMIT', 'ROLLBACK')] [string] $Command) {
    if ($InsertSession.Closed) { return }
    $InsertSession.Closed = $true
    $process = $InsertSession.Process
    try {
        if (-not $process.HasExited) { $process.StandardInput.Write("$Command;`n") }
        $process.StandardInput.Close()
    }
    catch { Write-Host "  aviso: o psql já havia encerrado ($($_.Exception.Message))" }

    $exited = $process.WaitForExit(15000)
    if (-not $exited) { try { $process.Kill($true) } catch { } }
    $errorText = if ($InsertSession.Stderr.Wait(5000)) { $InsertSession.Stderr.Result.Trim() } else { '' }
    [pscustomobject] @{ ExitCode = $(if ($exited) { $process.ExitCode } else { -1 }); Error = $errorText }
}

#endregion

#region Log da API

function Get-ApiLog([string] $Since) {
    Start-Sleep -Seconds 2   # o logger de console grava de forma assíncrona
    $lines = @(docker logs --since $Since $ApiContainer 2>&1 | ForEach-Object { "$_" -replace '\x1b\[[0-9;]*m', '' })
    [pscustomobject] @{ ExitCode = $LASTEXITCODE; Lines = $lines; Text = $lines -join "`n" }
}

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
function Format-YesNo([bool] $Value) { if ($Value) { 'SIM' } else { 'não' } }

function Test-NoFailureLog($Log) {
    Test-Check 'leitura do log teve código 0' ($Log.ExitCode -eq 0)
    foreach ($marker in $LogMarkers) {
        Test-Check "nenhum registro de falha: marcador '$marker' ausente" (-not $Log.Text.Contains($marker))
    }
}

# Tabela por categoria, evento e nível; as quatro categorias acompanhadas aparecem mesmo com zero.
function Add-EfTable([object[]] $Blocks) {
    Add-Line '| Categoria | Evento | Nível | Ocorrências | Cita 23503 | Contém e-mail |'
    Add-Line '|---|---|---|---|---|---|'
    foreach ($group in ($Blocks | Group-Object Category, Event, Level | Sort-Object Name)) {
        $text = ($group.Group | ForEach-Object { $_.Lines -join "`n" }) -join "`n"
        $first = $group.Group[0]
        Add-Line "| ``$($first.Category)`` | $($first.Event) | $($first.Level) | $($group.Count) | $(Format-YesNo ($text.Contains('23503'))) | $(Format-YesNo ((Test-HasEmail $text) -or (Test-HasTestUser $text))) |"
    }
    foreach ($category in $EfCategories) {
        if (@($Blocks | Where-Object Category -EQ $category).Count -eq 0) {
            Add-Line "| ``$category`` | - | fail/crit | 0 | - | - |"
        }
    }
    Add-Line
}

#endregion

#region Caso A

function Invoke-ForcedRace {
    Start-Case 'Caso A - Corrida forçada (23503)'
    Add-Line 'O lançamento é inserido por **escrita SQL direta**, numa sessão `psql` com a transação aberta. É a única escrita SQL do roteiro, só em dados do usuário de teste, e serve apenas para abrir a janela da corrida. O `COMMIT` só é enviado depois de confirmado que o `DELETE` da API espera por essa sessão.'
    Add-Line

    $title = 'Teste'
    $categoryId = New-Category $title
    $before = Get-Snapshot
    Add-Snapshot 'ANTES' $before
    $inCategory = '"CategoryId":' + $categoryId + ','
    Test-Check 'ANTES: a categoria existe' (@($before.Categories -match ('^\{"Id":' + $categoryId + ',')).Count -eq 1)
    Test-Check 'ANTES: a categoria tem 0 lançamentos' (@($before.Transactions -match $inCategory).Count -eq 0)

    $logSince = Get-DockerTime
    $appName = "corrida-$([Guid]::NewGuid().ToString('N').Substring(0, 12))"
    $insertSession = $null
    $deleteTask = $null
    $commit = $null
    try {
        $insertSession = Start-InsertSession $categoryId $appName

        # O estado é lido por outra conexão: a saída do psql pode ficar retida em buffer.
        $holder = Wait-SqlRow @"
SELECT row_to_json(t) FROM (
    SELECT pid, state, backend_xid IS NOT NULL AS has_xid FROM pg_stat_activity
    WHERE application_name = '$appName' AND state = 'idle in transaction'
      AND backend_xid IS NOT NULL AND query LIKE 'INSERT INTO "Transaction"%') t;
"@ 15
        Test-Check 'sessão psql com o INSERT feito e a transação aberta' ($null -ne $holder)
        if ($null -eq $holder) {
            $stopped = Stop-InsertSession $insertSession 'ROLLBACK'
            throw "O INSERT não ficou pendente (psql: código $($stopped.ExitCode); $($stopped.Error))."
        }
        $holderPid = [int] ($holder | ConvertFrom-Json).pid
        Add-Line
        Add-Block 'Sessão que segura a trava (pg_stat_activity)' $holder

        # O mesmo que a checagem prévia da API enxerga agora.
        $visible = @(Invoke-Sql "SELECT count(*) FROM ""Transaction"" WHERE ""CategoryId"" = $categoryId;")[0]
        Test-Check 'o lançamento sem commit é invisível para as outras sessões' ($visible -eq '0') "visíveis: $visible"

        $deleteTask = Start-DeleteRequest $categoryId

        # 15 s: abaixo dos 30 s de limite de comando do Npgsql, que transformariam a espera em 500.
        $waiting = Wait-SqlRow @"
SELECT row_to_json(t) FROM (
    SELECT a.pid, a.state, a.wait_event_type, a.wait_event, pg_blocking_pids(a.pid) AS blocked_by,
           (SELECT string_agg(l.locktype || ':' || l.mode, ', ') FROM pg_locks l
            WHERE l.pid = a.pid AND NOT l.granted) AS waiting_lock,
           left(a.query, 120) AS query
    FROM pg_stat_activity a
    WHERE a.wait_event_type = 'Lock' AND a.query LIKE '%DELETE FROM "Category"%'
      AND $holderPid = ANY (pg_blocking_pids(a.pid))) t;
"@ 15
        $pending = -not $deleteTask.IsCompleted
        Test-Check 'antes do COMMIT, o DELETE da API esperava a trava da sessão psql' ($null -ne $waiting)
        Test-Check 'antes do COMMIT, a API ainda não havia respondido' $pending
        Add-Line
        Add-Block 'DELETE em espera (pg_stat_activity, pg_locks e pg_blocking_pids)' "$waiting"
        if ($null -eq $waiting -or -not $pending) {
            throw 'A corrida não foi montada: o DELETE não foi visto esperando pela sessão psql. Transação desfeita.'
        }

        $commit = Stop-InsertSession $insertSession 'COMMIT'
        Test-Check 'COMMIT do lançamento concluído (psql com código 0)' ($commit.ExitCode -eq 0) "código $($commit.ExitCode); $($commit.Error)"
        $response = Wait-Response $deleteTask
    }
    finally {
        if ($insertSession) { $null = Stop-InsertSession $insertSession 'ROLLBACK' }
        # Se a corrida não foi montada, espera o pedido pendente terminar para não vazar para o caso B.
        if ($deleteTask -and -not $deleteTask.IsCompleted) { try { $null = $deleteTask.Wait(35000) } catch { } }
        if ($insertSession) {
            $closed = $false
            try {
                $closed = $null -ne (Wait-SqlRow @"
SELECT 'encerrada' WHERE NOT EXISTS (SELECT 1 FROM pg_stat_activity WHERE application_name = '$appName');
"@ 10)
            }
            catch { Write-Host (Hide-Email "  aviso: $($_.Exception.Message)") }
            Test-Check 'nenhuma sessão psql do roteiro ficou aberta no banco' $closed
        }
    }

    Add-Line
    Add-Line "**Pedido:** ``DELETE /v1/categories/$categoryId`` - **status da resposta:** $($response.Status)"
    Add-Line
    Add-Block 'Corpo da resposta (bruto)' $response.Content
    $after = Get-Snapshot
    Add-Snapshot 'DEPOIS' $after

    $body = $response.Body
    $properties = if ($body) { (@($body.PSObject.Properties.Name) | Sort-Object) -join ',' } else { '' }
    Test-Check 'status da resposta 409' ($response.Status -eq 409) "recebido: $($response.Status)"
    Test-Check 'campo code igual a 409' ($body.code -eq 409) "recebido: $($body.code)"
    Test-Check 'mensagem exatamente igual à mensagem de bloqueio da spec, com "1 lançamento"' ($body.message -ceq (Get-BlockedMessage $title)) "recebida: $($body.message)"
    Test-Check 'corpo só com os campos code, data, errors e message' ($properties -ceq 'code,data,errors,message') "campos: $properties"
    Test-Check 'campos data e errors nulos' ($null -ne $body -and $null -eq $body.data -and $null -eq $body.errors)
    Test-Check 'corpo sem texto de exceção, pilha ou mensagem do banco' (Test-CleanBody $response.Content)
    Test-Check 'categorias idênticas antes e depois (a categoria continua existindo)' (
        ($before.Categories -join "`n") -ceq ($after.Categories -join "`n"))
    Test-Check 'lançamentos que já existiam idênticos antes e depois' (
        ($before.Transactions -join "`n") -ceq (@($after.Transactions -notmatch $inCategory) -join "`n"))
    $added = @($after.Transactions -match $inCategory)
    Test-Check 'o lançamento de 20,00 (saque, gravado -20,00) continua na categoria, e é o único' (
        $added.Count -eq 1 -and [decimal] ($added[0] | ConvertFrom-Json).Amount -eq -20)
    Add-Line

    # Lido e fechado antes do caso B, que também pode gerar Error do EF (POST que perde a corrida).
    Add-ForcedRaceLog (Get-ApiLog $logSince) $logSince
}

function Add-ForcedRaceLog($Log, [string] $Since) {
    Start-Case 'Log da API no caso A'
    Add-Line "Comando: ``docker logs --since $Since $ApiContainer``, lido antes do caso B. Linhas: $($Log.Lines.Count). Só os blocos de erro do EF são copiados."
    Add-Line
    Test-NoFailureLog $Log
    # Controle positivo: sem o DELETE na janela, as ausências acima não provam nada.
    Test-Check 'log do período contém o DELETE de categoria' ($Log.Text.Contains('DELETE FROM "Category"'))
    Add-Line

    $blocks = @(Get-LogBlocks $Log.Lines)
    $errors = @($blocks | Where-Object { $_.Level -in 'fail', 'crit' -and $_.Category -like 'Microsoft.EntityFrameworkCore*' })
    $others = @($blocks | Where-Object { $_.Level -in 'fail', 'crit' -and $_.Category -notlike 'Microsoft.EntityFrameworkCore*' })

    Add-Line '### Erros do EF Core no bloqueio por 23503'
    Add-Line
    Add-Line "O EF Core gravou erro (fail/crit) no período: **$(Format-YesNo ($errors.Count -gt 0))** ($($errors.Count) bloco(s))."
    Add-Line
    Add-EfTable $errors
    if ($others.Count -gt 0) {
        Add-Line "Erros de outras categorias no período: $((@($others.Category) | Sort-Object -Unique) -join ', ')."
        Add-Line
    }
    foreach ($block in $errors) {
        $kept = @($block.Lines | Where-Object { $_ -notmatch '^\s+at ' })
        $omitted = $block.Lines.Count - $kept.Count
        Add-Block "$($block.Category)[$($block.Event)] ($omitted linha(s) de pilha omitida(s))" ($kept -join "`n") 'text'
    }

    $errorText = ($errors | ForEach-Object { $_.Lines -join "`n" }) -join "`n"
    $errorHasUser = Test-HasTestUser $errorText
    $errorHasEmail = $errorHasUser -or (Test-HasEmail $errorText)
    $logHasUser = Test-HasTestUser $Log.Text
    $logHasEmail = $logHasUser -or (Test-HasEmail $Log.Text)
    Add-Line '### Resultado: e-mail no log'
    Add-Line
    Add-Line "- Blocos de erro do EF: e-mail do usuário de teste: **$(Format-YesNo $errorHasUser)**; qualquer e-mail: **$(Format-YesNo $errorHasEmail)**."
    Add-Line "- Log inteiro do período (todos os níveis): e-mail do usuário de teste: **$(Format-YesNo $logHasUser)**; qualquer e-mail: **$(Format-YesNo $logHasEmail)**."
    $script:EmailFinding = if ($errorHasEmail) {
        'HÁ e-mail nos erros do EF Core: levar ao PO'
    }
    elseif ($logHasEmail) {
        'não há e-mail nos erros do EF Core, mas HÁ em outro trecho do log do período: levar ao PO'
    }
    elseif ($errors.Count -eq 0) {
        'o EF Core não gravou erro no período e não há e-mail no log'
    }
    else { 'não há e-mail nos erros do EF Core nem no resto do log do período' }
    Add-Line "- **Conclusão: $($script:EmailFinding).**"
    Add-Line
    Write-Host "  RESULTADO: $($errors.Count) erro(s) do EF; $($script:EmailFinding)." -ForegroundColor Yellow

    if ($errors.Count -gt 0) {
        Add-Line '**Para o suporte:** no bloqueio por `23503`, os erros do EF listados acima são esperados e não são falha inesperada. O registro de falha é só o do `IFailureLog`.'
        Add-Line
    }
}

#endregion

#region Caso B

function Invoke-NaturalRace {
    Start-Case "Caso B - Corrida natural pela API ($Repetitions repetições)"
    Add-Line 'Duas sessões da mesma conta: uma manda o `DELETE` da categoria vazia e a outra o `POST` do lançamento de 20,00. A ordem de envio alterna e o intervalo varia de 0 a 10 ms.'
    Add-Line

    $before = Get-Snapshot
    $logSince = Get-DockerTime
    $delays = 0, 1, 3, 6, 10

    $results = @(for ($i = 0; $i -lt $Repetitions; $i++) {
            $title = "Corrida $($i + 1)"
            $categoryId = New-Category $title
            $json = Get-TransactionJson $categoryId "Lançamento $($i + 1)" 20.00
            $delay = $delays[[int] [Math]::Floor($i / 2) % $delays.Count]
            $deleteFirst = $i % 2 -eq 0

            if ($deleteFirst) { $deleteTask = Start-DeleteRequest $categoryId } else { $postTask = Start-PostRequest $json }
            if ($delay) { Start-Sleep -Milliseconds $delay }
            if ($deleteFirst) { $postTask = Start-PostRequest $json } else { $deleteTask = Start-DeleteRequest $categoryId }

            [pscustomobject] @{
                Number = $i + 1; Title = $title; CategoryId = $categoryId
                Order  = "$(if ($deleteFirst) { 'DELETE' } else { 'POST' }) primeiro, $delay ms"
                Delete = Wait-Response $deleteTask
                Post   = Wait-Response $postTask
            }
        })

    $after = Get-Snapshot
    $blocked = 0; $deleted = 0; $postNotFound = 0; $postForeignKey = 0
    $rows = [System.Collections.Generic.List[string]]::new()
    foreach ($result in $results) {
        $exists = @($after.Categories -match ('^\{"Id":' + $result.CategoryId + ',')).Count -eq 1
        $lines = @($after.Transactions -match ('"CategoryId":' + $result.CategoryId + ','))
        $delete = $result.Delete
        $post = $result.Post
        $deleteOk = $delete.Status -eq $delete.Body.code -and (Test-CleanBody $delete.Content)

        $final = 'NÃO ACEITO'
        if ($deleteOk -and $delete.Status -eq 409 -and $delete.Body.message -ceq (Get-BlockedMessage $result.Title) -and
            $post.Status -eq 201 -and $exists -and $lines.Count -eq 1) {
            $row = $lines[0] | ConvertFrom-Json
            if ([long] $row.Id -eq [long] $post.Body.data.id -and [decimal] $row.Amount -eq -20) {
                $final = 'bloqueio; lançamento mantido'
                $blocked++
            }
        }
        elseif ($deleteOk -and $delete.Status -eq 200 -and $delete.Body.message -ceq $SuccessMessage -and
            $post.Status -eq 400 -and -not $exists -and $lines.Count -eq 0) {
            $final = 'exclusão concluída; lançamento não registrado'
            $deleted++
            # A checagem do POST não achou a categoria, ou o INSERT foi recusado pela FK.
            if ($post.Body.message -ceq 'Categoria não encontrada') { $postNotFound++ } else { $postForeignKey++ }
        }

        $rows.Add("| $($result.Number) | $($result.CategoryId) | $($result.Order) | $($delete.Status) | $($post.Status) | $(if ($exists) { 'existe' } else { 'excluída' }) | $($lines.Count) | $final |")
        Test-Check "repetição $($result.Number): $final" ($final -ne 'NÃO ACEITO') `
            "DELETE $($delete.Status): $($delete.Content) / POST $($post.Status): $($post.Content) / categoria existe: $exists / lançamentos: $($lines.Count)"
    }
    Add-Line
    Add-Line '| # | Categoria | Envio | DELETE | POST | Categoria no banco | Lançamentos | Final |'
    Add-Line '|---|---|---|---|---|---|---|---|'
    foreach ($row in $rows) { Add-Line $row }
    Add-Line

    $created = @($results | Where-Object { $_.Post.Status -eq 201 })
    Test-Check "as $Repetitions repetições foram executadas" ($results.Count -eq $Repetitions)
    Test-Check 'nenhum lançamento excluído: todo POST 201 tem o seu lançamento no banco' (
        @($created | Where-Object { @($after.Transactions -match ('^\{"Id":' + [long] $_.Post.Body.data.id + ',')).Count -ne 1 }).Count -eq 0)
    # Ids crescem: os dados anteriores às repetições são sempre as primeiras linhas da consulta.
    Test-Check 'dados anteriores às repetições idênticos (categorias e lançamentos)' (
        (@($after.Categories | Select-Object -First $before.Categories.Count) -join "`n") -ceq ($before.Categories -join "`n") -and
        (@($after.Transactions | Select-Object -First $before.Transactions.Count) -join "`n") -ceq ($before.Transactions -join "`n"))
    Test-Check 'total de lançamentos igual aos anteriores mais os POST 201' (
        $after.Transactions.Count -eq $before.Transactions.Count + $created.Count)

    $log = Get-ApiLog $logSince
    Test-NoFailureLog $log
    Test-Check 'log do período contém comandos nas categorias criadas (janela válida)' ($log.Text.Contains('INSERT INTO "Category"'))
    Add-Line

    $errors = @(Get-LogBlocks $log.Lines | Where-Object { $_.Level -in 'fail', 'crit' -and $_.Category -like 'Microsoft.EntityFrameworkCore*' })
    $updateTexts = @($errors | Where-Object Category -EQ 'Microsoft.EntityFrameworkCore.Update' | ForEach-Object { $_.Lines -join "`n" })
    $deleteBy23503 = @($updateTexts | Where-Object { $_.Contains('23503') -and $_.Contains('update or delete on table "Category"') }).Count
    $insertBy23503 = @($updateTexts | Where-Object { $_.Contains('23503') -and $_.Contains('insert or update on table "Transaction"') }).Count

    Add-Line '**Contagem dos finais (informativa)**'
    Add-Line
    Add-Line "- Bloqueio, com o lançamento mantido: **$blocked**. Desses, pelo log do EF, recusados pela FK (23503): $deleteBy23503; os demais, pela checagem prévia."
    Add-Line "- Exclusão concluída, com o lançamento não registrado: **$deleted**. POST com ""Categoria não encontrada"": $postNotFound; POST com outro texto (recusa da FK, com texto técnico): $postForeignKey ($insertBy23503 no log do EF)."
    Add-Line "- Final não aceito: **$($results.Count - $blocked - $deleted)**."
    Add-Line
    Write-Host "  RESULTADO: bloqueio $blocked (23503: $deleteBy23503); exclusão concluída $deleted." -ForegroundColor Yellow

    Add-Line '**Erros do EF Core no caso B** (inclui os do POST que perdeu a corrida, fora do escopo da mudança)'
    Add-Line
    Add-EfTable $errors
    $hasEmail = (Test-HasEmail $log.Text) -or (Test-HasTestUser $log.Text)
    Add-Line "E-mail em qualquer trecho do log do caso B: **$(Format-YesNo $hasEmail)**."
    Add-Line
    if ($hasEmail) { $script:EmailFinding += '; HÁ e-mail no log do caso B: levar ao PO' }
}

#endregion

try {
    Add-Line '# Roteiro da corrida (D11) - exclusão da categoria e registro de lançamento, com a quantidade na mensagem'
    Add-Line
    Add-Line "- Início: $([DateTime]::UtcNow.ToString('yyyy-MM-dd HH:mm:ss')) UTC ($(Get-Date -Format 'yyyy-MM-dd HH:mm:ss zzz') local)"
    Add-Line "- API: $ApiUrl; contêineres: $ApiContainer e $DbContainer"
    Add-Line '- Script: `estudo/d11/roteiro-corrida.ps1`'

    #region Pré-requisitos

    if (-not (Get-Command docker -CommandType Application -ErrorAction SilentlyContinue)) {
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

    # Com CASCADE, o caso A apagaria o lançamento em vez de receber o 23503. 'r' = RESTRICT.
    $foreignKey = @(Invoke-Sql "SELECT confdeltype FROM pg_constraint WHERE conname = 'FK_Transaction_Category_CategoryId';")
    if ($foreignKey.Count -ne 1 -or $foreignKey[0] -cne 'r') {
        throw "A FK FK_Transaction_Category_CategoryId não está em RESTRICT (lido: '$($foreignKey -join ',')')."
    }
    Add-Line "- FK em RESTRICT; PostgreSQL $(@(Invoke-Sql 'SHOW server_version;')[0])"

    #endregion

    #region Usuário e dados

    $email = "corrida-$([Guid]::NewGuid().ToString('N'))@teste.local"
    $credentials = @{ email = $email; password = "Senha#1$([Guid]::NewGuid().ToString('N'))" }
    Assert-Status (Invoke-Api -Method Post -Path '/v1/Identity/register' -Body $credentials) 200 'criar a conta de teste'
    $session = New-LoginSession $credentials
    $deleteClient = New-HttpClient $session
    $postClient = New-HttpClient (New-LoginSession $credentials)
    $credentials = $null
    Add-Line "- Usuário de teste: $email, com duas sessões (senha e cookies não são gravados)"

    # Categoria de controle: prova que nada além da corrida muda.
    $marketId = New-Category 'Mercado'
    $null = New-Transaction $marketId 'Compra 1' 50.00
    $null = New-Transaction $marketId 'Compra 2' 120.00

    # Se a API usar outro banco, as consultas locais viriam vazias e as comparações não provariam nada.
    $start = Get-Snapshot
    if ($start.Categories.Count -ne 1 -or $start.Transactions.Count -ne 2) {
        throw "Os dados criados pela API não apareceram no PostgreSQL do contêiner $DbContainer. A API está usando outro banco?"
    }
    Add-Line "- Categoria de controle ""Mercado"" (id $marketId), com 2 lançamentos, conferida no PostgreSQL do Docker"
    Add-Line

    # Abre as conexões das duas sessões (e confere os cookies), para a primeira corrida não pagar esse custo.
    foreach ($client in $deleteClient, $postClient) {
        $warmUp = Wait-Response $client.GetAsync("$ApiUrl/v1/categories")
        if ($warmUp.Status -ne 200) { throw "A sessão de teste não foi aceita pela API: status $($warmUp.Status)." }
    }

    #endregion

    Invoke-ForcedRace
    Invoke-NaturalRace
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
    foreach ($client in $deleteClient, $postClient) { if ($client) { $client.Dispose() } }

    Add-Line '## Resumo final'
    Add-Line
    Add-Line "- Verificações executadas: $($script:Checks)"
    Add-Line "- Falhas: $($script:Failures)"
    Add-Line "- Resultado: $(if ($script:Failures -eq 0) { 'OK' } else { 'FALHOU' })"
    foreach ($item in $Summary) { Add-Line "  - $item" }
    Add-Line "- **E-mail nos logs (não conta como falha):** $($script:EmailFinding)."

    [System.IO.File]::WriteAllText($ResultPath, $Evidence.ToString(), [System.Text.UTF8Encoding]::new($false))
    Write-Host "`nVerificações: $($script:Checks); falhas: $($script:Failures). Evidência: $ResultPath"
}

if ($script:Failures -gt 0) { exit 1 }
exit 0
