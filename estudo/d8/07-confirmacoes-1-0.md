# D8 — Confirmações da tarefa 1.0

Registro de 18/12/2026. Confirmações dadas pelo desenvolvedor (PO) no chat, para **esta mudança** (`impedir-exclusao-categoria-com-lancamentos`), exigidas pelo `CLAUDE.md`:

| Confirmação | Escopo | Condição |
|---|---|---|
| Criar a migration que troca a FK `FK_Transaction_Category_CategoryId` de `CASCADE` para `RESTRICT` (barreira 4.1; decisão A2; ADR 0004) | Uma migration, em `ClaudeStore.Api` | A caracterização do `CASCADE` (2.1) está feita. A reversão é ensaiada só no PostgreSQL do Docker (`localhost:5432`), nunca contra o Supabase. |
| Criar o projeto `ClaudeStore.E2E` (fora de `ClaudeStore.slnx`), adicionar o pacote `Microsoft.Playwright` e baixar os navegadores (barreira 7.1; decisão G; ADR 0003) | Um projeto novo, um pacote | Testes rodam contra o Docker. Qualquer outro pacote ou migration futura pede nova confirmação. |
