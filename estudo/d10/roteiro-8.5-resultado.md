# Roteiro 8.5 - falha inesperada na exclusão de categoria (banco parado)

- Início: 2026-12-22 19:18:19 UTC (2026-12-22 16:18:19 -03:00 local)
- API: http://localhost:5500; contêineres: claudestore-api e claudestore-postgres (serviço `postgres`)
- Script: `estudo/d10/roteiro-8.5-falha-inesperada.ps1`
- Usuário de teste: identificador numérico **76**, lido por SELECT em "IdentityUser" antes de parar o banco (e-mail, senha e cookie não são gravados)
- Categorias: "Teste" (id 130, vazia) e "Mercado" (id 131, com 3 lançamentos)

**O que este roteiro cobre e o que não cobre**

- O banco é parado antes do pedido, e a falha ocorre durante o processamento, na primeira consulta do handler. O texto real do erro pode ser outro que não o "Connection refused" do exemplo da spec.
- **Mensagem genérica na tela:** não é conferida aqui, porque o roteiro só chama a API. Está coberta pelos testes Playwright da 7.9a (`ClaudeStore.E2E/Falhas/ContainersParadosTests.cs`), que passaram no D9 (`estudo/d9/05-e2e-etapa-b.md`): "Falha inesperada mostra somente a mensagem genérica" e "Falha inesperada não é anunciada como exclusão".
- **Troca de e-mail por `***`:** só acontece se o texto do erro trouxer e-mail, o que este cenário não força. Aqui se confere que o registro não tem e-mail; a troca está coberta por unidade (`EmailMaskTests` e `FailureLogTests`).
- **UTC e não horário local:** se o contêiner estiver em UTC, os dois coincidem. A diferença está coberta por unidade (`FailureLogTests`, `Write_RelogioComHorarioLocalDeBrasilia_...`).

## Banco parado, API no ar

**ANTES - tabela "Category" (todas do usuário)**

```json
{"Id":130,"Title":"Teste","Description":"Criada pelo roteiro 8.5","UserId":"(e-mail do usuário de teste)","CreatedAtUtc":"2026-12-22T19:18:19.80229+00:00","UpdateAtUtc":"2026-12-22T19:18:19.80229+00:00"}
{"Id":131,"Title":"Mercado","Description":"Criada pelo roteiro 8.5","UserId":"(e-mail do usuário de teste)","CreatedAtUtc":"2026-12-22T19:18:19.817103+00:00","UpdateAtUtc":"2026-12-22T19:18:19.817103+00:00"}
```

**ANTES - tabela "Transaction" (todos do usuário)**

```json
{"Id":113,"Title":"Compra 1","Type":2,"Amount":-50.00,"PaidOrReceivedAt":null,"CategoryId":131,"UserId":"(e-mail do usuário de teste)","CreatedAtUtc":"2026-12-22T19:18:19.831258+00:00","UpdateAtUtc":"2026-12-22T19:18:19.831258+00:00"}
{"Id":114,"Title":"Compra 2","Type":2,"Amount":-120.00,"PaidOrReceivedAt":null,"CategoryId":131,"UserId":"(e-mail do usuário de teste)","CreatedAtUtc":"2026-12-22T19:18:19.844394+00:00","UpdateAtUtc":"2026-12-22T19:18:19.844394+00:00"}
{"Id":115,"Title":"Compra 3","Type":2,"Amount":-35.90,"PaidOrReceivedAt":null,"CategoryId":131,"UserId":"(e-mail do usuário de teste)","CreatedAtUtc":"2026-12-22T19:18:19.852545+00:00","UpdateAtUtc":"2026-12-22T19:18:19.852545+00:00"}
```

- OK: contêiner do banco parado
- OK: API continua respondendo (GET / com 200)

## DELETE com o banco parado: categoria "Teste"

**Pedido:** `DELETE /v1/categories/130` - **status da resposta:** 500 - tempo: 0 s

**Corpo da resposta (bruto)**

```json
{"data":null,"message":"Não foi possível remover a categoria","errors":null,"code":500}
```

