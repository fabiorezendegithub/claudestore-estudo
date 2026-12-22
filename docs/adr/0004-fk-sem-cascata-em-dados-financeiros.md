# ADR 0004 — FK sem cascata em dados financeiros

- **Status:** aceita no Gate 2 da mudança de origem, aprovado pelo PO em 18/12/2026 (`study-log.md`, D6); proposta em 17/12/2026
- **Origem:** decisão A2 da mudança `impedir-exclusao-categoria-com-lancamentos` (`estudo/d6/03-decisoes-do-po.md`)

## Contexto

A FK `FK_Transaction_Category_CategoryId` foi criada com `ON DELETE CASCADE` (migração `20260630061332_InitialPostgres`; `CategoryMapping` e `TransactionMapping` com `DeleteBehavior.Cascade`). Hoje, excluir uma categoria apaga os lançamentos dela, sem aviso e sem como desfazer.

## Decisão

Uma FK que aponta para um registro do qual dependem dados financeiros (lançamentos) usa `DeleteBehavior.Restrict`: o banco recusa a exclusão do registro pai enquanto houver dependentes. A regra de negócio que explica a recusa ao usuário fica no handler; o banco é a última garantia, inclusive em corrida. Primeiro caso: `FK_Transaction_Category_CategoryId`.

## Consequências

- Nenhum caminho de exclusão, atual ou futuro, apaga lançamentos por cascata.
- Cada exclusão de registro pai precisa tratar a violação de FK (`23503`) como resultado de negócio, e não como falha inesperada.
- Uma exclusão que precise levar os dependentes junto passa a ser explícita no código, não implícita no banco.
- Esta ADR não altera outras FKs; elas são revistas em mudanças próprias.

## Alternativas descartadas

Ver `design.md`, decisão A. Checar só no handler e manter o `CASCADE` (A1): um lançamento criado entre a checagem e a exclusão seria apagado, e qualquer outro caminho de exclusão também apagaria lançamentos.

## Condição de revisão

Rever se o PO pedir uma exclusão que leve os lançamentos junto (por exemplo, "excluir tudo") ou se surgir um caso de dado financeiro em que a cascata seja o comportamento desejado.

## Atualização (22/12/2026)

O PostgreSQL 18 passou a informar a recusa por `RESTRICT` com o SQLSTATE `23001`, e não `23503` (notas da versão: <https://www.postgresql.org/docs/release/18.0/>, seção de migração). O tratamento da violação de FK como resultado de negócio, citado em "Consequências", deve reconhecer os dois códigos. O `docker-compose.yml` usa a versão 16, que não é afetada. O comportamento numa versão 18 não foi executado.
