# Roteiro da corrida (D11) - exclusão da categoria e registro de lançamento, com a quantidade na mensagem

- Início: 2026-12-22 21:26:58 UTC (2026-12-22 18:26:58 -03:00 local)
- API: http://localhost:5500; contêineres: claudestore-api e claudestore-postgres
- Script: `estudo/d11/roteiro-corrida.ps1`
- FK em RESTRICT; PostgreSQL 16.16
- Usuário de teste: corrida-***@teste.local, com duas sessões (senha e cookies não são gravados)
- Categoria de controle "Mercado" (id 275), com 2 lançamentos, conferida no PostgreSQL do Docker

## Caso A - Corrida forçada (23503)

O lançamento é inserido por **escrita SQL direta**, numa sessão `psql` com a transação aberta. É a única escrita SQL do roteiro, só em dados do usuário de teste, e serve apenas para abrir a janela da corrida. O `COMMIT` só é enviado depois de confirmado que o `DELETE` da API espera por essa sessão.

**ANTES - tabela "Category" (todas do usuário)**

```json
{"Id":275,"Title":"Mercado","Description":"Criada pelo roteiro da corrida (D11)","UserId":"corrida-***@teste.local","CreatedAtUtc":"2026-12-22T21:26:58.995901+00:00","UpdateAtUtc":"2026-12-22T21:26:58.995901+00:00"}
{"Id":276,"Title":"Teste","Description":"Criada pelo roteiro da corrida (D11)","UserId":"corrida-***@teste.local","CreatedAtUtc":"2026-12-22T21:26:59.397927+00:00","UpdateAtUtc":"2026-12-22T21:26:59.397927+00:00"}
```

**ANTES - tabela "Transaction" (todos do usuário)**

```json
{"Id":232,"Title":"Compra 1","Type":2,"Amount":-50.00,"PaidOrReceivedAt":null,"CategoryId":275,"UserId":"corrida-***@teste.local","CreatedAtUtc":"2026-12-22T21:26:59.034319+00:00","UpdateAtUtc":"2026-12-22T21:26:59.034319+00:00"}
{"Id":233,"Title":"Compra 2","Type":2,"Amount":-120.00,"PaidOrReceivedAt":null,"CategoryId":275,"UserId":"corrida-***@teste.local","CreatedAtUtc":"2026-12-22T21:26:59.075406+00:00","UpdateAtUtc":"2026-12-22T21:26:59.075406+00:00"}
```

- OK: ANTES: a categoria existe
- OK: ANTES: a categoria tem 0 lançamentos
- OK: sessão psql com o INSERT feito e a transação aberta

**Sessão que segura a trava (pg_stat_activity)**

```json
{"pid":96,"state":"idle in transaction","has_xid":true}
```

- OK: o lançamento sem commit é invisível para as outras sessões
- OK: antes do COMMIT, o DELETE da API esperava a trava da sessão psql
- OK: antes do COMMIT, a API ainda não havia respondido

**DELETE em espera (pg_stat_activity, pg_locks e pg_blocking_pids)**

```json
{"pid":35,"state":"active","wait_event_type":"Lock","wait_event":"transactionid","blocked_by":[96],"waiting_lock":"transactionid:ShareLock","query":"DELETE FROM \"Category\"\nWHERE \"Id\" = $1"}
```

- OK: COMMIT do lançamento concluído (psql com código 0)
- OK: nenhuma sessão psql do roteiro ficou aberta no banco

**Pedido:** `DELETE /v1/categories/276` - **status da resposta:** 409

**Corpo da resposta (bruto)**

```json
{"data":null,"message":"Não é possível excluir a categoria Teste: ela possui 1 lançamento. Exclua ou mova o lançamento antes.","errors":null,"code":409}
```

**DEPOIS - tabela "Category" (todas do usuário)**

```json
{"Id":275,"Title":"Mercado","Description":"Criada pelo roteiro da corrida (D11)","UserId":"corrida-***@teste.local","CreatedAtUtc":"2026-12-22T21:26:58.995901+00:00","UpdateAtUtc":"2026-12-22T21:26:58.995901+00:00"}
{"Id":276,"Title":"Teste","Description":"Criada pelo roteiro da corrida (D11)","UserId":"corrida-***@teste.local","CreatedAtUtc":"2026-12-22T21:26:59.397927+00:00","UpdateAtUtc":"2026-12-22T21:26:59.397927+00:00"}
```

**DEPOIS - tabela "Transaction" (todos do usuário)**

