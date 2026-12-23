# Testa validar-openspec.ps1 em repositórios temporários, fora do projeto.
# Simula o Claude Code: chama o script com pwsh e manda o JSON do evento na entrada padrão.
# Uso: pwsh -NoProfile -File estudo/d12/testar-gatilho.ps1 [-PastaTemporaria <pasta>] [-Script <caminho>]

param(
    [string]$PastaTemporaria = [IO.Path]::GetTempPath(),
    [string]$Script = (Join-Path $PSScriptRoot 'validar-openspec.ps1')
)

$ErrorActionPreference = 'Stop'
$utf8 = [Text.UTF8Encoding]::new($false)
[Console]::OutputEncoding = $utf8
$env:OPENSPEC_TELEMETRY = '0'

$raizTestes = Join-Path $PastaTemporaria "gatilho-openspec-$(Get-Date -Format 'yyyyMMdd-HHmmss')"
New-Item -ItemType Directory -Path $raizTestes -Force | Out-Null
$gitDir = Split-Path (Get-Command git -CommandType Application | Select-Object -First 1).Source
$pwshExe = (Get-Process -Id $PID).Path
$script:falhas = 0
$script:total = 0

$specValida = @'
# exemplo Specification

## Purpose
Especificação de exemplo usada somente para testar o gatilho de validação do OpenSpec.

## Requirements

### Requirement: Exemplo
O sistema SHALL responder ao pedido de exemplo.

#### Scenario: Pedido simples
- **WHEN** o usuário faz o pedido
- **THEN** o sistema responde
'@
# Requisito sem cenário: o modo estrito recusa.
$specInvalida = ($specValida -split '#### Scenario')[0]

function New-Repositorio([string]$Nome) {
    $repo = Join-Path $raizTestes $Nome
    New-Item -ItemType Directory -Path "$repo/openspec/specs/exemplo", "$repo/openspec/changes/archive" -Force | Out-Null
    Set-Content "$repo/openspec/specs/exemplo/spec.md" $specValida
    Set-Content "$repo/leia.txt" 'inicial'
    Set-Content "$repo/.gitignore" '.claude/hooks/registro/'
    git -C $repo init -q
    git -C $repo config user.name 'Teste'
    git -C $repo config user.email 'teste@example.com'
    git -C $repo config core.autocrlf false
    git -C $repo config commit.gpgsign false
    Save-Commit $repo
    return $repo
}

function Save-Commit([string]$Repo) {
    git -C $Repo add -A
    git -C $Repo commit -q -m 'teste'
    if ($LASTEXITCODE -ne 0) { throw 'commit de teste falhou' }
}

function Invoke-Gatilho([string]$Repo, [string]$Evento, [bool]$Ativo = $false, [switch]$SemOpenSpec, [string]$Entrada) {
    if (-not $Entrada) {
        $Entrada = @{ session_id = 'sessao-de-teste'; cwd = $Repo; hook_event_name = $Evento; source = 'startup'; stop_hook_active = $Ativo } | ConvertTo-Json -Compress
    }
    $info = [Diagnostics.ProcessStartInfo]::new($pwshExe)
    foreach ($a in '-NoProfile', '-NonInteractive', '-File', $Script) { $info.ArgumentList.Add($a) }
    if ($SemOpenSpec) {
        # Só o git no PATH e um caminho reserva que não existe.
        $info.ArgumentList.Add('-OpenSpecReserva')
        $info.ArgumentList.Add((Join-Path $raizTestes 'nao-existe.cmd'))
        $info.Environment['PATH'] = "$gitDir;$env:SystemRoot\System32"
    }
    $info.Environment['CLAUDE_PROJECT_DIR'] = $Repo
    # Não herda a política de execução desta janela: usa a da máquina, como no uso real.
    $null = $info.Environment.Remove('PSExecutionPolicyPreference')
    $info.RedirectStandardInput = $info.RedirectStandardOutput = $info.RedirectStandardError = $true
    $info.StandardInputEncoding = $info.StandardOutputEncoding = $info.StandardErrorEncoding = $utf8
    $p = [Diagnostics.Process]::Start($info)
    $saida = $p.StandardOutput.ReadToEndAsync()
    $erro = $p.StandardError.ReadToEndAsync()
    $p.StandardInput.Write($Entrada)
    $p.StandardInput.Close()
    $p.WaitForExit()
    $log = Join-Path $Repo '.claude/hooks/registro/validar-openspec.log'
    [pscustomobject]@{
        Codigo = $p.ExitCode
        Saida  = $saida.Result.Trim()
        Erro   = $erro.Result.Trim()
        Log    = if (Test-Path $log) { "$(Get-Content $log -Tail 1)" } else { '' }
    }
}

