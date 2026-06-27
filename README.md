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
├── docker-compose.yml
└── .env.example
```

## Pré-requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Docker](https://docs.docker.com/get-docker/)

## Como Rodar (Docker)

O `docker-compose.yml` sobe a API e o frontend, usando um SQL Server que já esteja rodando no Docker/host e exposto em `localhost:1433`.

### 1. Configurar variáveis de ambiente

```bash
cp .env.example .env
```

Edite o arquivo `.env` com as credenciais do seu SQL Server. Se o seu container SQL já expõe a porta `1433`, mantenha `Server=host.docker.internal,1433`.

### 2. Subir os containers

```bash
docker compose up --build
```

### 3. Parar (sem perder dados)

```bash
docker compose down
```

### 4. Voltar outro dia

```bash
docker compose up
```

## Serviços e Portas

| Serviço | Container | URL |
|---------|-----------|-----|
| API | `claudestore-api` | `localhost:5500` |
| Web (Blazor WASM) | `claudestore-web` | `localhost:5000` |

O Docker Compose cria a rede da aplicação automaticamente. O banco de dados externo é criado/atualizado automaticamente via migrations ao iniciar a API. O Swagger está disponível em `http://localhost:5500/swagger`.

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

## Variáveis de ambiente

| Variável | Descrição |
|----------|-----------|
| `CLAUDESTORE_DB_CONNECTION` | Connection string do SQL Server |

> **Nota:** O arquivo `.env` contém sensíveis e já está incluído no `.gitignore`. Nunca commite credenciais.

## Licença

Este projeto é privado.
