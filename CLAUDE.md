# CLAUDE.md

Este arquivo fornece orientações ao Claude Code (claude.ai/code) ao trabalhar com o código neste repositório.

## Comandos

```bash
dotnet build          # Compila todos os projetos
dotnet test           # Executa os testes
dotnet restore        # Restaura os pacotes NuGet
```

## Arquitetura

Esta é uma solução **.NET 10** com dois projetos, ambos com target `net10.0`. O arquivo de solução é `ClaudeStore.slnx` (novo formato XML de solução).

**Projetos:**

- `ClaudeStore.Core/` — biblioteca central de domínio/modelos
  - `Models/` — entidades de domínio (`Category`, `Transaction`) — ver regras em `ClaudeStore.Core/Models/CLAUDE.md`
  - `Enums/` — enums de domínio (ex: `ETransactionType`)
- `ClaudeStore.Api/` — projeto Web API (ASP.NET Core Minimal API)

Ambos os projetos utilizam nullable reference types e implicit usings. Ainda não há dependências NuGet externas.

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

O `docker-compose.yml` sobe SQL Server, API e Web. A rede e o volume do banco são criados automaticamente pelo Docker Compose.

**Serviços e portas:**

| Serviço | Container | Porta |
|---------|-----------|-------|
| SQL Server | `sqlserver` | `localhost:1433` |
| API | `claudestore-api` | `localhost:5500` |
| Web (Blazor WASM) | `claudestore-web` | `localhost:5000` |

**Banco de dados no Docker:**

| Campo | Valor |
|-------|-------|
| Server interno | `sqlserver,1433` |
| Server no host | `localhost,1433` |
| Database | `ClaudeStore` |
| Usuário | `sa` |
| Senha | `Change#This1` |

> **Nota:** Para trocar a senha, atualize `MSSQL_SA_PASSWORD` e `ConnectionStrings__DefaultConnection` no `docker-compose.yml`.

O banco de dados é criado automaticamente via migrations ao iniciar a API. O Swagger está disponível em `http://localhost:5500/swagger`.

## Desenvolvimento Local

```bash
# 1. Só o SQL Server (Docker)
docker run -d \
  --name sqlserver \
  -e ACCEPT_EULA=Y \
  -e MSSQL_SA_PASSWORD=Change#This1 \
  -p 1433:1433 \
  mcr.microsoft.com/mssql/server:2022-latest

# 2. API (terminal 1)
dotnet run --project ClaudeStore.Api

# 3. Web (terminal 2)
dotnet run --project ClaudeStore.Web
```

Para parar o SQL Server: `docker stop sqlserver && docker rm sqlserver`
