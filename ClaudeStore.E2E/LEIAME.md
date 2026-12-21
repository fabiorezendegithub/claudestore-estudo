# ClaudeStore.E2E — testes de interface (Playwright)

Testes de interface da exclusão de categoria (tarefas 7.2 a 7.7 da mudança `impedir-exclusao-categoria-com-lancamentos`), com xUnit e Playwright para .NET, contra a aplicação no Docker.

O projeto fica **fora da `ClaudeStore.slnx`** (ADR `docs/adr/0003-testes-de-interface-com-playwright-fora-do-dotnet-test.md`): o `dotnet build` e o `dotnet test` da solução não o compilam nem o rodam. Ele tem comando próprio.

## Como rodar

Na raiz do repositório:

```bash
dotnet build ClaudeStore.E2E
pwsh ClaudeStore.E2E/bin/Debug/net10.0/playwright.ps1 install chromium   # uma vez; baixa o Chromium
docker compose up --build -d                                             # PostgreSQL, API e Web
dotnet test ClaudeStore.E2E
```

Antes do `docker compose up`, confira que não há `.env` na raiz nem a variável `ConnectionStrings__DefaultConnection` na sessão (senão a API aponta para outro banco).

Um teste só: `dotnet test ClaudeStore.E2E --filter "FullyQualifiedName~PedidoRepetidoTests"`.

## Variáveis de ambiente

| Variável | Padrão | Uso |
|---|---|---|
| `E2E_WEB_URL` | `http://localhost:5000` | Endereço da Web aberto no navegador |
| `E2E_API_URL` | `http://localhost:5500` | Endereço da API usado **só pelos testes** para criar a conta, as categorias e os lançamentos |
| `E2E_HEADED` | (desligado) | `1` abre o navegador **visível**, para assistir ao teste. Sem a variável, roda escondido |
| `E2E_SLOWMO` | `0` | Pausa, em milissegundos, entre as ações (ex.: `500`); ajuda a acompanhar no modo visível |
| `E2E_HEADLESS` | `true` | Forma alternativa: `false` também abre o navegador visível |

Para assistir (PowerShell): `$env:E2E_HEADED = "1"; $env:E2E_SLOWMO = "500"; dotnet test ClaudeStore.E2E`. Para voltar ao normal: `Remove-Item Env:E2E_HEADED, Env:E2E_SLOWMO`.

A Web chama a API pelo endereço gravado em `ClaudeStore.Web/wwwroot/appsettings.json` (`http://localhost:5500`); mudar `E2E_API_URL` não muda isso.

## Dados de teste

- Cada teste cria uma conta nova pela API (`POST /v1/Identity/register`), com e-mail `e2e-<guid>@teste.local` e senha gerados na hora, e entra pela tela de login.
- Categorias e lançamentos são criados pela API, com o cookie do login feito pela tela.
- O teste só exclui o que ele mesmo criou. As contas de teste ficam no banco local do Docker; nada apaga dados em geral.
- Nenhum segredo fica no repositório.

## Traces e screenshots

- Todo teste grava um trace do Playwright, mas o arquivo só é salvo **quando o teste falha**: `ClaudeStore.E2E/bin/Debug/net10.0/traces/<teste>.zip`, junto com um screenshot de cada aba aberta (`<teste>-aba1.png`).
- Para abrir: `pwsh ClaudeStore.E2E/bin/Debug/net10.0/playwright.ps1 show-trace <arquivo>.zip`.
- O trace guarda o que foi digitado, inclusive o e-mail e a senha gerados para a conta de teste. São descartáveis e só valem no banco local, mas leve isso em conta antes de copiar um trace para `estudo/`.

## Regras dos testes

- Um teste por cenário da spec, com o título exato do cenário em `DisplayName`. As variantes de bloqueio ficam num `Theory`, e o título do cenário vai como primeiro parâmetro.
- Localizadores por papel, rótulo e texto. Sem seletor CSS, sem `data-testid` e sem espera fixa: as asserções usam o `Expect` do Playwright, que espera a condição valer.
- Sem paralelismo do xUnit (`AssemblyInfo.cs`). Os testes de falha da etapa B vão parar contêineres.
- O service worker da Web fica bloqueado no contexto do navegador para a interceptação de rede enxergar os pedidos (ver `Infra/E2ETestBase.cs`).