```json
{"Id":232,"Title":"Compra 1","Type":2,"Amount":-50.00,"PaidOrReceivedAt":null,"CategoryId":275,"UserId":"corrida-***@teste.local","CreatedAtUtc":"2026-12-22T21:26:59.034319+00:00","UpdateAtUtc":"2026-12-22T21:26:59.034319+00:00"}
{"Id":233,"Title":"Compra 2","Type":2,"Amount":-120.00,"PaidOrReceivedAt":null,"CategoryId":275,"UserId":"corrida-***@teste.local","CreatedAtUtc":"2026-12-22T21:26:59.075406+00:00","UpdateAtUtc":"2026-12-22T21:26:59.075406+00:00"}
{"Id":234,"Title":"Lançamento da corrida","Type":2,"Amount":-20.00,"PaidOrReceivedAt":null,"CategoryId":276,"UserId":"corrida-***@teste.local","CreatedAtUtc":"2026-12-22T21:27:00.038196+00:00","UpdateAtUtc":"2026-12-22T21:27:00.038196+00:00"}
```

- OK: status da resposta 409
- OK: campo code igual a 409
- OK: mensagem exatamente igual à mensagem de bloqueio da spec, com "1 lançamento"
- OK: corpo só com os campos code, data, errors e message
- OK: campos data e errors nulos
- OK: corpo sem texto de exceção, pilha ou mensagem do banco
- OK: categorias idênticas antes e depois (a categoria continua existindo)
- OK: lançamentos que já existiam idênticos antes e depois
- OK: o lançamento de 20,00 (saque, gravado -20,00) continua na categoria, e é o único

## Log da API no caso A

Comando: `docker logs --since 2026-12-22T21:26:59Z claudestore-api`, lido antes do caso B. Linhas: 149. Só os blocos de erro do EF são copiados.

- OK: leitura do log teve código 0
- OK: nenhum registro de falha: marcador 'Registro de falha. Data e hora (UTC):' ausente
- OK: nenhum registro de falha: marcador 'ClaudeStore.Api.Common.Logging.FailureLog' ausente
- OK: log do período contém o DELETE de categoria

### Erros do EF Core no bloqueio por 23503

O EF Core gravou erro (fail/crit) no período: **SIM** (2 bloco(s)).

| Categoria | Evento | Nível | Ocorrências | Cita 23503 | Contém e-mail |
|---|---|---|---|---|---|
| `Microsoft.EntityFrameworkCore.Database.Command` | 20102 | fail | 1 | não | não |
| `Microsoft.EntityFrameworkCore.Update` | 10000 | fail | 1 | SIM | não |
| `Microsoft.EntityFrameworkCore.Query` | - | fail/crit | 0 | - | - |
| `Microsoft.EntityFrameworkCore.Database.Connection` | - | fail/crit | 0 | - | - |

**Microsoft.EntityFrameworkCore.Database.Command[20102] (0 linha(s) de pilha omitida(s))**

```text
fail: Microsoft.EntityFrameworkCore.Database.Command[20102]
      Failed executing DbCommand (196ms) [Parameters=[@p0='?' (DbType = Int64)], CommandType='Text', CommandTimeout='30']
      DELETE FROM "Category"
      WHERE "Id" = @p0;
```

**Microsoft.EntityFrameworkCore.Update[10000] (38 linha(s) de pilha omitida(s))**

```text
fail: Microsoft.EntityFrameworkCore.Update[10000]
      An exception occurred in the database while saving changes for context type 'ClaudeStore.Api.Data.AppDbContext'.
      Microsoft.EntityFrameworkCore.DbUpdateException: An error occurred while saving the entity changes. See the inner exception for details.
       ---> Npgsql.PostgresException (0x80004005): 23503: update or delete on table "Category" violates foreign key constraint "FK_Transaction_Category_CategoryId" on table "Transaction"
      
      DETAIL: Detail redacted as it may contain sensitive data. Specify 'Include Error Detail' in the connection string to include this information.
        Exception data:
          Severity: ERROR
          SqlState: 23503
          MessageText: update or delete on table "Category" violates foreign key constraint "FK_Transaction_Category_CategoryId" on table "Transaction"
          Detail: Detail redacted as it may contain sensitive data. Specify 'Include Error Detail' in the connection string to include this information.
          SchemaName: public
          TableName: Transaction
          ConstraintName: FK_Transaction_Category_CategoryId
          File: ri_triggers.c
          Line: 2676
          Routine: ri_ReportViolation
         --- End of inner exception stack trace ---
      Microsoft.EntityFrameworkCore.DbUpdateException: An error occurred while saving the entity changes. See the inner exception for details.
       ---> Npgsql.PostgresException (0x80004005): 23503: update or delete on table "Category" violates foreign key constraint "FK_Transaction_Category_CategoryId" on table "Transaction"
      
      DETAIL: Detail redacted as it may contain sensitive data. Specify 'Include Error Detail' in the connection string to include this information.
        Exception data:
          Severity: ERROR
          SqlState: 23503
          MessageText: update or delete on table "Category" violates foreign key constraint "FK_Transaction_Category_CategoryId" on table "Transaction"
          Detail: Detail redacted as it may contain sensitive data. Specify 'Include Error Detail' in the connection string to include this information.
          SchemaName: public
          TableName: Transaction
          ConstraintName: FK_Transaction_Category_CategoryId
          File: ri_triggers.c
          Line: 2676
          Routine: ri_ReportViolation
         --- End of inner exception stack trace ---
```

