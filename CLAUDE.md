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
