# D8 — Migration da FK `RESTRICT` (tarefas 4.1 a 4.3 e 4.5)

Registro de 18/12/2026.

## 4.2 — Como a migration foi criada

- Mapeamentos: `DeleteBehavior.Cascade` trocado por `Restrict` em `CategoryMapping` e `TransactionMapping` (uma linha em cada).
- Migration gerada **pela ferramenta**: `dotnet ef migrations add ChangeTransactionCategoryFkToRestrict --project ClaudeStore.Api` (dotnet-ef 11.0.1 com EF Core 10.0.8; sem aviso de incompatibilidade e sem abrir conexão). Arquivos: `20261218213047_ChangeTransactionCategoryFkToRestrict.cs` e `.Designer.cs`, este com `[DbContext]` e `[Migration]`.
- `Up`: `DropForeignKey` e `AddForeignKey` com `ReferentialAction.Restrict`. `Down`: o mesmo, com `ReferentialAction.Cascade`. Nenhum dado ou tabela é tocado.
- Efeito colateral: o `AppDbContextModelSnapshot.cs` ganhou 3 modelos de view (`ExpensesByCategory`, `IncomesAndExpenses`, `IncomesByCategory`, todos `ToView`). O snapshot já estava desatualizado desde a `AddReportsViews`, escrita à mão. Não gera SQL.

## 4.3 — Aplicação no Docker

Antes: sem `.env` na raiz e sem `ConnectionStrings__DefaultConnection` na sessão do terminal. Depois de `docker compose up --build -d` (volume preservado):

| Verificação | Resultado |
|---|---|
| `confdeltype` de `FK_Transaction_Category_CategoryId` | **`r`** (RESTRICT); antes era `c` (CASCADE) |
| `__EFMigrationsHistory` | 3 migrations, a nova aplicada pela API na subida |
| Lançamentos no banco | 1, preservado |

## 4.5 — Supabase

O desenvolvedor respondeu em 18/12/2026 que **não há base Supabase em uso**. A implantação em Supabase fica **fora do escopo** desta mudança, e a tarefa 9.4 termina sem ação.

## 4.4a — Script de reversão

- Comando: `dotnet ef migrations script ChangeTransactionCategoryFkToRestrict AddReportsViews --project ClaudeStore.Api --output estudo/d8/09-script-reversao.sql`. Não abriu conexão (só gerou texto). Resultado em `estudo/d8/09-script-reversao.sql`.
- O script, em uma transação: derruba a FK, recria `FK_Transaction_Category_CategoryId` com `ON DELETE CASCADE` e apaga a linha da migration do `__EFMigrationsHistory`. Não toca em dados.
- Ferramenta: `dotnet-ef` 11.0.1 (global) com EF Core 10.0.8 no projeto. Sem aviso de incompatibilidade nos comandos `migrations add` e `migrations script`.

## 4.4b — Ensaio da reversão (somente no Docker)

Ensaio feito em 18/12/2026 no contêiner `claudestore-postgres` (banco `ClaudeStore`), aplicando o script `09-script-reversao.sql` por `psql` dentro do contêiner (nenhuma connection string foi usada ou gravada; nenhum outro banco foi atingido).

| Etapa | FK `confdeltype` | Migrations no histórico | Lançamentos |
|---|---|---|---|
| Antes (4.3) | `r` | 3 | 1 |
| (a) Script de reversão aplicado | `c` (CASCADE) | 2 (a nova saiu) | 1 |
| (c) `docker compose restart api` (a API reaplica a migration na subida) | `r` (RESTRICT) | 3 | 1 |

Conclusão: a migration é reversível e reaplicável sem perda de dados. O ensaio usou o script do EF em vez de `dotnet ef database update --connection`, para não passar connection string pelo terminal.
