#Requires -Version 7.3
<#
  Roteiro 8.2 (mudança impedir-exclusao-categoria-com-lancamentos): exclusão de categoria sem
  lançamentos (vazia e esvaziada) e preservação dos lançamentos de outra categoria, contra o
  PostgreSQL do Docker, com consulta SQL antes e depois.

  Como rodar (na raiz do repositório, com a aplicação já no ar):
      pwsh -File estudo/d10/roteiro-8.2-exclusao.ps1

  O script NÃO sobe, para nem reconstrói contêineres. O SQL é somente leitura (SELECT).
  Cada caso cria um usuário de teste novo; as contas e os dados criados ficam no banco local.
  As únicas exclusões são pela API, de categorias e lançamentos criados pelo próprio script.
  Senha e cookie existem apenas em memória. O e-mail é mascarado na tela e na evidência.

  Evidência: estudo/d10/roteiro-8.2-resultado.md (sobrescrita a cada execução).
  Saída: 0 se todas as verificações passarem; 1 caso contrário.

  O log da API não é conferido: os cenários da 8.2 não falam de registro de falha.
  A mensagem da exclusão concluída ("Categoria removida com sucesso") vem de
  ClaudeStore.Api/Handlers/CategoryHandler.cs; a spec não fixa esse texto.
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
$ResultPath = Join-Path $PSScriptRoot 'roteiro-8.2-resultado.md'
$SuccessMessage = 'Categoria removida com sucesso'
$Withdraw = 2   # ETransactionType.Withdraw

$Evidence = [System.Text.StringBuilder]::new()
$Summary = [System.Collections.Generic.List[string]]::new()
$script:Failures = 0
$script:Checks = 0
$script:CurrentCase = 'Preparação'
$session = $null
$email = $null

#region Saída e evidência

