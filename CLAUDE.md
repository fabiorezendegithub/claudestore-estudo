# CLAUDE.md

ClaudeStore é uma aplicação de finanças pessoais (categorias, lançamentos e relatórios) em .NET 10, com Minimal API, Blazor WebAssembly e PostgreSQL.

## Estrutura

Solução `ClaudeStore.slnx`; os 4 projetos usam `net10.0`, nullable reference types e implicit usings.

- `ClaudeStore.Core/`: modelos, enums, requests, responses e interfaces de handlers. Regras das entidades em `ClaudeStore.Core/Models/CLAUDE.md`
- `ClaudeStore.Api/`: Minimal API, EF Core (Npgsql), Identity e migrations. Regras em `ClaudeStore.Api/Data/CLAUDE.md` e `ClaudeStore.Api/Data/Mappings/CLAUDE.md`
- `ClaudeStore.Web/`: Blazor WebAssembly (MudBlazor)
- `ClaudeStore.Tests/`: xUnit e Moq
- `ClaudeStore.E2E/`: testes de interface (xUnit e Playwright), **fora da solução**: `dotnet build` e `dotnet test` não o compilam nem o rodam. Ver `ClaudeStore.E2E/LEIAME.md`
- `openspec/`: mudanças em `changes/`, especificações vigentes em `specs/`
- `docs/vocabulario.md`: termos das linhas "Regra:" das especificações (no negócio, `Transaction` é **lançamento**)
- `.github/`: esteira de segurança (SAST, SCA e DAST) e seus scripts; guia em `estudo/d12/esteira.md`. A `main` é protegida: só recebe mudança por PR, com os checks aprovados
- `estudo/` e `study-log.md`: evidências e diário do curso de SDD

## Comandos

O que foi testado nesta máquina, e com qual resultado, está em `estudo/d5/01-mapa-de-comandos.md`. Os testes E2E foram rodados pela última vez em 28/12/2026 (D12), com 29 de 29 aprovados (`estudo/d12/e2e-resultado.txt`).

```bash
dotnet restore
dotnet build
dotnet test
dotnet format --verify-no-changes            # só checagem; hoje falha
openspec validate <mudança> --strict
docker compose up --build                    # PostgreSQL, API e Web
dotnet run --project ClaudeStore.Api         # não verificado; exige PostgreSQL
dotnet run --project ClaudeStore.Web         # não verificado; exige a API no ar
docker compose down                          # não verificado
```

Testes E2E (Playwright), na raiz do repositório e com o Docker no ar:

```bash
dotnet build ClaudeStore.E2E
pwsh ClaudeStore.E2E/bin/Debug/net10.0/playwright.ps1 install chromium   # uma vez; baixa o Chromium
docker compose up --build -d                                             # antes: sem .env e sem ConnectionStrings__DefaultConnection na sessão
dotnet test ClaudeStore.E2E
```

Alguns testes param e religam os contêineres `api` e `postgres`: não rode com a aplicação em uso. Se a execução for interrompida, religue com `docker compose start`.

Portas: Web `http://localhost:5000`, API `http://localhost:5500` (Swagger em `/swagger`, só em Development), PostgreSQL `localhost:5432`.

## Banco de dados

- `docker compose` **não** usa `dotnet user-secrets`. A API recebe `ConnectionStrings__DefaultConnection` do ambiente ou de um `.env`; sem essa variável, usa o PostgreSQL do próprio Compose (valores em `docker-compose.yml`).
- `dotnet run` lê `ConnectionStrings:DefaultConnection` da configuração do .NET, inclusive `user-secrets` (use-o para Supabase). Sem connection string, a API não inicia.
- Pooler do Supabase na porta `6543`: inclua `Multiplexing=false;Pooling=false`.
- As migrations são aplicadas na inicialização da API.

## Convenções

