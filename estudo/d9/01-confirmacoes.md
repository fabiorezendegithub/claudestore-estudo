# D9 — Confirmações do desenvolvedor (PO)

Registro de 21/12/2026. Confirmações dadas no chat, exigidas pelo `CLAUDE.md` ("instalar programas ou pacotes novos").

| Confirmação | Escopo | Condição |
|---|---|---|
| Adicionar ao projeto `ClaudeStore.Tests` os pacotes `Microsoft.AspNetCore.Mvc.Testing` e `Microsoft.EntityFrameworkCore.InMemory`, versão 10.0.16 (a mesma família dos demais `Microsoft.*`), para os testes de contrato da exclusão de categoria | Dois pacotes, só no projeto de testes; nenhum pacote entra na API nem no Web | Os testes de contrato sobem a API em memória e não usam o PostgreSQL. O que depende da FK `RESTRICT` e do `23503` (cenário 12) continua no PostgreSQL real, pelos roteiros manuais e pelo Playwright |
