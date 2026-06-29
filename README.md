# ClaudeStore

Aplicação de gestão financeira pessoal construída com .NET 10, ASP.NET Core Minimal API e Blazor WebAssembly.

## Stack

- **.NET 10** — runtime e SDK
- **ASP.NET Core Minimal API** — backend
- **Blazor WebAssembly** — frontend
- **SQL Server 2022** — banco de dados
- **Docker** — containerização

## Estrutura do Projeto

```
ClaudeStore/
├── ClaudeStore.Core/       # Biblioteca central de domínio
│   ├── Models/             # Entidades (Category, Transaction)
│   └── Enums/              # Enums de domínio (ETransactionType)
├── ClaudeStore.Api/        # Web API (ASP.NET Core)
├── ClaudeStore.Web/        # Frontend (Blazor WASM)
└── docker-compose.yml
```

## Pré-requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Docker](https://docs.docker.com/get-docker/)

## Como Rodar (Docker)

O `docker-compose.yml` sobe toda a aplicação:

- SQL Server 2022
- API ASP.NET Core
- Web Blazor WebAssembly

O banco usa um volume Docker para persistir os dados entre execuções.

### 1. Subir os containers

```bash
docker compose up --build
```

### 2. Parar sem perder dados

```bash
docker compose down
```

### 3. Voltar outro dia

```bash
docker compose up
```

### 4. Parar e apagar os dados do banco

```bash
docker compose down -v
```

## Serviços e Portas

| Serviço | Container | URL |
|---------|-----------|-----|
| SQL Server | `sqlserver` | `localhost:1433` |
| API | `claudestore-api` | `localhost:5500` |
| Web (Blazor WASM) | `claudestore-web` | `localhost:5000` |

O Docker Compose cria a rede da aplicação automaticamente. A API se conecta ao banco usando o hostname interno `sqlserver`. O banco de dados é criado/atualizado automaticamente via migrations ao iniciar a API.

Swagger: `http://localhost:5500/swagger`

## Banco de Dados no Docker

Credenciais configuradas no `docker-compose.yml`:

| Campo | Valor |
|-------|-------|
| Server interno | `sqlserver,1433` |
| Server no host | `localhost,1433` |
| Database | `ClaudeStore` |
| Usuário | `sa` |
| Senha | `Change#This1` |

> **Nota:** A senha atende à política de complexidade do SQL Server. Para trocar a senha, atualize `MSSQL_SA_PASSWORD` e `ConnectionStrings__DefaultConnection` no `docker-compose.yml`.

## Como Rodar (desenvolvimento local)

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

## Licença

Este projeto é privado.