- OK: status da resposta 500
- OK: campo code igual a 500
- OK: mensagem exatamente 'Não foi possível remover a categoria' (texto fixo da API)
- OK: corpo só com os campos code, data, errors e message
- OK: campos data e errors nulos
- OK: corpo sem texto de exceção, pilha ou mensagem do banco

## DELETE com o banco parado: categoria "Mercado"

**Pedido:** `DELETE /v1/categories/131` - **status da resposta:** 500 - tempo: 8 s

**Corpo da resposta (bruto)**

```json
{"data":null,"message":"Não foi possível remover a categoria","errors":null,"code":500}
```

- OK: status da resposta 500
- OK: campo code igual a 500
- OK: mensagem exatamente 'Não foi possível remover a categoria' (texto fixo da API)
- OK: corpo só com os campos code, data, errors e message
- OK: campos data e errors nulos
- OK: corpo sem texto de exceção, pilha ou mensagem do banco

## Registro de falha e log da API com o banco parado

Comando: `docker logs --since 2026-12-22T19:18:20Z claudestore-api`, lido antes de religar o banco. Linhas: 182. Só os trechos relevantes são copiados.

- OK: leitura do log teve código 0
- OK: exatamente um registro de falha por pedido (2)

### Registro do pedido da categoria "Teste" (id 130)

- OK: o registro tem só os campos data e hora, categoria, usuário e erro completo
- OK: data e hora em UTC (sufixo Z)
- OK: data e hora entre o início e o fim do pedido, pelo relógio do servidor
- OK: identificador da categoria igual a 130
- OK: identificador do usuário igual ao Id numérico lido por SELECT (76)
- OK: erro completo começa pelo tipo e pela mensagem da exceção
- OK: erro completo termina na pilha em CategoryHandler.DeleteAsync (sem corte; o pedido chegou ao handler)
- OK: cada exceção interna do erro completo está inteira (início e fim)
- OK: as exceções internas vistas pelo EF Core neste pedido estão no erro completo
- OK: registro de falha sem nenhum e-mail

Exceções internas no erro completo: 1. Trechos trocados por `***` pelo IFailureLog: 0.

**Registro de falha (17 linha(s) de pilha omitida(s) só na evidência)**

```text
fail: ClaudeStore.Api.Common.Logging.FailureLog[0]
      Registro de falha. Data e hora (UTC): 2026-12-22T19:18:21.2101328Z; categoria: 130; usuário: 76; erro completo: System.InvalidOperationException: An exception has been raised that is likely due to a transient failure.
       ---> Npgsql.PostgresException (0x80004005): 57P01: terminating connection due to administrator command
        Exception data:
          Severity: FATAL
          SqlState: 57P01
          MessageText: terminating connection due to administrator command
          File: postgres.c
          Line: 3286
          Routine: ProcessInterrupts
         --- End of inner exception stack trace ---
         at ClaudeStore.Api.Handlers.CategoryHandler.DeleteAsync(DeleteCategoryRequest request) in /src/ClaudeStore.Api/Handlers/CategoryHandler.cs:line 71
```

### Registro do pedido da categoria "Mercado" (id 131)

- OK: o registro tem só os campos data e hora, categoria, usuário e erro completo
- OK: data e hora em UTC (sufixo Z)
- OK: data e hora entre o início e o fim do pedido, pelo relógio do servidor
- OK: identificador da categoria igual a 131
- OK: identificador do usuário igual ao Id numérico lido por SELECT (76)
- OK: erro completo começa pelo tipo e pela mensagem da exceção
- OK: erro completo termina na pilha em CategoryHandler.DeleteAsync (sem corte; o pedido chegou ao handler)
- OK: cada exceção interna do erro completo está inteira (início e fim)
- OK: as exceções internas vistas pelo EF Core neste pedido estão no erro completo
- OK: registro de falha sem nenhum e-mail

Exceções internas no erro completo: 2. Trechos trocados por `***` pelo IFailureLog: 0.

**Registro de falha (25 linha(s) de pilha omitida(s) só na evidência)**