### Resultado: e-mail no log

- Blocos de erro do EF: e-mail do usuário de teste: **não**; qualquer e-mail: **não**.
- Log inteiro do período (todos os níveis): e-mail do usuário de teste: **não**; qualquer e-mail: **não**.
- **Conclusão: não há e-mail nos erros do EF Core nem no resto do log do período.**

**Para o suporte:** no bloqueio por `23503`, os erros do EF listados acima são esperados e não são falha inesperada. O registro de falha é só o do `IFailureLog`.

## Caso B - Corrida natural pela API (30 repetições)

Duas sessões da mesma conta: uma manda o `DELETE` da categoria vazia e a outra o `POST` do lançamento de 20,00. A ordem de envio alterna e o intervalo varia de 0 a 10 ms.

- OK: repetição 1: exclusão concluída; lançamento não registrado
- OK: repetição 2: bloqueio; lançamento mantido
- OK: repetição 3: exclusão concluída; lançamento não registrado
- OK: repetição 4: bloqueio; lançamento mantido
- OK: repetição 5: exclusão concluída; lançamento não registrado
- OK: repetição 6: bloqueio; lançamento mantido
- OK: repetição 7: exclusão concluída; lançamento não registrado
- OK: repetição 8: bloqueio; lançamento mantido
- OK: repetição 9: exclusão concluída; lançamento não registrado
- OK: repetição 10: bloqueio; lançamento mantido
- OK: repetição 11: bloqueio; lançamento mantido
- OK: repetição 12: bloqueio; lançamento mantido
- OK: repetição 13: exclusão concluída; lançamento não registrado
- OK: repetição 14: bloqueio; lançamento mantido
- OK: repetição 15: exclusão concluída; lançamento não registrado
- OK: repetição 16: bloqueio; lançamento mantido
- OK: repetição 17: exclusão concluída; lançamento não registrado
- OK: repetição 18: bloqueio; lançamento mantido
- OK: repetição 19: exclusão concluída; lançamento não registrado
- OK: repetição 20: bloqueio; lançamento mantido
- OK: repetição 21: bloqueio; lançamento mantido
- OK: repetição 22: bloqueio; lançamento mantido
- OK: repetição 23: exclusão concluída; lançamento não registrado
- OK: repetição 24: bloqueio; lançamento mantido
- OK: repetição 25: exclusão concluída; lançamento não registrado
- OK: repetição 26: bloqueio; lançamento mantido
- OK: repetição 27: exclusão concluída; lançamento não registrado
- OK: repetição 28: bloqueio; lançamento mantido
- OK: repetição 29: exclusão concluída; lançamento não registrado
- OK: repetição 30: bloqueio; lançamento mantido

