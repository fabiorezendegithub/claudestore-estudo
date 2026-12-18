# D7 — Mapa de dependências do `tasks.md` revisado

Base: `openspec/changes/impedir-exclusao-categoria-com-lancamentos/tasks.md`, reescrito em 18/12/2026 com as 5 decisões do PO (`estudo/d7/03-decisoes-do-po.md`) a partir da análise `estudo/d7/01-analise-do-tasks.md`. Total: **56 tarefas** (eram 44). Nada foi executado: nem `openspec`, nem `dotnet`, nem Docker, nem Git.

## Numeração

As tarefas divididas ganharam sufixo de letra (1.2a/1.2b, 3.2a/3.2b, 4.4a/4.4b, 5.2a/5.2b/5.2c, 7.9a/7.9b, 9.1a/9.1b), para não mudar os números que o `design.md` cita (1.2, 1.4, 2.5, 4.4, 5.4, 8.4, 8.5, 8.6, 9.1). Mudanças de número:

| Antes | Agora | Motivo |
|---|---|---|
| — | 1.0 | Confirmações da migration e do Playwright pedidas juntas (PO D7-1) |
| 1.2 | 1.2a (banco parado) e 1.2b (`23503`) | O `23503` só existe com a FK em `RESTRICT`, depois da 4.3 (PO D7-3) |
| — | 1.5 | Sessão expirada: 401 ou redirecionamento (análise, seção 2) |
| — | 2.7 | Caracterização de `OnDeleteButtonClickedAsync` e do botão (PO D7-4) |
| 3.2 | 3.2a e 3.2b | Implementação e campos separados da máscara aplicada (análise, seção 1) |
| 4.1 | 4.1 (barreira) | Passa a só conferir a confirmação pedida na 1.0 e a caracterização da 2.1 |
| 4.4 | 4.4a (script) e 4.4b (ensaio) | PO D7-3 |
| — | 4.5 e 9.4 | Supabase: pergunta (4.5) e implantação condicional (PO D7-5). A implantação foi criada como 4.6 e movida para a 9.4, no fim, antes da verificação de finalizado (PO D7-7) |
| 9.4 (finalizado) | 9.5 | A 9.4 passa a ser a implantação condicional no Supabase (PO D7-7) |
| 5.2 | 5.2a, 5.2b e 5.2c | Três intenções (PO D7-3) |
| 7.1 | 7.1 (barreira) | Igual à 4.1 |
| 7.9 | 7.8 | Sem paralelismo e controle de contêineres vem antes dos testes de falha (PO D7-3) |
| 7.8 | 7.9a (confirmados) e 7.9b (candidatos) | Riscos diferentes; a 7.9b usa o resultado da 1.5 |
| 9.1 | 9.1a e 9.1b | Seções do `CLAUDE.md` com origens diferentes (PO D7-3) |

## Tabela de dependências

"Docker" na coluna de paralelismo quer dizer **serial na trilha do Docker**: a tarefa não corre junto de nenhuma outra que use o PostgreSQL ou os contêineres.

