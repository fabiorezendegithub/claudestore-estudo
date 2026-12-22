#Requires -Version 7.3
<#
  Roteiro 8.3 (mudança impedir-exclusao-categoria-com-lancamentos): dono e autenticação na exclusão
  de categoria, contra o PostgreSQL do Docker, com consulta SQL antes e depois.

  Como rodar (na raiz do repositório, com a aplicação já no ar):
      pwsh -File estudo/d10/roteiro-8.3-dono-autenticacao.ps1

  O script NÃO sobe, para nem reconstrói contêineres. O SQL é somente leitura (SELECT).
  Cria dois usuários de teste novos (A e B); as contas e os dados criados ficam no banco local.
  A única exclusão esperada é a de "Teste", a categoria vazia de A, pelo próprio dono.
  Senhas e cookies existem apenas em memória. Os e-mails são mascarados na tela e na evidência.

  Evidência: estudo/d10/roteiro-8.3-resultado.md (sobrescrita a cada execução).
  Saída: 0 se todas as verificações passarem; 1 caso contrário.

  Sem autenticação: a spec exige que o pedido seja recusado e não fixa o status. O script aceita
  302 (redirecionamento para o login) ou 401 e registra o que foi observado sem e com o cabeçalho
  X-Requested-With: XMLHttpRequest. Esses pedidos usam HttpClient com AllowAutoRedirect desligado,
  e não Invoke-WebRequest -MaximumRedirection 0, que trata o 302 como erro.

  O log da API não é conferido: a 8.3 e os cenários dela não falam de registro de falha.
#>

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$PSNativeCommandUseErrorActionPreference = $false
$PSNativeCommandArgumentPassing = 'Standard'
# psql escreve em UTF-8; sem isto, os acentos chegam corrompidos.
[Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)
$OutputEncoding = [System.Text.UTF8Encoding]::new($false)

$ApiUrl = 'http://localhost:5500'
$ApiContainer = 'claudestore-api'
$DbContainer = 'claudestore-postgres'
$ResultPath = Join-Path $PSScriptRoot 'roteiro-8.3-resultado.md'
$NotFoundMessage = 'Categoria não encontrada'
$SuccessMessage = 'Categoria removida com sucesso'
$Withdraw = 2   # ETransactionType.Withdraw

$Evidence = [System.Text.StringBuilder]::new()
$Summary = [System.Collections.Generic.List[string]]::new()
$script:Failures = 0
$script:Checks = 0
$script:CurrentCase = 'Preparação'
$userA = $null
$userB = $null

#region Saída e evidência

# UserId é o e-mail do usuário: todo texto é mascarado só na hora de exibir ou gravar.
function Hide-Email([string] $Text) {
    $Text -replace 'roteiro83-(a|b)-[0-9a-f]+@teste\.local', 'roteiro83-$1-***@teste.local'
}

function Add-Line([string] $Text = '') {
    [void] $Evidence.AppendLine((Hide-Email $Text))
}