# UserId é o e-mail do usuário: todo texto é mascarado só na hora de exibir ou gravar.
function Hide-Email([string] $Text) {
    $Text -replace 'roteiro82-[0-9a-f]+@teste\.local', 'roteiro82-***@teste.local'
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

# Cria a conta, entra por cookie e passa a usar essa sessão nos pedidos seguintes.
function New-TestUser {
    $script:email = "roteiro82-$([Guid]::NewGuid().ToString('N'))@teste.local"
    $credentials = @{ email = $script:email; password = "Senha#1$([Guid]::NewGuid().ToString('N'))" }

    Assert-Status (Invoke-Api -Method Post -Path '/v1/Identity/register' -Body $credentials) 200 'criar a conta de teste'

    $login = Invoke-WebRequest -Method Post -Uri "$ApiUrl/v1/Identity/login?useCookies=true" `
        -Headers @{ 'X-Requested-With' = 'XMLHttpRequest' } -ContentType 'application/json' `
        -Body ($credentials | ConvertTo-Json -Compress) -SessionVariable newSession -SkipHttpErrorCheck -TimeoutSec 30
    Assert-Status $login 200 'entrar com a conta de teste'
    $script:session = $newSession

    Add-Line "Usuário de teste: $($script:email) (senha e cookie não são gravados)"
    Add-Line
}

function New-Category([string] $Title) {
    $response = Invoke-Api -Method Post -Path '/v1/categories' -WebSession $session `
        -Body @{ title = $Title; description = 'Criada pelo roteiro 8.2' }
    Assert-Status $response 201 "criar a categoria $Title"
    [long] (($response.Content | ConvertFrom-Json).data.id)
}

# Amount sempre positivo no pedido: para saque (Withdraw) a API grava o valor negativo.
# Items: lista de hashtables com Title e Amount; todos são saques sem data de pagamento.
function New-Transactions([long] $CategoryId, [object[]] $Items) {
    foreach ($item in $Items) {
        $response = Invoke-Api -Method Post -Path '/v1/transactions' -WebSession $session -Body @{
            title            = $item.Title
            amount           = [decimal] $item.Amount
            type             = $Withdraw
            paidOrReceivedAt = $null
            categoryId       = $CategoryId
        }
        Assert-Status $response 201 "criar o lançamento $($item.Title)"
        [long] (($response.Content | ConvertFrom-Json).data.id)
    }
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

# TODAS as categorias e TODOS os lançamentos do usuário do caso. O e-mail é gerado pelo próprio
# script (letras, dígitos, "-", "@" e "."), por isso pode ser interpolado no SQL.
function Get-Snapshot {
    $categories = @(Invoke-Sql @"
SELECT row_to_json(t) FROM (
    SELECT "Id", "Title", "Description", "UserId", "CreatedAtUtc", "UpdateAtUtc"
    FROM "Category" WHERE "UserId" = '$email' ORDER BY "Id") t;
"@)
    $transactions = @(Invoke-Sql @"
SELECT row_to_json(t) FROM (
    SELECT "Id", "Title", "Type", "Amount", "PaidOrReceivedAt", "CategoryId", "UserId", "CreatedAtUtc", "UpdateAtUtc"
    FROM "Transaction" WHERE "UserId" = '$email' ORDER BY "Id") t;
"@)
    # Se a API usar outro banco, a consulta local viria vazia e as comparações não provariam nada.
    if ($categories.Count -eq 0) {
        throw "Nenhuma categoria do usuário de teste no PostgreSQL do contêiner $DbContainer. A API está usando outro banco?"
    }
    [pscustomobject] @{ Categories = $categories; Transactions = $transactions }
}

function Add-Snapshot([string] $Title, $Snapshot) {
    Add-Block "$Title - tabela ""Category"" (todas do usuário)" ($Snapshot.Categories -join "`n")
    Add-Block "$Title - tabela ""Transaction"" (todos do usuário)" ($Snapshot.Transactions -join "`n")
}

#endregion

#region Verificações dos casos

# Confere que cada lançamento criado está gravado, na categoria certa e com o valor do exemplo.
function Test-StoredItems($Snapshot, [long] $CategoryId, [long[]] $TransactionIds, [object[]] $Items) {
    for ($i = 0; $i -lt $Items.Count; $i++) {
        $stored = - [decimal] $Items[$i].Amount
        $line = @($Snapshot.Transactions -match ('^\{"Id":' + $TransactionIds[$i] + ','))
        $ok = $false
        if ($line.Count -eq 1) {
            $row = $line[0] | ConvertFrom-Json
            $ok = [decimal] $row.Amount -eq $stored -and [int] $row.Type -eq $Withdraw -and
                [long] $row.CategoryId -eq $CategoryId
        }
        Test-Check "lançamento '$($Items[$i].Title)' gravado na categoria $CategoryId com valor $stored (saque)" $ok
    }
}

# Pede a exclusão de uma categoria sem lançamentos e confere resposta, banco e lista.
function Test-CompletedDeletion {
    param([long] $CategoryId, [string] $CategoryTitle, [long[]] $OtherCategoryIds, [int] $ExpectedTransactions)

    $before = Get-Snapshot
    Add-Snapshot 'ANTES' $before

    $deletedPattern = '^\{"Id":' + $CategoryId + ','
    Test-Check "ANTES: '$CategoryTitle' existe" (@($before.Categories -match $deletedPattern).Count -eq 1)
    Test-Check "ANTES: '$CategoryTitle' tem 0 lançamentos" (
        @($before.Transactions -match ('"CategoryId":' + $CategoryId + ',')).Count -eq 0)
    Test-Check "ANTES: $($OtherCategoryIds.Count) outra(s) categoria(s) do usuário" (
        $before.Categories.Count -eq $OtherCategoryIds.Count + 1) "categorias: $($before.Categories.Count)"
    Test-Check "ANTES: $ExpectedTransactions lançamento(s) em outras categorias" (
        $before.Transactions.Count -eq $ExpectedTransactions) "encontrados: $($before.Transactions.Count)"

    $response = Invoke-Api -Method Delete -Path "/v1/categories/$CategoryId" -WebSession $session
    $status = [int] $response.StatusCode
    Add-Line
    Add-Line "**Pedido:** ``DELETE /v1/categories/$CategoryId`` - **status da resposta:** $status"
    Add-Line
    Add-Block 'Corpo da resposta (bruto)' $response.Content

    $after = Get-Snapshot
    Add-Snapshot 'DEPOIS' $after

    $body = $response.Content | ConvertFrom-Json
    $properties = (@($body.PSObject.Properties.Name) | Sort-Object) -join ','
    Add-Line "Mensagem decodificada: ""$($body.message)"""
    Add-Line

    Test-Check 'status da resposta 200' ($status -eq 200) "recebido: $status"
    Test-Check 'campo code igual a 200' ($body.code -eq 200) "recebido: $($body.code)"
    Test-Check "mensagem exatamente '$SuccessMessage' (sem bloqueio)" ($body.message -ceq $SuccessMessage) "recebida: $($body.message)"
    Test-Check 'corpo só com os campos code, data, errors e message' ($properties -ceq 'code,data,errors,message') "campos: $properties"
    Test-Check 'campo data traz a categoria excluída (id e título)' (
        $null -ne $body.data -and [long] $body.data.id -eq $CategoryId -and $body.data.title -ceq $CategoryTitle)
    Test-Check 'campo errors nulo' ($null -eq $body.errors)
    Test-Check 'corpo sem texto de exceção, pilha ou mensagem do banco' (
        $response.Content -notmatch '(?i)exception|stack ?trace|npgsql|23503|violates|constraint|foreign key|FK_|\bat (ClaudeStore|Microsoft|System)\.')
    Test-Check "DEPOIS: '$CategoryTitle' não existe mais" (@($after.Categories -match $deletedPattern).Count -eq 0)
    Test-Check 'DEPOIS: as outras categorias estão idênticas' (
        (@($before.Categories -notmatch $deletedPattern) -join "`n") -ceq ($after.Categories -join "`n") -and
        $after.Categories.Count -eq $OtherCategoryIds.Count)
    Test-Check 'DEPOIS: todos os lançamentos estão idênticos (mesma categoria e mesmos valores)' (
        ($before.Transactions -join "`n") -ceq ($after.Transactions -join "`n") -and
        $after.Transactions.Count -eq $ExpectedTransactions)

    $list = Invoke-Api -Method Get -Path '/v1/categories' -WebSession $session
    $listedIds = @(($list.Content | ConvertFrom-Json).data | ForEach-Object { [long] $_.id })
    Test-Check "'$CategoryTitle' não aparece na lista do usuário (GET /v1/categories)" (
        [int] $list.StatusCode -eq 200 -and $listedIds -notcontains $CategoryId)
    Test-Check 'as outras categorias continuam na lista' (
        @($OtherCategoryIds | Where-Object { $listedIds -notcontains $_ }).Count -eq 0)
    Add-Line
}

#endregion

try {
    Add-Line '# Roteiro 8.2 - exclusão de categoria sem lançamentos e preservação'
    Add-Line
    Add-Line "- Início: $([DateTime]::UtcNow.ToString('yyyy-MM-dd HH:mm:ss')) UTC ($(Get-Date -Format 'yyyy-MM-dd HH:mm:ss zzz') local)"
    Add-Line "- API: $ApiUrl; contêineres: $ApiContainer e $DbContainer"
    Add-Line '- Script: `estudo/d10/roteiro-8.2-exclusao.ps1`'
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

    # "Lazer" com 1 lançamento nos casos 1 e 3 é a testemunha de que nada mais muda.
    $witnessItems = @(@{ Title = 'Cinema'; Amount = 80 })

    #region Caso 1 - vazia

    Start-Case 'Caso 1 - Categoria vazia é excluída'
    New-TestUser
    $lazerId = New-Category 'Lazer'
    $witnessIds = [long[]] @(New-Transactions $lazerId $witnessItems)
    $testId = New-Category 'Teste'
    Test-StoredItems (Get-Snapshot) $lazerId $witnessIds $witnessItems
    Add-Line
    Test-CompletedDeletion -CategoryId $testId -CategoryTitle 'Teste' -OtherCategoryIds @($lazerId) -ExpectedTransactions 1

    #endregion

    #region Caso 2 - outra categoria

    Start-Case 'Caso 2 - Exclusão concluída não afeta lançamentos de outra categoria'
    Add-Line 'A spec não fixa os valores dos 2 lançamentos de "Mercado"; usados saques de 50,00 e 120,00 (gravados negativos).'
    Add-Line
    New-TestUser
    $marketItems = @(
        @{ Title = 'Compra 1'; Amount = 50.00 }
        @{ Title = 'Compra 2'; Amount = 120.00 }
    )
    $marketId = New-Category 'Mercado'
    $marketIds = [long[]] @(New-Transactions $marketId $marketItems)
    $testId = New-Category 'Teste'
    Test-StoredItems (Get-Snapshot) $marketId $marketIds $marketItems
    Add-Line
    Test-CompletedDeletion -CategoryId $testId -CategoryTitle 'Teste' -OtherCategoryIds @($marketId) -ExpectedTransactions 2

    #endregion

    #region Caso 3 - esvaziada

    Start-Case 'Caso 3 - Categoria esvaziada passa a poder ser excluída'
    Add-Line 'A spec não fixa os valores dos 3 lançamentos de "Mercado"; usados saques de 50,00, 120,00 e 35,90 (gravados negativos).'
    Add-Line
    New-TestUser
    $lazerId = New-Category 'Lazer'
    $witnessIds = [long[]] @(New-Transactions $lazerId $witnessItems)
    $emptiedItems = @(
        @{ Title = 'Compra 1'; Amount = 50.00 }
        @{ Title = 'Compra 2'; Amount = 120.00 }
        @{ Title = 'Compra 3'; Amount = 35.90 }
    )
    $emptiedId = New-Category 'Mercado'
    $emptiedIds = [long[]] @(New-Transactions $emptiedId $emptiedItems)

    $filled = Get-Snapshot
    Add-Snapshot 'ANTES DE EXCLUIR OS LANÇAMENTOS' $filled
    Test-StoredItems $filled $lazerId $witnessIds $witnessItems
    Test-StoredItems $filled $emptiedId $emptiedIds $emptiedItems
    Test-Check "'Mercado' tem exatamente 3 lançamentos" (
        @($filled.Transactions -match ('"CategoryId":' + $emptiedId + ',')).Count -eq 3)
    Add-Line

    foreach ($transactionId in $emptiedIds) {
        $response = Invoke-Api -Method Delete -Path "/v1/transactions/$transactionId" -WebSession $session
        Add-Line "**Pedido:** ``DELETE /v1/transactions/$transactionId`` - **status da resposta:** $([int] $response.StatusCode)"
        Add-Line
        Assert-Status $response 200 "excluir o lançamento $transactionId"
    }

    $emptied = Get-Snapshot
    Test-Check 'o lançamento de Lazer ficou idêntico depois de excluir os 3 de Mercado' (
        ($emptied.Transactions -join "`n") -ceq
        (@($filled.Transactions -notmatch ('"CategoryId":' + $emptiedId + ',')) -join "`n"))
    Add-Line
    Test-CompletedDeletion -CategoryId $emptiedId -CategoryTitle 'Mercado' -OtherCategoryIds @($lazerId) -ExpectedTransactions 1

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
