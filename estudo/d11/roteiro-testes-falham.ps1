# Confere que os testes novos falham quando o código que eles protegem é retirado (tarefas 2.1, 3.1 e 3.3)
# e compila os testes E2E (tarefa 4.1). Altera CategoryHandler.cs por instantes e o devolve byte a byte.
#   pwsh -File estudo/d11/roteiro-testes-falham.ps1
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.Encoding]::UTF8
Set-Location (Resolve-Path "$PSScriptRoot/../..")

$handler = (Resolve-Path 'ClaudeStore.Api/Handlers/CategoryHandler.cs').Path
$resultPath = Join-Path $PSScriptRoot 'testes-falham-resultado.txt'
$original = [IO.File]::ReadAllBytes($handler)
$text = [IO.File]::ReadAllText($handler)

$cases = @(
    @{ Task = '2.1'; What = 'contagem sem filtro por dono'
       Pattern = '\s*&&\s*x\.UserId == userId\)'; New = ')'
       Test = 'Delete_CategoriaComLancamentoDeOutroUsuario_ContaSoOsLancamentosDoDono' }
    @{ Task = '3.1'; What = 'sem a nova contagem depois da recusa do banco'
       Pattern = '(?m)^(\s+)transactionCount = await CountTransactionsAsync\([^)]*\);'; New = '$1await Task.CompletedTask;'
       Test = 'Delete_LancamentoRegistradoDuranteAExclusao_InformaUmLancamentoDoDono' }
    @{ Task = '3.3'; What = 'nova contagem sem try/catch próprio'
       Pattern = '(?s)int\? transactionCount = null;\s*try\s*\{\s*transactionCount = (await [^;]+;)\s*\}\s*catch \(Exception\)\s*\{[^}]*\}'; New = 'int? transactionCount = $1'
       Test = 'Delete_FalhaAoContarDepoisDoBloqueio_Retorna409SemNumeroESemRegistroDeFalha' }
)

$lines = @()
try {
    foreach ($case in $cases) {
        $changed = [regex]::Replace($text, $case.Pattern, $case.New)
        if ($changed -ceq $text) { throw "Tarefa $($case.Task): o trecho a retirar não foi encontrado." }
        [IO.File]::WriteAllText($handler, $changed, [Text.UTF8Encoding]::new($true))
        Write-Host "Tarefa $($case.Task): rodando o teste com o código retirado..."
        $output = dotnet test ClaudeStore.Tests --filter "FullyQualifiedName~$($case.Test)" 2>&1 | Out-String
        $failed = $output -match '(Com falha|Failed):\s+1\b'
        $verdict = if ($failed) { 'OK (o teste falhou, como esperado)' } else { 'PROBLEMA (o teste não falhou)' }
        $lines += "Tarefa $($case.Task) - $($case.What): $verdict"
        [IO.File]::WriteAllBytes($handler, $original)
    }
}
finally {
    [IO.File]::WriteAllBytes($handler, $original)
}

Write-Host 'Recompilando com o código original...'
dotnet build | Out-Null
$lines += "Solução recompilada com o código original: $(if ($LASTEXITCODE -eq 0) { 'OK' } else { 'PROBLEMA' })"
dotnet build ClaudeStore.E2E | Out-Null
$lines += "Tarefa 4.1 - compilação do ClaudeStore.E2E: $(if ($LASTEXITCODE -eq 0) { 'OK' } else { 'PROBLEMA' })"

[IO.File]::WriteAllLines($resultPath, [string[]]$lines)
$lines | ForEach-Object { Write-Host $_ }