| Tarefa | Depende de | Paralelo com | Arquivos tocados |
|---|---|---|---|
| 1.0 | — | G1 | `estudo/` (respostas do usuário) |
| 1.1 | — | G1 (por leitura); Docker (por login no Swagger) | `estudo/` |
| 1.2a | 2.1 | Docker | `estudo/` |
| 1.2b | 4.3 | Docker (junto da 8.4, ou logo depois da 4.3 com o handler antigo) | `estudo/` |
| 1.3 | — | G1 | `ClaudeStore.Tests/ClaudeStore.Tests.csproj` |
| 1.4 (condicional) | 1.2a, 1.2b, confirmação do PO | Docker (a reconferência) | `ClaudeStore.Api/appsettings.json`, `ClaudeStore.Api/appsettings.Development.json`, `estudo/` |
| 1.5 | 2.1 | Docker | `estudo/` |
| 2.1 | — | Docker (início da trilha) | `estudo/` |
| 2.2 | — | G1 | `ClaudeStore.Api/ClaudeStore.Api.csproj`, `ClaudeStore.Api/Endpoints/Categories/DeleteCategoryEndpoint.cs` |
| 2.3 | 2.2 | G2 | teste novo do endpoint em `ClaudeStore.Tests/` |
| 2.4 | — | G1 | teste novo de `Response<T>` em `ClaudeStore.Tests/` |
| 2.5 | 1.3 | G2 | teste novo do handler do Web em `ClaudeStore.Tests/` |
| 2.6 | 1.3 | G2 | teste novo da tela em `ClaudeStore.Tests/` |
| 2.7 | 1.3 | G2 (se unidade); Docker (se roteiro) | teste novo em `ClaudeStore.Tests/` ou `estudo/` |
| 3.1 | — | G1 | arquivo novo de máscara na Api + teste novo |
| 3.2a | — | G2 | arquivos novos de `IFailureLog` (Api ou Core; não verificado) + teste novo |
| 3.2b | 3.1, 3.2a | G2 | os mesmos arquivos da 3.2a |
| 3.3 | 3.2b | G3-API | `ClaudeStore.Api/Common/Api/BuilderExtension.cs` |
| 4.1 (barreira) | 1.0, 2.1 | — | — |
| 4.2 | 4.1 | G3-Banco (só código) | `ClaudeStore.Api/Data/Mappings/CategoryMapping.cs`, `TransactionMapping.cs`, `ClaudeStore.Api/Migrations/<nova>` (+ `.Designer.cs`), `AppDbContextModelSnapshot.cs`, `estudo/` |
| 4.3 | 4.2 | Docker | banco do Docker, `estudo/` |
| 4.4a | 4.3 | G3-Banco | `estudo/` (script SQL) |
| 4.4b | 4.4a | Docker (o usuário roda) | banco do Docker, `estudo/` |
| 4.5 | — | G1 (junto da 1.0) | `estudo/` |
| 5.1 | 1.1, 2.3 | G3-API (não com 5.3) | `ClaudeStore.Core/Requests/Categories/DeleteCategoryRequest.cs`, `DeleteCategoryEndpoint.cs`, teste próprio |
| 5.2a | — | G1 | arquivo novo na Api + teste novo |
| 5.2b | 2.1, 3.2a, 5.1, 5.2a | G3-API (com 5.3) | `ClaudeStore.Api/Handlers/CategoryHandler.cs` |
| 5.2c | 3.3, 5.2b | G3-API (com 5.3) | `ClaudeStore.Api/Handlers/CategoryHandler.cs`, `estudo/` |
| 5.3 | 2.3, 5.1 | G3-API (com 5.2b e 5.2c) | `DeleteCategoryEndpoint.cs`, teste da 2.3 |
| 5.4 | 5.2c | G3-API | teste novo do handler, `estudo/` |
| 6.1 | 2.5 (usa a 1.5) | G3-Web (com 6.2) | `ClaudeStore.Web/Handlers/CategoryHandler.cs`, teste da 2.5 |
| 6.2 | 2.6 | G3-Web (com 6.1) | `ClaudeStore.Web/Pages/Categories/ListCategories.razor.cs`, teste da 2.6 |
| 6.3 | 6.2, 2.7 | G3-Web (com 6.1) | `ListCategories.razor.cs`, `ListCategories.razor`, testes da 2.6 e 2.7 |
| 7.1 (barreira) | 1.0 | — | — |
| 7.2 | 7.1 | G3-E2E | `ClaudeStore.E2E/` (projeto novo, fora da `.slnx`), `estudo/` |
| 7.3 | 7.2 | G3-E2E | apoio de dados em `ClaudeStore.E2E/` |
| 7.4 a 7.7 | 7.3 | G3-E2E, entre si | um arquivo de teste próprio cada, em `ClaudeStore.E2E/` |
| 7.8 | 7.2 | G3-E2E (com 7.3) | configuração do xUnit e apoio de contêineres em `ClaudeStore.E2E/` |
| 7.9a | 7.3, 7.8 | G3-E2E | arquivo de teste próprio em `ClaudeStore.E2E/` |
| 7.9b | 7.3, 7.8, 1.5 | G3-E2E | arquivo de teste próprio em `ClaudeStore.E2E/`, `estudo/` |
| 7.10 | 7.4 a 7.9b, 4.3, 5.2c, 5.3, 6.1 a 6.3, fim de 8.1 a 8.5 | Docker (fim da trilha) | contêineres do Docker, `estudo/` |
| 8.1 | 4.3, 5.2b, 5.3 | Docker | banco do Docker, `estudo/` |
| 8.2 | 4.3, 5.2b, 5.3 | Docker | banco do Docker, `estudo/` |
| 8.3 | 4.3, 5.1, 5.3 | Docker | banco do Docker, `estudo/` |
| 8.4 | 4.3, 5.2b | Docker | banco do Docker, `estudo/` |
| 8.5 | 4.3, 3.3, 5.2c | Docker | contêineres do Docker, `estudo/` |
| 8.6 | 7.10 | G5 | `estudo/` |
| 9.1a | 1.1, 5.2c, 5.3 | G5 (não com 9.1b) | `CLAUDE.md` |
| 9.1b | 7.2, 7.10, 9.1a | G5 (não com 9.1a) | `CLAUDE.md` |
| 9.2 | — | G1 (qualquer momento; só leitura) | `estudo/d6/04-demandas-separadas.md` (leitura) |
| 9.3 | 1.2b, 8.4 | G5 | `estudo/` |
| 9.4 (condicional) | 4.5, 4.4a, 8.1 a 8.5 | só o usuário, no Supabase | base Supabase, `estudo/` |
| 9.5 | todas | — | — |