```text
fail: ClaudeStore.Api.Common.Logging.FailureLog[0]
      Registro de falha. Data e hora (UTC): 2026-12-22T19:18:29.2607159Z; categoria: 131; usuário: 76; erro completo: System.InvalidOperationException: An exception has been raised that is likely due to a transient failure.
       ---> Npgsql.NpgsqlException (0x80004005): Resource temporarily unavailable
       ---> System.Net.Sockets.SocketException (00000001, 11): Resource temporarily unavailable
      --- End of stack trace from previous location ---
      --- End of stack trace from previous location ---
         --- End of inner exception stack trace ---
         at ClaudeStore.Api.Handlers.CategoryHandler.DeleteAsync(DeleteCategoryRequest request) in /src/ClaudeStore.Api/Handlers/CategoryHandler.cs:line 71
```

### Todos os erros (fail/crit) do período

| Categoria | Evento | Nível | Ocorrências | Contém e-mail |
|---|---|---|---|---|
| `ClaudeStore.Api.Common.Logging.FailureLog` | 0 | fail | 2 | não |
| `Microsoft.EntityFrameworkCore.Database.Command` | 20102 | fail | 1 | não |
| `Microsoft.EntityFrameworkCore.Database.Connection` | 20004 | fail | 1 | não |
| `Microsoft.EntityFrameworkCore.Query` | 10100 | fail | 2 | não |

### Resultado: e-mail no log inteiro do período (decisão do PO, tarefa 1.4)

- E-mail do usuário de teste: **não**; qualquer e-mail: **não** (todos os níveis e categorias).
- **Conclusão: não há e-mail em nenhum trecho do log do período; a 1.4 continua sem acionamento.**

## Depois de religar o banco

- OK: banco religado e aplicação consultando o banco
- OK: a API não reiniciou durante o roteiro
- OK: as 2 categorias estão idênticas antes e depois
- OK: os 3 lançamentos estão idênticos antes e depois

**DEPOIS - tabela "Category" (todas do usuário)**

```json
{"Id":130,"Title":"Teste","Description":"Criada pelo roteiro 8.5","UserId":"(e-mail do usuário de teste)","CreatedAtUtc":"2026-12-22T19:18:19.80229+00:00","UpdateAtUtc":"2026-12-22T19:18:19.80229+00:00"}
{"Id":131,"Title":"Mercado","Description":"Criada pelo roteiro 8.5","UserId":"(e-mail do usuário de teste)","CreatedAtUtc":"2026-12-22T19:18:19.817103+00:00","UpdateAtUtc":"2026-12-22T19:18:19.817103+00:00"}
```

**DEPOIS - tabela "Transaction" (todos do usuário)**

```json
{"Id":113,"Title":"Compra 1","Type":2,"Amount":-50.00,"PaidOrReceivedAt":null,"CategoryId":131,"UserId":"(e-mail do usuário de teste)","CreatedAtUtc":"2026-12-22T19:18:19.831258+00:00","UpdateAtUtc":"2026-12-22T19:18:19.831258+00:00"}
{"Id":114,"Title":"Compra 2","Type":2,"Amount":-120.00,"PaidOrReceivedAt":null,"CategoryId":131,"UserId":"(e-mail do usuário de teste)","CreatedAtUtc":"2026-12-22T19:18:19.844394+00:00","UpdateAtUtc":"2026-12-22T19:18:19.844394+00:00"}
{"Id":115,"Title":"Compra 3","Type":2,"Amount":-35.90,"PaidOrReceivedAt":null,"CategoryId":131,"UserId":"(e-mail do usuário de teste)","CreatedAtUtc":"2026-12-22T19:18:19.852545+00:00","UpdateAtUtc":"2026-12-22T19:18:19.852545+00:00"}
```

## Resumo final

- Verificações executadas: 40
- Falhas: 0
- Resultado: OK
- **E-mail no log (decisão do PO, tarefa 1.4; não conta como falha):** não há e-mail em nenhum trecho do log do período; a 1.4 continua sem acionamento.
