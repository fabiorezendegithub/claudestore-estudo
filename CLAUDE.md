# CLAUDE.md

Este arquivo fornece orientações ao Claude Code (claude.ai/code) ao trabalhar com o código neste repositório.

## Comandos

```bash
dotnet build          # Compila todos os projetos
dotnet test           # Executa os testes
dotnet restore        # Restaura os pacotes NuGet
```

## Arquitetura

Esta é uma solução **.NET 10** com quatro projetos, todos com target `net10.0`. O arquivo de solução é `ClaudeStore.slnx` (novo formato XML de solução).

**Projetos:**

- `ClaudeStore.Core/` — biblioteca central de domínio/modelos
  - `Models/` — entidades de domínio (`Category`, `Transaction`) — ver regras em `ClaudeStore.Core/Models/CLAUDE.md`
  - `Enums/` — enums de domínio (ex: `ETransactionType`)
- `ClaudeStore.Api/` — projeto Web API (ASP.NET Core Minimal API)
- `ClaudeStore.Web/` — frontend (Blazor WebAssembly)
- `ClaudeStore.Tests/` — testes unitários (xUnit e Moq; asserções com o `Assert` do xUnit, sem FluentAssertions)

Todos os projetos utilizam nullable reference types e implicit usings.

## Regra de Enum

- Enums devem ser criados dentro da pasta `Enums`
- Um enum deve sempre começar com `E` (ex.: `ETransactionType`)
- Valores do enum são referenciados com o nome correto (ex.: `ETransactionType.Withdraw`)

## Docker

```bash
docker compose up --build               # Build + rodar
docker compose down                     # Parar (dados persistidos)
docker compose up                       # Voltar (sem rebuild)
docker compose down -v                  # Parar e apagar dados
```

O `docker-compose.yml` sobe PostgreSQL, API e Web. A rede e o volume do banco são criados automaticamente pelo Docker Compose.

> **Importante:** Ao rodar com `docker compose`, a API usa a connection string definida no `docker-compose.yml` e salva os dados no PostgreSQL do próprio Compose (`claudestore-postgres`). Ela não usa o `dotnet user-secrets` da máquina local. Se o `user-secrets` estiver apontando para Supabase, isso só vale para execuções locais com `dotnet run`.

**Serviços e portas:**

| Serviço | Container | Porta |
|---------|-----------|-------|
| PostgreSQL | `claudestore-postgres` | `localhost:5432` |
| API | `claudestore-api` | `localhost:5500` |
| Web (Blazor WASM) | `claudestore-web` | `localhost:5000` |

**Banco de dados no Docker:**

| Campo | Valor |
|-------|-------|
| Server interno | `postgres:5432` |
| Server no host | `localhost:5432` |
| Database | `ClaudeStore` |
| Usuário | `postgres` |
| Senha | `ChangeThis1` |

> **Nota:** Para trocar a senha, atualize `POSTGRES_PASSWORD` e `ConnectionStrings__DefaultConnection` no `docker-compose.yml`.

O banco de dados é criado automaticamente via migrations ao iniciar a API. O Swagger está disponível em `http://localhost:5500/swagger`.

## Desenvolvimento Local

Em desenvolvimento local com `dotnet run`, a API lê `ConnectionStrings:DefaultConnection` da configuração local do .NET, incluindo `dotnet user-secrets`. Use esse caminho quando quiser conectar a API diretamente ao Supabase ou a outro banco fora do Docker Compose.

Exemplo para configurar Supabase no `user-secrets` da API:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=aws-1-us-east-2.pooler.supabase.com;Port=6543;Database=postgres;Username=postgres.SEUPROJECTREF;Password=SUA_SENHA;SSL Mode=Require;Trust Server Certificate=true;Multiplexing=false;Pooling=false" --project ClaudeStore.Api
```

Se estiver usando o pooler do Supabase na porta `6543`, mantenha `Multiplexing=false;Pooling=false` para evitar erros de timeout/estado de conexão com migrations do EF Core.

```bash
# 1. Só o PostgreSQL (Docker)
docker run -d \
  --name claudestore-postgres \
  -e POSTGRES_DB=ClaudeStore \
  -e POSTGRES_USER=postgres \
  -e POSTGRES_PASSWORD=ChangeThis1 \
  -p 5432:5432 \
  postgres:16-alpine

# 2. API (terminal 1)
dotnet run --project ClaudeStore.Api

# 3. Web (terminal 2)
dotnet run --project ClaudeStore.Web
```

Para parar o PostgreSQL: `docker stop claudestore-postgres && docker rm claudestore-postgres`