## Grupos

| Grupo | Tarefas | Observação |
|---|---|---|
| G1, início | 1.0, 1.1 (por leitura), 1.3, 2.2, 2.4, 3.1, 4.5, 5.2a, 9.2 | Sem dependência e em arquivos diferentes. 1.0 e 4.5 podem ir na mesma conversa com o usuário |
| G2, caracterização e registro de falha | 2.3, 2.5, 2.6, 2.7 (se unidade), 3.2a, 3.2b | Arquivos de teste separados; nenhum `.csproj` |
| G3-API | 3.3 → 5.1 → 5.2b → 5.2c → 5.4; 5.3 junto da 5.2b e da 5.2c | 5.1 e 5.3 tocam o mesmo `DeleteCategoryEndpoint.cs`; 5.2b e 5.2c, o mesmo `CategoryHandler.cs` |
| G3-Web | 6.1 junto de 6.2 → 6.3 | 6.2 e 6.3 tocam o mesmo `ListCategories.razor.cs` |
| G3-Banco | 4.1 → 4.2; 4.4a depois da 4.3 | Só código e script; quem toca o banco (4.3, 4.4b) fica na trilha do Docker |
| G3-E2E | 7.1 → 7.2 → 7.3 e 7.8 → 7.4 a 7.7, 7.9a, 7.9b | Só escrita; a execução é a 7.10 |
| G4, integração | 8.1 a 8.5, 1.2b, 1.4 e 7.10 | É a parte da trilha do Docker depois da migration (abaixo) |
| G5, fechamento | 8.6; 9.1a → 9.1b; 9.3; 9.4 (se houver Supabase); 9.5 por último | 9.1a e 9.1b no mesmo `CLAUDE.md`, em sequência |

## Trilha serial do Docker

Uma tarefa por vez, sempre na pasta principal do repositório (ver "Worktrees"):

1. Antes da migration (banco ainda em `CASCADE`): **2.1** → **1.2a** → **1.5** → **2.7** (se for roteiro manual) → **1.1** (se for por login no Swagger).
2. Migration: **4.3** → **1.2b** (opcional aqui: só se a API no ar ainda tiver o handler antigo) → **4.4b**.
3. Integração (G4): **8.1** → **8.2** → **8.3** → **8.4** (com a 1.2b, se ainda não feita) → **8.5** → **1.4** (se aplicável) → **7.10**.

Antes de cada `docker compose up --build` (4.3, 7.10 e qualquer religação), o usuário confere que não há `.env` na raiz nem `ConnectionStrings__DefaultConnection` na sessão do terminal.