| # | Categoria | Envio | DELETE | POST | Categoria no banco | Lançamentos | Final |
|---|---|---|---|---|---|---|---|
| 1 | 277 | DELETE primeiro, 0 ms | 200 | 400 | excluída | 0 | exclusão concluída; lançamento não registrado |
| 2 | 278 | POST primeiro, 0 ms | 409 | 201 | existe | 1 | bloqueio; lançamento mantido |
| 3 | 279 | DELETE primeiro, 1 ms | 200 | 400 | excluída | 0 | exclusão concluída; lançamento não registrado |
| 4 | 280 | POST primeiro, 1 ms | 409 | 201 | existe | 1 | bloqueio; lançamento mantido |
| 5 | 281 | DELETE primeiro, 3 ms | 200 | 400 | excluída | 0 | exclusão concluída; lançamento não registrado |
| 6 | 282 | POST primeiro, 3 ms | 409 | 201 | existe | 1 | bloqueio; lançamento mantido |
| 7 | 283 | DELETE primeiro, 6 ms | 200 | 400 | excluída | 0 | exclusão concluída; lançamento não registrado |
| 8 | 284 | POST primeiro, 6 ms | 409 | 201 | existe | 1 | bloqueio; lançamento mantido |
| 9 | 285 | DELETE primeiro, 10 ms | 200 | 400 | excluída | 0 | exclusão concluída; lançamento não registrado |
| 10 | 286 | POST primeiro, 10 ms | 409 | 201 | existe | 1 | bloqueio; lançamento mantido |
| 11 | 287 | DELETE primeiro, 0 ms | 409 | 201 | existe | 1 | bloqueio; lançamento mantido |
| 12 | 288 | POST primeiro, 0 ms | 409 | 201 | existe | 1 | bloqueio; lançamento mantido |
| 13 | 289 | DELETE primeiro, 1 ms | 200 | 400 | excluída | 0 | exclusão concluída; lançamento não registrado |
| 14 | 290 | POST primeiro, 1 ms | 409 | 201 | existe | 1 | bloqueio; lançamento mantido |
| 15 | 291 | DELETE primeiro, 3 ms | 200 | 400 | excluída | 0 | exclusão concluída; lançamento não registrado |
| 16 | 292 | POST primeiro, 3 ms | 409 | 201 | existe | 1 | bloqueio; lançamento mantido |
| 17 | 293 | DELETE primeiro, 6 ms | 200 | 400 | excluída | 0 | exclusão concluída; lançamento não registrado |
| 18 | 294 | POST primeiro, 6 ms | 409 | 201 | existe | 1 | bloqueio; lançamento mantido |
| 19 | 295 | DELETE primeiro, 10 ms | 200 | 400 | excluída | 0 | exclusão concluída; lançamento não registrado |
| 20 | 296 | POST primeiro, 10 ms | 409 | 201 | existe | 1 | bloqueio; lançamento mantido |
| 21 | 297 | DELETE primeiro, 0 ms | 409 | 201 | existe | 1 | bloqueio; lançamento mantido |
| 22 | 298 | POST primeiro, 0 ms | 409 | 201 | existe | 1 | bloqueio; lançamento mantido |
| 23 | 299 | DELETE primeiro, 1 ms | 200 | 400 | excluída | 0 | exclusão concluída; lançamento não registrado |
| 24 | 300 | POST primeiro, 1 ms | 409 | 201 | existe | 1 | bloqueio; lançamento mantido |
| 25 | 301 | DELETE primeiro, 3 ms | 200 | 400 | excluída | 0 | exclusão concluída; lançamento não registrado |
| 26 | 302 | POST primeiro, 3 ms | 409 | 201 | existe | 1 | bloqueio; lançamento mantido |
| 27 | 303 | DELETE primeiro, 6 ms | 200 | 400 | excluída | 0 | exclusão concluída; lançamento não registrado |
| 28 | 304 | POST primeiro, 6 ms | 409 | 201 | existe | 1 | bloqueio; lançamento mantido |
| 29 | 305 | DELETE primeiro, 10 ms | 200 | 400 | excluída | 0 | exclusão concluída; lançamento não registrado |
| 30 | 306 | POST primeiro, 10 ms | 409 | 201 | existe | 1 | bloqueio; lançamento mantido |

- OK: as 30 repetições foram executadas
- OK: nenhum lançamento excluído: todo POST 201 tem o seu lançamento no banco
- OK: dados anteriores às repetições idênticos (categorias e lançamentos)
- OK: total de lançamentos igual aos anteriores mais os POST 201
- OK: leitura do log teve código 0
- OK: nenhum registro de falha: marcador 'Registro de falha. Data e hora (UTC):' ausente
- OK: nenhum registro de falha: marcador 'ClaudeStore.Api.Common.Logging.FailureLog' ausente
- OK: log do período contém comandos nas categorias criadas (janela válida)

**Contagem dos finais (informativa)**

- Bloqueio, com o lançamento mantido: **17**. Desses, pelo log do EF, recusados pela FK (23503): 5; os demais, pela checagem prévia.
- Exclusão concluída, com o lançamento não registrado: **13**. POST com "Categoria não encontrada": 12; POST com outro texto (recusa da FK, com texto técnico): 1 (1 no log do EF).
- Final não aceito: **0**.

**Erros do EF Core no caso B** (inclui os do POST que perdeu a corrida, fora do escopo da mudança)

| Categoria | Evento | Nível | Ocorrências | Cita 23503 | Contém e-mail |
|---|---|---|---|---|---|
| `Microsoft.EntityFrameworkCore.Database.Command` | 20102 | fail | 6 | não | não |
| `Microsoft.EntityFrameworkCore.Update` | 10000 | fail | 6 | SIM | não |
| `Microsoft.EntityFrameworkCore.Query` | - | fail/crit | 0 | - | - |
| `Microsoft.EntityFrameworkCore.Database.Connection` | - | fail/crit | 0 | - | - |

E-mail em qualquer trecho do log do caso B: **não**.

## Resumo final

- Verificações executadas: 59
- Falhas: 0
- Resultado: OK
- **E-mail nos logs (não conta como falha):** não há e-mail nos erros do EF Core nem no resto do log do período.
