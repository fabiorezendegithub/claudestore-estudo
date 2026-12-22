# ClaudeStore.E2E — testes de interface (Playwright)

Testes de interface da exclusão de categoria (tarefas 7.2 a 7.9b da mudança `impedir-exclusao-categoria-com-lancamentos`), com xUnit e Playwright para .NET, contra a aplicação no Docker.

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

Tudo menos os testes que param contêineres: `dotnet test ClaudeStore.E2E --filter "Categoria!=ParaContainers"`. Só eles: `--filter "Categoria=ParaContainers"`.

## Variáveis de ambiente

| Variável | Padrão | Uso |
|---|---|---|
| `E2E_WEB_URL` | `http://localhost:5000` | Endereço da Web aberto no navegador |
| `E2E_API_URL` | `http://localhost:5500` | Endereço da API usado **só pelos testes** para criar a conta, as categorias e os lançamentos |
| `E2E_HEADED` | (desligado) | `1` abre o navegador **visível**, para assistir ao teste. Sem a variável, roda escondido |
| `E2E_SLOWMO` | `0` | Pausa, em milissegundos, entre as ações (ex.: `500`); ajuda a acompanhar no modo visível |
| `E2E_HEADLESS` | `true` | Forma alternativa: `false` também abre o navegador visível |
| `E2E_COMPOSE_DIR` | raiz do repositório | Pasta do `docker-compose.yml` onde rodam `docker compose stop/start`. Sem a variável, é a primeira pasta acima de `bin/` que tem `ClaudeStore.slnx` |

Para assistir (PowerShell): `$env:E2E_HEADED = "1"; $env:E2E_SLOWMO = "500"; dotnet test ClaudeStore.E2E`. Para voltar ao normal: `Remove-Item Env:E2E_HEADED, Env:E2E_SLOWMO`.

A Web chama a API pelo endereço gravado em `ClaudeStore.Web/wwwroot/appsettings.json` (`http://localhost:5500`); mudar `E2E_API_URL` não muda isso.

## Dados de teste

- Cada teste cria uma conta nova pela API (`POST /v1/Identity/register`), com e-mail `e2e-<guid>@teste.local` e senha gerados na hora, e entra pela tela de login. O teste que precisa de um segundo usuário cria outra conta, em outro contexto do navegador, que entra pela API.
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
- Sem paralelismo do xUnit (`AssemblyInfo.cs`, `DisableTestParallelization = true`): os testes de falha param contêineres.
- O service worker da Web fica bloqueado no contexto do navegador para a interceptação de rede enxergar os pedidos (ver `Infra/E2ETestBase.cs`).

## Testes que param contêineres

Tarefas 7.8 e 7.9a, em `Falhas/ContainersParadosTests.cs` (marcados com `[Trait("Categoria", "ParaContainers")]`):

| Cenário | O que é parado |
|---|---|
| Servidor indisponível mostra a mensagem genérica | `api` (a Web continua no ar) |
| Falha inesperada mostra somente a mensagem genérica | `postgres` (a API continua no ar e devolve 500) |
| Falha inesperada não é anunciada como exclusão | `postgres` (a API continua no ar e devolve 500) |

- O helper `Infra/DockerCompose.cs` roda **somente** `docker compose stop <serviço>` e `docker compose start <serviço>`, na raiz do repositório (ou em `E2E_COMPOSE_DIR`). Subcomandos e serviços ficam numa lista fechada (`stop`/`start`; `postgres`, `api`, `web`). Nunca `down`, `down -v`, `rm`, `kill`, `restart` ou `volume`: `stop`/`start` não apagam contêiner, rede nem o volume do banco.
- Conta, categoria e lista na tela são preparadas **antes** de parar o contêiner. Depois disso a tela só clica em excluir, sem recarregar.
- Com o banco parado, o teste confere que a API continua respondendo (`GET /`) e que o `DELETE` recebeu **500**. Assim não passa por engano pelo caminho de falha de comunicação, que mostra a mesma mensagem.
- Cada teste religa no `finally` (`DockerCompose.WhileStoppedAsync`): roda `docker compose start postgres api web`, mesmo que o teste tenha falhado, e espera a aplicação voltar por consulta HTTP com prazo de 90 s (`Infra/AppHealth.cs`). A espera cobre a API em `GET /`, o banco por um login com conta inexistente (401 = o banco respondeu) e a Web em `GET /`. Se o religamento falhar depois de um teste que já falhou, as duas exceções sobem juntas: a original não é escondida.
- A ordem dos testes não importa: cada um começa e termina com tudo no ar. Não há prefixo de ordem.
- Se o `docker` não estiver no PATH, o teste falha logo com mensagem clara. Cada comando tem tempo-limite de 120 s, então nada fica travado.
- **Execução interrompida (Ctrl+C ou processo morto):** o `finally` não roda e um contêiner pode ficar parado. O conserto é, na raiz do repositório, `docker compose start` (religa tudo o que estiver parado). **Nunca** `docker compose down -v`, que apaga o banco.
- Não rode a suíte E2E enquanto alguém usa a aplicação no Docker: a API e o banco ficam fora do ar por alguns segundos em cada um desses testes.

## Testes de falha que não param contêineres

Tarefa 7.9b, em `Falhas/FalhaDeComunicacaoNoNavegadorTests.cs`. Eram candidatos **não verificados**:

| Cenário | Como o navegador reproduz |
|---|---|
| Sem conexão mostra a mensagem genérica | `Context.SetOfflineAsync(true)` depois de a lista carregar; volta a ficar online no `finally` |
| Sessão expirada mostra a mensagem genérica | `Context.ClearCookiesAsync()` depois de a lista carregar: o `DELETE` sai sem o cookie de sessão |
| Falha de comunicação não é anunciada como exclusão | Mesmo jeito (a spec descreve esse cenário com a sessão expirada) |

Na sessão expirada, a API deve responder 401, porque a Web manda `X-Requested-With: XMLHttpRequest`. Isso não foi verificado no navegador: a verificação 1.5, feita com `curl` sem esse cabeçalho, viu 302. Os testes não dependem do status, porque nos dois casos a tela mostra a mensagem genérica. Apagar todos os cookies simula uma sessão sem cookie. Um cookie vencido de verdade não é reproduzido.

## Cenários que o navegador não reproduz

| Cenário | Por quê | Onde fica coberto |
|---|---|---|
| Falha de comunicação não exige registro de falha | Sem resposta do servidor, o handler da API nem roda, e a tela não enxerga o `IFailureLog`. Não há o que observar no navegador | Por construção (tarefa 5.2c). O `IFailureLog` só é chamado no `catch` geral do handler da API, coberto por `CategoryHandlerDeleteAsyncBancoInalcancavelTests` em `ClaudeStore.Tests`. Ver `testes.md`, cenário 42 |

Os três candidatos da 7.9b foram implementados. Se algum deles falhar por não reproduzir a condição, por exemplo se apagar os cookies não derrubar a sessão, ele sai desta suíte. Nesse caso, registre-o aqui como coberto por unidade (`WebCategoryHandlerDeleteAsyncTests` e `ListCategoriesPageOnDeleteAsyncTests`, tarefas 6.1 e 6.2) ou pelo roteiro 8.6.
