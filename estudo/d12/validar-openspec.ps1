# Gatilho do Claude Code: valida o OpenSpec quando openspec/ mudou na sessão.
# Destino final: .claude/hooks/validar-openspec.ps1
#
# O mesmo script atende dois eventos (campo hook_event_name do JSON recebido na entrada padrão):
#   SessionStart: guarda o commit atual (ponto de partida da sessão).
#   Stop:         compara com o ponto de partida e, se openspec/ mudou, valida tudo com --strict.
#
# Códigos de saída:
#   0 = nada a fazer, válido, ou inválido pela segunda vez seguida (só avisa, para não entrar em laço)
#   2 = especificação inválida: impede o encerramento e devolve o motivo ao Claude
#   1 = a verificação não pôde ser feita: o Claude Code mostra o erro, sem bloquear

param(
    [string]$OpenSpecReserva = 'C:\nvm4w\nodejs\openspec.cmd'
)

$ErrorActionPreference = 'Stop'
$utf8 = [Text.UTF8Encoding]::new($false)
[Console]::InputEncoding = $utf8
[Console]::OutputEncoding = $utf8

# A validação não precisa de rede: desliga a telemetria do OpenSpec neste processo.
$env:OPENSPEC_TELEMETRY = '0'

$script:pasta = $null
$script:sessao = '-'

function Write-Registro([string]$Resultado, [string]$Detalhe = '') {
    if (-not $script:pasta) { return }
    $linha = '{0} | {1} | {2} | {3}' -f (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'), $script:sessao, $Resultado, $Detalhe
    Add-Content -LiteralPath (Join-Path $script:pasta 'validar-openspec.log') -Value $linha.TrimEnd(' ', '|') -Encoding utf8
}

# Devolve o motivo para validar, ou vazio se openspec/ não mudou.
# Na dúvida (sem ponto de partida ou falha do git), manda validar.
function Get-Motivo([string]$ArquivoBase) {
    if (-not (Test-Path -LiteralPath $ArquivoBase)) { return 'sem ponto de partida' }
    $base = "$(Get-Content -LiteralPath $ArquivoBase -Raw)".Trim()
    if (-not $base) { return 'sem ponto de partida' }

    # Commits da sessão, área preparada e arquivos alterados, tudo contra o ponto de partida.
    $alterados = @(git diff --name-only $base -- openspec 2>$null)
    if ($LASTEXITCODE -ne 0) { return 'git diff falhou' }

    $novos = @(git ls-files --others --exclude-standard -- openspec 2>$null)
    if ($LASTEXITCODE -ne 0) { return 'git ls-files falhou' }

    $total = $alterados.Count + $novos.Count
    if ($total -gt 0) { return "$total arquivo(s) alterado(s)" }
    return ''
}

try {
    # Primeiro o registro, para que até uma entrada inválida deixe rastro.
    if (-not $env:CLAUDE_PROJECT_DIR) { throw 'CLAUDE_PROJECT_DIR não definido' }
    Set-Location -LiteralPath $env:CLAUDE_PROJECT_DIR
    $pastaRegistro = Join-Path $env:CLAUDE_PROJECT_DIR '.claude/hooks/registro'
    New-Item -ItemType Directory -Path $pastaRegistro -Force | Out-Null
    $script:pasta = $pastaRegistro

    $entrada = [Console]::In.ReadToEnd() | ConvertFrom-Json
    if (-not $entrada.session_id) { throw 'entrada do gatilho sem session_id' }
    $id = "$($entrada.session_id)" -replace '[^\w-]', '_'
    $script:sessao = $id.Substring(0, [Math]::Min(8, $id.Length))
    $arquivoBase = Join-Path $script:pasta "$id.base"

    if ($entrada.hook_event_name -eq 'SessionStart') {
        # Retomada e compactação repetem o evento com o mesmo id: mantém o ponto de partida original.
        if (-not (Test-Path -LiteralPath $arquivoBase)) {
            $commit = git rev-parse --verify HEAD 2>$null
            if ($LASTEXITCODE -ne 0) { throw 'git não informou o commit atual' }
            Set-Content -LiteralPath $arquivoBase -Value $commit -Encoding utf8
            Write-Registro 'INICIO' "commit $($commit.Substring(0, 7))"
        }
        exit 0
    }
    if ($entrada.hook_event_name -ne 'Stop') { throw "evento não esperado: $($entrada.hook_event_name)" }

    $motivo = Get-Motivo $arquivoBase
    if (-not $motivo) {
        Write-Registro 'SEM MUDANCA'
        exit 0
    }

    $cmd = Get-Command 'openspec.cmd', 'openspec' -CommandType Application -ErrorAction SilentlyContinue |
        Select-Object -First 1 -ExpandProperty Source
    if (-not $cmd -and (Test-Path -LiteralPath $OpenSpecReserva)) { $cmd = $OpenSpecReserva }
    if (-not $cmd) { throw 'openspec não encontrado (nem no PATH, nem no caminho reserva)' }

    # Gravado antes: se o tempo limite do gatilho estourar, fica uma linha VALIDANDO sem resultado.
    Write-Registro 'VALIDANDO' $motivo
    $saida = (& $cmd validate --all --strict --no-interactive 2>&1 | Out-String).Trim()
    $codigo = $LASTEXITCODE
    $totais = [regex]::Match($saida, 'Totals: \d+ passed, (\d+) failed')

    if ($codigo -eq 0) {
        Write-Registro 'VALIDO' $totais.Value
        exit 0
    }
    if (-not $totais.Success -or $totais.Groups[1].Value -eq '0') {
        throw "openspec terminou com o código $codigo sem apontar item inválido: $saida"
    }

    if ($entrada.stop_hook_active) {
        # Já houve um bloqueio neste encerramento: avisa o usuário e deixa parar.
        Write-Registro 'INVALIDO, SEM NOVO BLOQUEIO' $totais.Value
        @{ systemMessage = "openspec/ continua inválido depois de uma tentativa de correção ($($totais.Value)). Rode: openspec validate --all --strict" } |
            ConvertTo-Json -Compress
        exit 0
    }

    Write-Registro 'INVALIDO, BLOQUEADO' $totais.Value
    [Console]::Error.WriteLine("openspec validate --all --strict falhou. Corrija openspec/ ou, se a correção depender de decisão do usuário, explique a ele o que falta. Se a mudança ainda está em elaboração, não crie artefatos só para passar.`n$saida")
    exit 2
}
catch {
    $erro = "$($_.Exception.Message)" -replace '\s*\r?\n\s*', ' / '
    try { Write-Registro 'ERRO' $erro } catch { $erro += ' (e o registro não pôde ser gravado)' }
    [Console]::Error.WriteLine("Gatilho do OpenSpec: a validação NÃO foi feita. $erro")
    exit 1
}
