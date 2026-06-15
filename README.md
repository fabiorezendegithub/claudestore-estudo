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

### 1. Configurar variáveis de ambiente

```bash
cp .env.example .env
```

Edite o arquivo `.env` com suas credenciais. A senha do SQL Server deve atender à política de complexidade (mínimo 8 caracteres, maiúscula, minúscula, número e símbolo).

### 2. Criar a rede Docker (só uma vez)

```bash
docker network create claudestore-net
```

### 3. Subir os containers

```bash
docker compose up --build
```

### 4. Parar (sem perder dados)

```bash
docker compose down
```

### 5. Voltar outro dia

```bash
docker compose up
```

### 6. Parar e apagar todos os dados

```bash
docker compose down -v
```

## Serviços e Portas

| Serviço | Container | URL |
|---------|-----------|-----|
| SQL Server | `sqlserver` | `localhost:1433` |
| API | `claudestore-api` | `localhost:5500` |
| Web (Blazor WASM) | `claudestore-web` | `localhost:5000` |

O banco de dados é criado automaticamente via migrations ao iniciar a API. O Swagger está disponível em `http://localhost:5500/swagger`.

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
| `MSSQL_SA_PASSWORD` | Senha do SA do SQL Server |

> **Nota:** O arquivo `.env` contém sensíveis e já está incluído no `.gitignore`. Nunca commite credenciais.

## Licença

Este projeto é privado.