## Barreiras de confirmação

| Barreira | Confirmação | Bloqueia |
|---|---|---|
| 1.0 → 4.1 | Criar a migration (`CLAUDE.md`). A 4.1 também exige a 2.1 concluída | 4.2, 4.3, 4.4a, 4.4b, 9.4 e, por consequência, 1.2b, 1.4, 8.1 a 8.5, 9.3, 7.10 |
| 1.0 → 7.1 | Criar `ClaudeStore.E2E`, pacote `Microsoft.Playwright` e download dos navegadores (`CLAUDE.md`) | 7.2 a 7.10, 8.6, 9.1b |
| 1.4 | O PO confirma a mitigação dos níveis de log | só a própria 1.4 |
| 4.4b e 9.4 | O usuário roda os comandos de aplicação; o agente não lê `user-secrets` nem `.env` | 9.4 também depende da resposta da 4.5 |
| Commit, merge e push | Só com confirmação (`CLAUDE.md`) | integração das worktrees (abaixo) |

## Regras de não paralelizar

- **Migration e Docker:** nenhuma tarefa da trilha do Docker corre junto de outra (2.1, 1.1 por login, 1.2a, 1.2b, 1.4, 1.5, 2.7 por roteiro, 4.3, 4.4b, 7.10, 8.1 a 8.5). Várias param contêineres (1.2a, 7.10, 8.5) ou mudam a FK (4.3, 4.4b).
- **Mesmo arquivo:** 5.1 com 5.3 (`DeleteCategoryEndpoint.cs`); 5.2b com 5.2c (`CategoryHandler.cs` da Api); 6.2 com 6.3 (`ListCategories.razor.cs`); 3.2a com 3.2b; 9.1a com 9.1b (`CLAUDE.md`); 5.3 ajusta o teste da 2.3, 6.1 o da 2.5 e 6.2/6.3 o da 2.6.
- **`.csproj`:** 1.3 e 2.2 mudam `.csproj`; fazer as duas antes de abrir as worktrees, para todas partirem da mesma base.
- **`tasks.md`:** marcar as caixas só na pasta principal, depois de integrar cada trilha, para não gerar conflito no mesmo arquivo.

## Worktrees do Git (para o D8; comandos a serem rodados pelo usuário)

Nada abaixo foi executado. Uma worktree é uma segunda pasta ligada ao mesmo repositório, com outra branch: permite tocar as trilhas G3-API, G3-Web e G3-E2E em paralelo sem trocar de branch na pasta principal.

Cuidados:

- **Docker só na pasta principal.** O `docker-compose.yml` fixa `container_name` (`claudestore-postgres`, `claudestore-api`, `claudestore-web`), mas o nome do projeto e o do volume vêm da pasta. Numa worktree, o `docker compose up` entraria em conflito com os contêineres de mesmo nome da pasta principal (ou os recriaria a partir do código da worktree) e usaria outro volume, vazio, além de disputar as portas 5000, 5500 e 5432. A trilha serial do Docker roda só em `C:\dev\ClaudeStore-estudo`, depois de integrar as trilhas de código.
- **Base comum:** fazer G1 (incluindo 1.3 e 2.2) e G2 na branch do D8 antes de criar as worktrees.
- Cada worktree tem `bin/` e `obj/` próprios: rodar `dotnet restore` e `dotnet build` nela.
- Se alguma worktree for usada para subir algo, vale a mesma conferência de `.env` e `ConnectionStrings__DefaultConnection`.
- Integrar (merge) exige confirmação do usuário (`CLAUDE.md`). Remover a worktree não apaga a branch, e **apagar branch é proibido** (`CLAUDE.md`).

Comandos sugeridos, a partir da pasta principal e da branch do D8 (por exemplo, `estudo-d8`):

```bash
git worktree add ../ClaudeStore-estudo-api -b d8-api     # G3-API: 3.3, 5.1, 5.2b, 5.2c, 5.3, 5.4
git worktree add ../ClaudeStore-estudo-web -b d8-web     # G3-Web: 6.1, 6.2, 6.3
git worktree add ../ClaudeStore-estudo-e2e -b d8-e2e     # G3-E2E: 7.2 a 7.9b (depois da barreira 7.1)
git worktree list
```