- Idioma: identificadores em inglês; mensagens ao usuário, documentação e artefatos OpenSpec em português do Brasil (títulos estruturais e SHALL/MUST em inglês).
- Enums: na pasta `Enums`, com prefixo `E` (ex.: `ETransactionType.Withdraw`).
- Handlers: interface em `ClaudeStore.Core/Handlers`; a API implementa com EF Core e o Web com `HttpClient`. Registro com `AddTransient`.
- Respostas: handlers de categorias, lançamentos e relatórios devolvem `Response<T>` ou `PagedResponse<T>`; o código fica em `Code` e `IsSuccess` vale para 2xx.
- Endpoints: uma classe por arquivo, implementando `IEndpoint` (`static Map`), registrada em `ClaudeStore.Api/Endpoints/Endpoint.cs`.
- Categorias, lançamentos e relatórios: grupo `v1/<recurso>` com `RequireAuthorization()`; qualquer falha do handler vira HTTP 400 (`BadRequest`), **exceto a exclusão de categoria**, que usa o status real: 200 (excluída), 409 (bloqueio por lançamentos), 400 (não encontrada) e 500 (falha inesperada, com texto fixo, sem `ex.Message`). A falha inesperada grava o erro completo, com e-mail mascarado, por `IFailureLog` (`docs/adr/0001-padrao-de-registro-de-falha.md`).
- Dono dos dados: o endpoint preenche `request.UserId` com `user.Identity?.Name` (não é o `Id` numérico) e toda consulta do handler filtra por `UserId` (a exclusão de categoria também filtra a checagem de lançamentos). O identificador numérico do usuário, usado só no registro de falha, vem do claim `NameIdentifier` (`request.UserNumericId`; 0 = não identificado); a leitura do claim foi confirmada em execução pelo roteiro 8.5 (`estudo/d10/roteiro-8.5-resultado.md`).
- Migrations: toda migration precisa de `[DbContext]` e `[Migration]` (no `.Designer.cs` ou, se escrita à mão sem ele, na própria classe). Sem os atributos, o EF não a aplica.
- Testes: asserções com o `Assert` do xUnit; nome no padrão `Metodo_Condicao_Resultado`, com condição e resultado em português.

## Restrições técnicas

- `dotnet format --verify-no-changes` já falha (erros `WHITESPACE` em Api, Core e Web). Não formate arquivos fora do escopo da mudança.
- Não use FluentAssertions.
- Se `openspec` não for reconhecido, reabra o app ou chame pelo caminho completo (`C:\nvm4w\nodejs\openspec.cmd`).
- Os avisos NuGet NU1902/NU1903 foram resolvidos em 21/12/2026 (pacotes `Microsoft.*` em 10.0.16); se voltarem, é nova vulnerabilidade publicada: ver `estudo/d6/04-demandas-separadas.md`, demanda 6.

## Definição de finalizado

Uma mudança só está **finalizada** quando:

- `dotnet build` termina com 0 erros;
- `dotnet test` passa;
- os testes E2E (`dotnet test ClaudeStore.E2E`, com o Docker no ar) foram rodados e passam, com o resultado guardado em `estudo/`, se a mudança tiver cenários observáveis na interface; o `dotnet test` da solução não os roda (`docs/adr/0003-testes-de-interface-com-playwright-fora-do-dotnet-test.md`);
- `openspec validate <mudança> --strict` passa, se houver mudança OpenSpec;
- a documentação afetada está atualizada;
- os checks da esteira de segurança passam no PR;
- o diff não tem segredo (senha, token ou connection string real).

## Proibições e confirmações

Os comandos proibidos também estão bloqueados em `.claude/settings.json`. O bloqueio compara o texto do comando e não cobre toda variação: a proibição vale mesmo quando ele não atua.

**Proibido**

- Gravar senha, token ou connection string real em arquivo versionado, commit, log ou resposta (o repositório é público).
- Ler ou exibir o `user-secrets` e arquivos `.env` (o `.env.example` pode).
- Apagar os dados do banco (`docker compose down -v`, `docker volume rm`, scripts `drop-database`).
- `git push --force`, `git reset --hard` e apagar branch.
- Enviar qualquer coisa ao repositório original `ClaudeStore` (`upstream`).

**Só com confirmação do usuário**

- Commit, merge e push.
- Instalar programas ou pacotes novos.
- Criar ou alterar migrations.
- Alterar `docker-compose.yml`, Dockerfiles ou `.claude/settings.json`.