function Add-Block([string] $Title, [string] $Content, [string] $Language = 'json') {
    Add-Line "**$Title**"
    Add-Line
    Add-Line "``````$Language"
    Add-Line ($(if ($Content) { $Content } else { '(vazio)' }))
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

# DELETE sem cookie, sem seguir redirecionamento, com ou sem X-Requested-With.
function Invoke-AnonymousDelete([long] $CategoryId, [bool] $WithAjaxHeader) {
    $handler = [System.Net.Http.HttpClientHandler]::new()
    $handler.AllowAutoRedirect = $false
    $handler.UseCookies = $false
    $client = [System.Net.Http.HttpClient]::new($handler)
    try {
        $client.Timeout = [TimeSpan]::FromSeconds(30)
        $request = [System.Net.Http.HttpRequestMessage]::new(
            [System.Net.Http.HttpMethod]::Delete, "$ApiUrl/v1/categories/$CategoryId")
        if ($WithAjaxHeader) { $request.Headers.Add('X-Requested-With', 'XMLHttpRequest') }
        $response = $client.SendAsync($request).GetAwaiter().GetResult()

        # Só o caminho do Location, sem a query string.
        $location = $response.Headers.Location
        $path = if ($null -eq $location) { $null }
        elseif ($location.IsAbsoluteUri) { $location.AbsolutePath }
        else { $location.OriginalString.Split('?')[0] }

        [pscustomobject] @{
            Status   = [int] $response.StatusCode
            Location = $path
            Content  = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
        }
    }
    finally {
        $client.Dispose()
    }
}

function Assert-Status($Response, [int] $Expected, [string] $Action) {
    if ([int] $Response.StatusCode -ne $Expected) {
        throw "Falha ao ${Action}: status $($Response.StatusCode) (esperado $Expected). Corpo: $($Response.Content)"
    }
}

# Cria a conta e entra por cookie; cada usuário tem a própria sessão.
function New-TestUser([string] $Label) {
    $userEmail = "roteiro83-$Label-$([Guid]::NewGuid().ToString('N'))@teste.local"
    $credentials = @{ email = $userEmail; password = "Senha#1$([Guid]::NewGuid().ToString('N'))" }

    Assert-Status (Invoke-Api -Method Post -Path '/v1/Identity/register' -Body $credentials) 200 'criar a conta de teste'

    $login = Invoke-WebRequest -Method Post -Uri "$ApiUrl/v1/Identity/login?useCookies=true" `
        -Headers @{ 'X-Requested-With' = 'XMLHttpRequest' } -ContentType 'application/json' `
        -Body ($credentials | ConvertTo-Json -Compress) -SessionVariable newSession -SkipHttpErrorCheck -TimeoutSec 30
    Assert-Status $login 200 'entrar com a conta de teste'

    [pscustomobject] @{ Email = $userEmail; Session = $newSession }
}

function New-Category($User, [string] $Title) {
    $response = Invoke-Api -Method Post -Path '/v1/categories' -WebSession $User.Session `
        -Body @{ title = $Title; description = 'Criada pelo roteiro 8.3' }
    Assert-Status $response 201 "criar a categoria $Title"
    [long] (($response.Content | ConvertFrom-Json).data.id)
}

# Amount sempre positivo no pedido: para saque (Withdraw) a API grava o valor negativo.
function New-Transaction($User, [long] $CategoryId, [string] $Title, [decimal] $Amount) {
    $response = Invoke-Api -Method Post -Path '/v1/transactions' -WebSession $User.Session -Body @{
        title            = $Title
        amount           = $Amount
        type             = $Withdraw
        paidOrReceivedAt = $null
        categoryId       = $CategoryId
    }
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

# TODAS as categorias e TODOS os lançamentos de A e de B. Os e-mails são gerados pelo próprio
# script (letras, dígitos, "-", "@" e "."), por isso podem ser interpolados no SQL.
function Get-Snapshot {
    $owners = "'$($userA.Email)', '$($userB.Email)'"
    $categories = @(Invoke-Sql @"
SELECT row_to_json(t) FROM (
    SELECT "Id", "Title", "Description", "UserId", "CreatedAtUtc", "UpdateAtUtc"
    FROM "Category" WHERE "UserId" IN ($owners) ORDER BY "Id") t;
"@)
    $transactions = @(Invoke-Sql @"
SELECT row_to_json(t) FROM (
    SELECT "Id", "Title", "Type", "Amount", "PaidOrReceivedAt", "CategoryId", "UserId", "CreatedAtUtc", "UpdateAtUtc"
    FROM "Transaction" WHERE "UserId" IN ($owners) ORDER BY "Id") t;
"@)
    # Se a API usar outro banco, a consulta local viria vazia e as comparações não provariam nada.
    if ($categories.Count -eq 0) {
        throw "Nenhuma categoria dos usuários de teste no PostgreSQL do contêiner $DbContainer. A API está usando outro banco?"
    }
    [pscustomobject] @{ Categories = $categories; Transactions = $transactions }
}

function Add-Snapshot([string] $Title, $Snapshot) {
    Add-Block "$Title - tabela ""Category"" (todas de A e B)" ($Snapshot.Categories -join "`n")
    Add-Block "$Title - tabela ""Transaction"" (todos de A e B)" ($Snapshot.Transactions -join "`n")
}

function Test-Unchanged($Before, $After) {
    Test-Check 'categorias de A e B idênticas antes e depois (nenhuma sumiu)' (
        ($Before.Categories -join "`n") -ceq ($After.Categories -join "`n"))
    Test-Check 'lançamentos de A e B idênticos antes e depois' (
        ($Before.Transactions -join "`n") -ceq ($After.Transactions -join "`n"))
}

function Get-LinesOfCategory($Snapshot, [long] $CategoryId) {
    @($Snapshot.Transactions -match ('"CategoryId":' + $CategoryId + ','))
}

#endregion

#region Verificações dos casos

# Três cenários sem cookie: cada um é pedido sem e com X-Requested-With.
function Test-Unauthenticated {
    param([string] $CaseName, [long] $CategoryId, [bool] $Exists, [int] $ExpectedTransactions)

    Start-Case $CaseName
    $before = Get-Snapshot
    Add-Snapshot 'ANTES' $before

    $idPattern = '^\{"Id":' + $CategoryId + ','
    if ($Exists) {
        Test-Check "ANTES: a categoria $CategoryId existe" (@($before.Categories -match $idPattern).Count -eq 1)
    }
    else {
        Test-Check "ANTES: a categoria $CategoryId não existe" (-not (Test-CategoryExists $CategoryId))
    }
    Test-Check "ANTES: a categoria $CategoryId tem $ExpectedTransactions lançamento(s)" (
        (Get-LinesOfCategory $before $CategoryId).Count -eq $ExpectedTransactions)
    Add-Line

    foreach ($withHeader in $false, $true) {
        $form = if ($withHeader) { 'com X-Requested-With: XMLHttpRequest' } else { 'sem X-Requested-With' }
        $response = Invoke-AnonymousDelete $CategoryId $withHeader
        $location = if ($response.Location) { $response.Location } else { '(ausente)' }
        Add-Line "**Pedido sem cookie, ${form}:** ``DELETE /v1/categories/$CategoryId``"
        Add-Line
        Add-Line "Status observado: $($response.Status); caminho do Location (sem query string): $location"
        Add-Line
        Add-Block 'Corpo da resposta (bruto)' $response.Content 'text'
        Write-Host "  observado ($form): status $($response.Status), Location $location"
        Test-Check "pedido recusado, $form (status 302 ou 401)" ($response.Status -in 302, 401) "recebido: $($response.Status)"
        Add-Line
    }

    $after = Get-Snapshot
    Add-Snapshot 'DEPOIS' $after
    Test-Unchanged $before $after
    if (-not $Exists) {
        Test-Check "DEPOIS: a categoria $CategoryId continua não existindo" (-not (Test-CategoryExists $CategoryId))
    }
    Add-Line
}

function Test-CategoryExists([long] $CategoryId) {
    @(Invoke-Sql "SELECT count(*) FROM ""Category"" WHERE ""Id"" = $CategoryId;")[0] -ne '0'
}

# B pede a exclusão e a resposta deve ser "Categoria não encontrada", sem nada mudar no banco.
function Invoke-DeleteByB([long] $CategoryId, [string] $Label) {
    $response = Invoke-Api -Method Delete -Path "/v1/categories/$CategoryId" -WebSession $userB.Session
    $status = [int] $response.StatusCode
    Add-Line "**Pedido de B ($Label):** ``DELETE /v1/categories/$CategoryId`` - **status da resposta:** $status"
    Add-Line
    Add-Block 'Corpo da resposta (bruto)' $response.Content

    $body = $response.Content | ConvertFrom-Json
    $properties = (@($body.PSObject.Properties.Name) | Sort-Object) -join ','
    Test-Check "${Label}: status da resposta 400" ($status -eq 400) "recebido: $status"
    Test-Check "${Label}: campo code igual a 400" ($body.code -eq 400) "recebido: $($body.code)"
    Test-Check "${Label}: mensagem exatamente '$NotFoundMessage' (sem a de bloqueio)" ($body.message -ceq $NotFoundMessage) "recebida: $($body.message)"
    Test-Check "${Label}: corpo só com os campos code, data, errors e message" ($properties -ceq 'code,data,errors,message') "campos: $properties"
    Test-Check "${Label}: campos data e errors nulos" ($null -eq $body.data -and $null -eq $body.errors)
    Add-Line

    [pscustomobject] @{ Status = $status; Content = $response.Content }
}

# Outro usuário: compara a resposta para um id inexistente com a da categoria de A (nessa ordem).
function Test-OtherUser {
    param([string] $CaseName, [long] $CategoryId, [int] $ExpectedTransactions, [long] $MissingId)

    Start-Case $CaseName
    $before = Get-Snapshot
    Add-Snapshot 'ANTES' $before

    $ownerPattern = '^\{"Id":' + $CategoryId + ',.*"UserId":"' + [regex]::Escape($userA.Email) + '"'
    Test-Check "ANTES: a categoria $CategoryId existe e pertence a A" (@($before.Categories -match $ownerPattern).Count -eq 1)
    Test-Check "ANTES: a categoria $CategoryId tem $ExpectedTransactions lançamento(s)" (
        (Get-LinesOfCategory $before $CategoryId).Count -eq $ExpectedTransactions)
    Test-Check "ANTES: a categoria $MissingId não existe" (-not (Test-CategoryExists $MissingId))
    Add-Line

    $missing = Invoke-DeleteByB $MissingId 'categoria inexistente'
    $other = Invoke-DeleteByB $CategoryId 'categoria de A'

    Test-Check 'as duas respostas têm o mesmo status' ($missing.Status -eq $other.Status) "$($missing.Status) e $($other.Status)"
    Test-Check 'as duas respostas têm o corpo bruto idêntico' ($missing.Content -ceq $other.Content)
    Add-Line

    $after = Get-Snapshot
    Add-Snapshot 'DEPOIS' $after
    Test-Unchanged $before $after
    Add-Line
}

#endregion

try {
    Add-Line '# Roteiro 8.3 - dono e autenticação na exclusão de categoria'
    Add-Line
    Add-Line "- Início: $([DateTime]::UtcNow.ToString('yyyy-MM-dd HH:mm:ss')) UTC ($(Get-Date -Format 'yyyy-MM-dd HH:mm:ss zzz') local)"
    Add-Line "- API: $ApiUrl; contêineres: $ApiContainer e $DbContainer"
    Add-Line '- Script: `estudo/d10/roteiro-8.3-dono-autenticacao.ps1`'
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

    #endregion

    #region Usuários e dados

    $userA = New-TestUser 'a'
    $userB = New-TestUser 'b'

    # Os números 7, 8 e 5 da spec são exemplos; os ids reais são os gerados pelo banco.
    $marketId = New-Category $userA 'Mercado'   # categoria 7 da spec: 3 lançamentos
    $null = New-Transaction $userA $marketId 'Compra 1' 50.00
    $null = New-Transaction $userA $marketId 'Compra 2' 120.00
    $null = New-Transaction $userA $marketId 'Compra 3' 35.90
    $reserveId = New-Category $userA 'Reserva'  # categoria 8 da spec: vazia
    $testId = New-Category $userA 'Teste'       # categoria 5 da spec: vazia
    # Acrescentada pelo roteiro: mostra que os dados de B também não mudam.
    $lazerId = New-Category $userB 'Lazer'
    $null = New-Transaction $userB $lazerId 'Cinema' 80.00

    # Id inexistente (999 da spec): o maior id da tabela mais 1.000.000. A sequência do banco não
    # chega lá durante o roteiro, e o 999 literal poderia existir depois de muitas execuções.
    $missingId = [long] @(Invoke-Sql 'SELECT COALESCE(MAX("Id"), 0) + 1000000 FROM "Category";')[0]

    $start = Get-Snapshot
    Add-Line "- Usuário A: $($userA.Email); usuária B: $($userB.Email) (senhas e cookies não são gravados)"
    Add-Line "- Ids: ""Mercado"" (7 da spec) = $marketId; ""Reserva"" (8 da spec) = $reserveId; ""Teste"" (5 da spec) = $testId; inexistente (999 da spec) = $missingId (maior id da tabela + 1.000.000)"
    Add-Line "- Lançamentos de ""Mercado"": saques de 50,00, 120,00 e 35,90 (gravados negativos); a spec não fixa os valores nestes cenários."
    Add-Line
    if ($start.Categories.Count -ne 4 -or $start.Transactions.Count -ne 4) {
        throw "Preparação inesperada: $($start.Categories.Count) categoria(s) e $($start.Transactions.Count) lançamento(s) (esperados 4 e 4)."
    }

    #endregion

    Test-Unauthenticated -CaseName 'Caso 1 - Sem autenticação: categoria com 3 lançamentos' `
        -CategoryId $marketId -Exists $true -ExpectedTransactions 3
    Test-Unauthenticated -CaseName 'Caso 2 - Sem autenticação: categoria vazia' `
        -CategoryId $testId -Exists $true -ExpectedTransactions 0
    Test-Unauthenticated -CaseName 'Caso 3 - Sem autenticação: categoria inexistente' `
        -CategoryId $missingId -Exists $false -ExpectedTransactions 0

    Test-OtherUser -CaseName 'Caso 4 - Outro usuário: categoria de A com 3 lançamentos (e resposta idêntica)' `
        -CategoryId $marketId -ExpectedTransactions 3 -MissingId $missingId
    Test-OtherUser -CaseName 'Caso 5 - Outro usuário: categoria de A vazia (e resposta idêntica)' `
        -CategoryId $reserveId -ExpectedTransactions 0 -MissingId $missingId

    #region Dono exclui a própria categoria vazia

    Start-Case 'Caso 6 - Dono exclui a própria categoria vazia'
    $before = Get-Snapshot
    Add-Snapshot 'ANTES' $before

    $testPattern = '^\{"Id":' + $testId + ','
    Test-Check 'ANTES: "Teste" existe e tem 0 lançamentos' (
        @($before.Categories -match $testPattern).Count -eq 1 -and (Get-LinesOfCategory $before $testId).Count -eq 0)

    $response = Invoke-Api -Method Delete -Path "/v1/categories/$testId" -WebSession $userA.Session
    $status = [int] $response.StatusCode
    Add-Line
    Add-Line "**Pedido de A:** ``DELETE /v1/categories/$testId`` - **status da resposta:** $status"
    Add-Line
    Add-Block 'Corpo da resposta (bruto)' $response.Content

    $after = Get-Snapshot
    Add-Snapshot 'DEPOIS' $after

    $body = $response.Content | ConvertFrom-Json
    Test-Check 'status da resposta 200' ($status -eq 200) "recebido: $status"
    Test-Check "campo code igual a 200 e mensagem '$SuccessMessage'" ($body.code -eq 200 -and $body.message -ceq $SuccessMessage) "recebido: $($body.code), $($body.message)"
    Test-Check 'DEPOIS: "Teste" não existe mais' (@($after.Categories -match $testPattern).Count -eq 0)
    Test-Check 'DEPOIS: as outras categorias estão idênticas' (
        (@($before.Categories -notmatch $testPattern) -join "`n") -ceq ($after.Categories -join "`n"))
    Test-Check 'DEPOIS: todos os lançamentos estão idênticos' (
        ($before.Transactions -join "`n") -ceq ($after.Transactions -join "`n"))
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