G3-Banco (4.2) fica na pasta principal, porque a 4.3 roda o Docker logo em seguida. Para integrar, na pasta principal, uma trilha por vez e com confirmação:

```bash
git merge d8-api
git merge d8-web
git merge d8-e2e
git worktree remove ../ClaudeStore-estudo-api            # remove a pasta; a branch continua
git worktree remove ../ClaudeStore-estudo-web
git worktree remove ../ClaudeStore-estudo-e2e
```

## Fluxograma

```mermaid
flowchart LR
  subgraph G1["G1: início"]
    T10["1.0 confirmações juntas"]
    T11["1.1 claim"]
    T13["1.3 ref Web"]
    T22["2.2 internal"]
    T24["2.4 Response"]
    T31["3.1 máscara"]
    T45["4.5 pergunta Supabase"]
    T52a["5.2a função 23503"]
    T92["9.2 demandas separadas"]
  end
  subgraph DK1["Docker serial: antes da migration"]
    T21["2.1 caract. Api"] --> T12a["1.2a log banco parado"] --> T15["1.5 sessão expirada"]
  end
  subgraph G2["G2"]
    T23["2.3 caract. endpoint"]
    T25["2.5 caract. handler Web"]
    T26["2.6 caract. tela"]
    T27["2.7 caract. botão"]
    T32a["3.2a IFailureLog"] --> T32b["3.2b máscara aplicada"]
  end
  T22 --> T23
  T13 --> T25
  T13 --> T26
  T13 --> T27
  T31 --> T32b
  B41{{"4.1 barreira migration"}}:::barreira
  B71{{"7.1 barreira Playwright"}}:::barreira
  T10 --> B41
  T21 --> B41
  T10 --> B71
  subgraph API["G3-API"]
    T33["3.3 DI"] --> T52c
    T51["5.1 id numérico"] --> T52b["5.2b bloqueio"] --> T52c["5.2c falha 500"] --> T54["5.4 verificação"]
    T51 --> T53["5.3 switch endpoint"]
  end
  T32b --> T33
  T32a --> T52b
  T52a --> T52b
  T11 --> T51
  T23 --> T51
  subgraph WEB["G3-Web"]
    T61["6.1 handler Web"]
    T62["6.2 tela"] --> T63["6.3 pedido repetido"]
  end
  T25 --> T61
  T26 --> T62
  T27 --> T63
  T15 -.-> T61
  B41 --> T42["4.2 migration"]
  subgraph DK2["Docker serial: migration e integração"]
    T43["4.3 subir e conferir"] --> T44b["4.4b ensaio Down"] --> T81["8.1 a 8.5 roteiros e 1.2b"] --> T14["1.4 se aplicável"] --> T710["7.10 rodar E2E"]
  end
  T42 --> T43
  T43 --> T44a["4.4a script reversão"] --> T44b
  T52c --> T81
  T53 --> T81
  subgraph E2E["G3-E2E"]
    T72["7.2 projeto E2E"] --> T73["7.3 dados"] --> T747["7.4 a 7.7 testes"]
    T72 --> T78["7.8 sem paralelismo"] --> T79["7.9a e 7.9b falhas"]
    T73 --> T79
  end
  B71 --> T72
  T15 --> T79
  T747 --> T710
  T79 --> T710
  T61 --> T710
  T63 --> T710
  T45 --> T94s["9.4 Supabase se houver"]
  T44a --> T94s
  T81 --> T94s
  T710 --> T86["8.6 roteiro interface"]
  T710 --> T91["9.1a e 9.1b CLAUDE.md"]
  T81 --> T93["9.3 suporte 23503"]
  T86 --> T95["9.5 finalizado"]
  T91 --> T95
  T93 --> T95
  T94s --> T95
  T92 --> T95
  T54 --> T95
  classDef barreira fill:#fdd,stroke:#c00
```