function Hide-Caminho([string]$Texto) { $Texto.Replace($raizTestes, '<temp>').Replace($raizTestes.Replace('\', '/'), '<temp>').Replace($HOME, '<usuario>') }

# Confere o código de saída, a última linha do registro e o texto mostrado (stdout e stderr).
function Test-Caso([string]$Nome, $R, [int]$Codigo, [string]$Log, [string]$Saida = '^$', [string]$Erro = '^$') {
    $script:total++
    $problemas = @(
        if ($R.Codigo -ne $Codigo) { "código esperado $Codigo" }
        if ($R.Log -notmatch $Log) { "registro esperado: $Log" }
        if ($R.Saida -notmatch $Saida) { "saída esperada: $Saida" }
        if ($R.Erro -notmatch $Erro) { "erro esperado: $Erro" }
    )
    if ($problemas) { $script:falhas++ }
    Write-Output ('[{0}] {1}' -f $(if ($problemas) { 'FALHOU' } else { 'OK' }), $Nome)
    Write-Output "    código: $($R.Codigo)"
    Write-Output "    registro: $(Hide-Caminho $R.Log)"
    if ($R.Saida) { Write-Output "    stdout: $(Hide-Caminho $R.Saida)" }
    if ($R.Erro) { Write-Output "    stderr: $((Hide-Caminho $R.Erro) -replace '\r?\n', "`n            ")" }
    foreach ($x in $problemas) { Write-Output "    PROBLEMA: $x" }
    Write-Output ''
}

$spec = 'openspec/specs/exemplo/spec.md'
Write-Output "Teste do gatilho validar-openspec.ps1 - $(Get-Date -Format 'dd/MM/yyyy HH:mm')"
Write-Output "PowerShell $($PSVersionTable.PSVersion), OpenSpec $(openspec.cmd --version)"
Write-Output ''

# Prova que as amostras valem: o openspec aceita uma e recusa a outra, sem o gatilho.
$r = New-Repositorio 'amostras'
Push-Location $r
openspec.cmd validate --all --strict --no-interactive *> $null; $codValida = $LASTEXITCODE
Set-Content $spec $specInvalida
openspec.cmd validate --all --strict --no-interactive *> $null; $codInvalida = $LASTEXITCODE
Pop-Location
Write-Output "Amostras direto no openspec: válida = código $codValida; inválida = código $codInvalida"
Write-Output ''
if ($codValida -ne 0 -or $codInvalida -eq 0) { throw 'as amostras não servem para o teste' }

$r = New-Repositorio 'caso01'
Test-Caso '1a. Início da sessão guarda o commit e não escreve na conversa' (Invoke-Gatilho $r 'SessionStart') 0 'INICIO \| commit'
Set-Content "$r/leia.txt" 'mudou fora de openspec'
Test-Caso '1b. Sem mudança em openspec/: não valida' (Invoke-Gatilho $r 'Stop') 0 'SEM MUDANCA'

$r = New-Repositorio 'caso02'
$null = Invoke-Gatilho $r 'SessionStart'
Add-Content "$r/$spec" "`nTexto a mais."
Test-Caso '2. Mudança válida não commitada' (Invoke-Gatilho $r 'Stop') 0 'VALIDO \| Totals: 1 passed, 0 failed'

$r = New-Repositorio 'caso03'
$null = Invoke-Gatilho $r 'SessionStart'
Set-Content "$r/$spec" $specInvalida
Test-Caso '3a. Mudança inválida: bloqueia com a mensagem' (Invoke-Gatilho $r 'Stop') 2 'INVALIDO, BLOQUEADO' -Erro 'validate --all --strict falhou[\s\S]*exemplo'
Test-Caso '3b. Continua inválida com stop_hook_active: avisa e não bloqueia de novo' (Invoke-Gatilho $r 'Stop' $true) 0 'INVALIDO, SEM NOVO BLOQUEIO' -Saida '^\{"systemMessage":".*continua inválido'
Set-Content "$r/$spec" "$specValida`nCorrigida."
Test-Caso '3c. Corrigida, com stop_hook_active: valida de novo e aceita' (Invoke-Gatilho $r 'Stop' $true) 0 'VALIDO \| Totals'

$r = New-Repositorio 'caso04'
$null = Invoke-Gatilho $r 'SessionStart'
Set-Content "$r/$spec" $specInvalida
Save-Commit $r
Test-Caso '4a. Mudança inválida já commitada na sessão: bloqueia' (Invoke-Gatilho $r 'Stop') 2 'INVALIDO, BLOQUEADO' -Erro 'falhou'
$null = Invoke-Gatilho $r 'SessionStart'
Test-Caso '4b. Novo SessionStart na mesma sessão (retomada) não apaga o ponto de partida' (Invoke-Gatilho $r 'Stop') 2 'INVALIDO, BLOQUEADO' -Erro 'falhou'

$r = New-Repositorio 'caso05'
$null = Invoke-Gatilho $r 'SessionStart'
New-Item -ItemType Directory "$r/openspec/specs/nova" | Out-Null
Set-Content "$r/openspec/specs/nova/spec.md" $specInvalida
Test-Caso '5. Arquivo novo inválido, ainda não rastreado: bloqueia' (Invoke-Gatilho $r 'Stop') 2 'INVALIDO, BLOQUEADO' -Erro 'nova'

$r = New-Repositorio 'caso06'
$null = Invoke-Gatilho $r 'SessionStart' -SemOpenSpec
Add-Content "$r/$spec" "`nTexto a mais."
Test-Caso '6. openspec ausente: erro visível, sem fingir sucesso' (Invoke-Gatilho $r 'Stop' -SemOpenSpec) 1 'ERRO \| openspec não encontrado' -Erro 'NÃO foi feita'

$r = New-Repositorio 'caso07'
Test-Caso '7. Sem ponto de partida: valida mesmo assim' (Invoke-Gatilho $r 'Stop') 0 'VALIDO \| Totals'

$r = New-Repositorio 'caso08'
$null = Invoke-Gatilho $r 'SessionStart'
Set-Content "$r/.claude/hooks/registro/sessao-de-teste.base" '0000000000000000000000000000000000000001'
Set-Content "$r/$spec" $specInvalida
Test-Caso '8. Ponto de partida inexistente no git: valida mesmo assim' (Invoke-Gatilho $r 'Stop') 2 'INVALIDO, BLOQUEADO' -Erro 'falhou'

$r = New-Repositorio 'caso09'
Test-Caso '9. Entrada que não é JSON: erro visível e registrado' (Invoke-Gatilho $r 'Stop' -Entrada 'isto não é json') 1 'ERRO \| ' -Erro 'NÃO foi feita'

$r = New-Repositorio 'caso10'
$null = Invoke-Gatilho $r 'SessionStart'
New-Item -ItemType Directory "$r/openspec/changes/em-elaboracao" | Out-Null
Set-Content "$r/openspec/changes/em-elaboracao/proposal.md" "## Why`nTestar uma mudança que ainda só tem a proposta, sem especificação.`n`n## What Changes`n- Exemplo."
Test-Caso '10. Mudança em elaboração, só com proposal.md: bloqueia uma vez e orienta' (Invoke-Gatilho $r 'Stop') 2 'INVALIDO, BLOQUEADO' -Erro 'em elaboração, não crie artefatos[\s\S]*em-elaboracao'

Write-Output "Resultado: $($script:total - $script:falhas) de $($script:total) verificações aprovadas."
exit $(if ($script:falhas) { 1 } else { 0 })
