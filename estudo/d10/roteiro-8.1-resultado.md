# Roteiro 8.1 - bloqueio da exclusão de categoria com lançamentos

- Início: 2026-12-22 18:55:12 UTC (2026-12-22 15:55:12 -03:00 local)
- API: http://localhost:5500; contêineres: claudestore-api e claudestore-postgres
- Script: `estudo/d10/roteiro-8.1-bloqueio.ps1`

- Instante inicial do log da API (relógio do Docker): 2026-12-22T18:55:12Z

- Usuário de teste: roteiro81-***@teste.local (senha e cookie não são gravados)

- A categoria de conferência (id 80) criada pela API aparece no PostgreSQL do Docker.

## Caso 1 - Categoria com exatamente um lançamento antigo

"Março de 2023" está na data de recebimento; a API não permite escolher a data de criação.

**ANTES - tabela "Category"**

```json
{"Id":81,"Title":"Salário","Description":"Criada pelo roteiro 8.1","UserId":"roteiro81-***@teste.local","CreatedAtUtc":"2026-12-22T18:55:13.605009+00:00","UpdateAtUtc":"2026-12-22T18:55:13.605009+00:00"}
```

**ANTES - tabela "Transaction"**

```json
{"Id":72,"Title":"Salário de março","Type":1,"Amount":3000.00,"PaidOrReceivedAt":"2023-03-15T12:00:00+00:00","CategoryId":81,"UserId":"roteiro81-***@teste.local","CreatedAtUtc":"2026-12-22T18:55:13.658046+00:00","UpdateAtUtc":"2026-12-22T18:55:13.658046+00:00"}
```

**Pedido:** `DELETE /v1/categories/81` - **status da resposta:** 409

**Corpo da resposta (bruto)**

```json
{"data":null,"message":"Não é possível excluir a categoria Salário: ela possui lançamentos. Exclua ou mova os lançamentos antes.","errors":null,"code":409}
```

**DEPOIS - tabela "Category"**

```json
{"Id":81,"Title":"Salário","Description":"Criada pelo roteiro 8.1","UserId":"roteiro81-***@teste.local","CreatedAtUtc":"2026-12-22T18:55:13.605009+00:00","UpdateAtUtc":"2026-12-22T18:55:13.605009+00:00"}
```

**DEPOIS - tabela "Transaction"**

```json
{"Id":72,"Title":"Salário de março","Type":1,"Amount":3000.00,"PaidOrReceivedAt":"2023-03-15T12:00:00+00:00","CategoryId":81,"UserId":"roteiro81-***@teste.local","CreatedAtUtc":"2026-12-22T18:55:13.658046+00:00","UpdateAtUtc":"2026-12-22T18:55:13.658046+00:00"}
```

Mensagem decodificada: "Não é possível excluir a categoria Salário: ela possui lançamentos. Exclua ou mova os lançamentos antes."

- OK: ANTES: a categoria existe
- OK: ANTES: 1 lançamento(s) na categoria
- OK: ANTES: lançamento 'Salário de março' gravado com valor 3000, tipo 1, data 2023-03-15
- OK: status da resposta 409
- OK: campo code igual a 409
- OK: mensagem exatamente igual à mensagem de bloqueio da spec
- OK: corpo só com os campos code, data, errors e message
- OK: campo data nulo
- OK: campo errors nulo
- OK: corpo sem texto de exceção, pilha ou mensagem do banco
- OK: categoria idêntica antes e depois
- OK: lançamentos idênticos antes e depois (mesma categoria e mesmos valores)
- OK: categoria continua na lista do usuário (GET /v1/categories)

## Caso 2 - Lançamento sem data de pagamento

**ANTES - tabela "Category"**

```json
{"Id":82,"Title":"Lazer","Description":"Criada pelo roteiro 8.1","UserId":"roteiro81-***@teste.local","CreatedAtUtc":"2026-12-22T18:55:14.353497+00:00","UpdateAtUtc":"2026-12-22T18:55:14.353497+00:00"}
```

**ANTES - tabela "Transaction"**

```json
{"Id":73,"Title":"Cinema","Type":2,"Amount":-80.00,"PaidOrReceivedAt":null,"CategoryId":82,"UserId":"roteiro81-***@teste.local","CreatedAtUtc":"2026-12-22T18:55:14.365583+00:00","UpdateAtUtc":"2026-12-22T18:55:14.365583+00:00"}
```

**Pedido:** `DELETE /v1/categories/82` - **status da resposta:** 409

**Corpo da resposta (bruto)**

```json
{"data":null,"message":"Não é possível excluir a categoria Lazer: ela possui lançamentos. Exclua ou mova os lançamentos antes.","errors":null,"code":409}
```

**DEPOIS - tabela "Category"**

```json
{"Id":82,"Title":"Lazer","Description":"Criada pelo roteiro 8.1","UserId":"roteiro81-***@teste.local","CreatedAtUtc":"2026-12-22T18:55:14.353497+00:00","UpdateAtUtc":"2026-12-22T18:55:14.353497+00:00"}
```

**DEPOIS - tabela "Transaction"**

```json
{"Id":73,"Title":"Cinema","Type":2,"Amount":-80.00,"PaidOrReceivedAt":null,"CategoryId":82,"UserId":"roteiro81-***@teste.local","CreatedAtUtc":"2026-12-22T18:55:14.365583+00:00","UpdateAtUtc":"2026-12-22T18:55:14.365583+00:00"}
```

Mensagem decodificada: "Não é possível excluir a categoria Lazer: ela possui lançamentos. Exclua ou mova os lançamentos antes."

- OK: ANTES: a categoria existe
- OK: ANTES: 1 lançamento(s) na categoria
- OK: ANTES: lançamento 'Cinema' gravado com valor -80, tipo 2, data sem data
- OK: status da resposta 409
- OK: campo code igual a 409
- OK: mensagem exatamente igual à mensagem de bloqueio da spec
- OK: corpo só com os campos code, data, errors e message
- OK: campo data nulo
- OK: campo errors nulo
- OK: corpo sem texto de exceção, pilha ou mensagem do banco
- OK: categoria idêntica antes e depois
- OK: lançamentos idênticos antes e depois (mesma categoria e mesmos valores)
- OK: categoria continua na lista do usuário (GET /v1/categories)

## Caso 3 - Depósito com recebimento futuro

Data de recebimento da spec: 10/01/2027, ainda futura nesta execução.

**ANTES - tabela "Category"**

```json
{"Id":83,"Title":"Freelance","Description":"Criada pelo roteiro 8.1","UserId":"roteiro81-***@teste.local","CreatedAtUtc":"2026-12-22T18:55:14.980031+00:00","UpdateAtUtc":"2026-12-22T18:55:14.980031+00:00"}
```

**ANTES - tabela "Transaction"**

```json
{"Id":74,"Title":"Projeto","Type":1,"Amount":1500.00,"PaidOrReceivedAt":"2027-01-10T12:00:00+00:00","CategoryId":83,"UserId":"roteiro81-***@teste.local","CreatedAtUtc":"2026-12-22T18:55:14.992045+00:00","UpdateAtUtc":"2026-12-22T18:55:14.992045+00:00"}
```

**Pedido:** `DELETE /v1/categories/83` - **status da resposta:** 409

**Corpo da resposta (bruto)**

```json
{"data":null,"message":"Não é possível excluir a categoria Freelance: ela possui lançamentos. Exclua ou mova os lançamentos antes.","errors":null,"code":409}
```

**DEPOIS - tabela "Category"**

```json
{"Id":83,"Title":"Freelance","Description":"Criada pelo roteiro 8.1","UserId":"roteiro81-***@teste.local","CreatedAtUtc":"2026-12-22T18:55:14.980031+00:00","UpdateAtUtc":"2026-12-22T18:55:14.980031+00:00"}
```

**DEPOIS - tabela "Transaction"**

```json
{"Id":74,"Title":"Projeto","Type":1,"Amount":1500.00,"PaidOrReceivedAt":"2027-01-10T12:00:00+00:00","CategoryId":83,"UserId":"roteiro81-***@teste.local","CreatedAtUtc":"2026-12-22T18:55:14.992045+00:00","UpdateAtUtc":"2026-12-22T18:55:14.992045+00:00"}
```

Mensagem decodificada: "Não é possível excluir a categoria Freelance: ela possui lançamentos. Exclua ou mova os lançamentos antes."

- OK: ANTES: a categoria existe
- OK: ANTES: 1 lançamento(s) na categoria
- OK: ANTES: lançamento 'Projeto' gravado com valor 1500, tipo 1, data 2027-01-10
- OK: status da resposta 409
- OK: campo code igual a 409
- OK: mensagem exatamente igual à mensagem de bloqueio da spec
- OK: corpo só com os campos code, data, errors e message
- OK: campo data nulo
- OK: campo errors nulo
- OK: corpo sem texto de exceção, pilha ou mensagem do banco
- OK: categoria idêntica antes e depois
- OK: lançamentos idênticos antes e depois (mesma categoria e mesmos valores)
- OK: categoria continua na lista do usuário (GET /v1/categories)

## Caso 4 - Bloqueio preserva os lançamentos

Os três lançamentos são saques; o banco grava saque com valor negativo.

**ANTES - tabela "Category"**

```json
{"Id":84,"Title":"Mercado","Description":"Criada pelo roteiro 8.1","UserId":"roteiro81-***@teste.local","CreatedAtUtc":"2026-12-22T18:55:15.555222+00:00","UpdateAtUtc":"2026-12-22T18:55:15.555222+00:00"}
```

**ANTES - tabela "Transaction"**

```json
{"Id":75,"Title":"Compra 1","Type":2,"Amount":-50.00,"PaidOrReceivedAt":"2026-12-22T12:00:00+00:00","CategoryId":84,"UserId":"roteiro81-***@teste.local","CreatedAtUtc":"2026-12-22T18:55:15.567678+00:00","UpdateAtUtc":"2026-12-22T18:55:15.567678+00:00"}
{"Id":76,"Title":"Compra 2","Type":2,"Amount":-120.00,"PaidOrReceivedAt":"2026-12-22T12:00:00+00:00","CategoryId":84,"UserId":"roteiro81-***@teste.local","CreatedAtUtc":"2026-12-22T18:55:15.576712+00:00","UpdateAtUtc":"2026-12-22T18:55:15.576712+00:00"}
{"Id":77,"Title":"Compra 3","Type":2,"Amount":-35.90,"PaidOrReceivedAt":"2026-12-22T12:00:00+00:00","CategoryId":84,"UserId":"roteiro81-***@teste.local","CreatedAtUtc":"2026-12-22T18:55:15.585556+00:00","UpdateAtUtc":"2026-12-22T18:55:15.585556+00:00"}
```

**Pedido:** `DELETE /v1/categories/84` - **status da resposta:** 409

**Corpo da resposta (bruto)**

```json
{"data":null,"message":"Não é possível excluir a categoria Mercado: ela possui lançamentos. Exclua ou mova os lançamentos antes.","errors":null,"code":409}
```

**DEPOIS - tabela "Category"**

```json
{"Id":84,"Title":"Mercado","Description":"Criada pelo roteiro 8.1","UserId":"roteiro81-***@teste.local","CreatedAtUtc":"2026-12-22T18:55:15.555222+00:00","UpdateAtUtc":"2026-12-22T18:55:15.555222+00:00"}
```

**DEPOIS - tabela "Transaction"**

```json
{"Id":75,"Title":"Compra 1","Type":2,"Amount":-50.00,"PaidOrReceivedAt":"2026-12-22T12:00:00+00:00","CategoryId":84,"UserId":"roteiro81-***@teste.local","CreatedAtUtc":"2026-12-22T18:55:15.567678+00:00","UpdateAtUtc":"2026-12-22T18:55:15.567678+00:00"}
{"Id":76,"Title":"Compra 2","Type":2,"Amount":-120.00,"PaidOrReceivedAt":"2026-12-22T12:00:00+00:00","CategoryId":84,"UserId":"roteiro81-***@teste.local","CreatedAtUtc":"2026-12-22T18:55:15.576712+00:00","UpdateAtUtc":"2026-12-22T18:55:15.576712+00:00"}
{"Id":77,"Title":"Compra 3","Type":2,"Amount":-35.90,"PaidOrReceivedAt":"2026-12-22T12:00:00+00:00","CategoryId":84,"UserId":"roteiro81-***@teste.local","CreatedAtUtc":"2026-12-22T18:55:15.585556+00:00","UpdateAtUtc":"2026-12-22T18:55:15.585556+00:00"}
```

Mensagem decodificada: "Não é possível excluir a categoria Mercado: ela possui lançamentos. Exclua ou mova os lançamentos antes."

- OK: ANTES: a categoria existe
- OK: ANTES: 3 lançamento(s) na categoria
- OK: ANTES: lançamento 'Compra 1' gravado com valor -50, tipo 2, data 2026-12-22
- OK: ANTES: lançamento 'Compra 2' gravado com valor -120, tipo 2, data 2026-12-22
- OK: ANTES: lançamento 'Compra 3' gravado com valor -35.9, tipo 2, data 2026-12-22
- OK: status da resposta 409
- OK: campo code igual a 409
- OK: mensagem exatamente igual à mensagem de bloqueio da spec
- OK: corpo só com os campos code, data, errors e message
- OK: campo data nulo
- OK: campo errors nulo
- OK: corpo sem texto de exceção, pilha ou mensagem do banco
- OK: categoria idêntica antes e depois
- OK: lançamentos idênticos antes e depois (mesma categoria e mesmos valores)
- OK: categoria continua na lista do usuário (GET /v1/categories)

## Caso 5 - Categoria que perdeu o único lançamento (não recebe bloqueio)

Pela spec, o resultado esperado é exclusão concluída. O lançamento é movido para "Lazer" (caso 2) antes do pedido.

**ANTES DE MOVER - tabela "Category"**

```json
{"Id":85,"Title":"Viagem","Description":"Criada pelo roteiro 8.1","UserId":"roteiro81-***@teste.local","CreatedAtUtc":"2026-12-22T18:55:16.145038+00:00","UpdateAtUtc":"2026-12-22T18:55:16.145038+00:00"}
```

**ANTES DE MOVER - tabela "Transaction"**

```json
{"Id":78,"Title":"Passagem","Type":2,"Amount":-200.00,"PaidOrReceivedAt":"2026-12-22T12:00:00+00:00","CategoryId":85,"UserId":"roteiro81-***@teste.local","CreatedAtUtc":"2026-12-22T18:55:16.156021+00:00","UpdateAtUtc":"2026-12-22T18:55:16.156021+00:00"}
```

**ANTES (depois de mover) - tabela "Category"**

```json
{"Id":82,"Title":"Lazer","Description":"Criada pelo roteiro 8.1","UserId":"roteiro81-***@teste.local","CreatedAtUtc":"2026-12-22T18:55:14.353497+00:00","UpdateAtUtc":"2026-12-22T18:55:14.353497+00:00"}
{"Id":85,"Title":"Viagem","Description":"Criada pelo roteiro 8.1","UserId":"roteiro81-***@teste.local","CreatedAtUtc":"2026-12-22T18:55:16.145038+00:00","UpdateAtUtc":"2026-12-22T18:55:16.145038+00:00"}
```

**ANTES (depois de mover) - tabela "Transaction"**

```json
{"Id":73,"Title":"Cinema","Type":2,"Amount":-80.00,"PaidOrReceivedAt":null,"CategoryId":82,"UserId":"roteiro81-***@teste.local","CreatedAtUtc":"2026-12-22T18:55:14.365583+00:00","UpdateAtUtc":"2026-12-22T18:55:14.365583+00:00"}
{"Id":78,"Title":"Passagem","Type":2,"Amount":-200.00,"PaidOrReceivedAt":"2026-12-22T12:00:00+00:00","CategoryId":82,"UserId":"roteiro81-***@teste.local","CreatedAtUtc":"2026-12-22T18:55:16.156021+00:00","UpdateAtUtc":"2026-12-22T18:55:16.445379+00:00"}
```

**Pedido:** `DELETE /v1/categories/85` - **status da resposta:** 200

**Corpo da resposta (bruto)**

```json
{"data":{"id":85,"title":"Viagem","description":"Criada pelo roteiro 8.1","userId":"roteiro81-***@teste.local","createdAtUtc":"2026-12-22T18:55:16.145038Z","updateAtUtc":"2026-12-22T18:55:16.145038Z","transactions":[]},"message":"Categoria removida com sucesso","errors":null,"code":200}
```

**DEPOIS - tabela "Category"**

```json
{"Id":82,"Title":"Lazer","Description":"Criada pelo roteiro 8.1","UserId":"roteiro81-***@teste.local","CreatedAtUtc":"2026-12-22T18:55:14.353497+00:00","UpdateAtUtc":"2026-12-22T18:55:14.353497+00:00"}
```

**DEPOIS - tabela "Transaction"**

```json
{"Id":73,"Title":"Cinema","Type":2,"Amount":-80.00,"PaidOrReceivedAt":null,"CategoryId":82,"UserId":"roteiro81-***@teste.local","CreatedAtUtc":"2026-12-22T18:55:14.365583+00:00","UpdateAtUtc":"2026-12-22T18:55:14.365583+00:00"}
{"Id":78,"Title":"Passagem","Type":2,"Amount":-200.00,"PaidOrReceivedAt":"2026-12-22T12:00:00+00:00","CategoryId":82,"UserId":"roteiro81-***@teste.local","CreatedAtUtc":"2026-12-22T18:55:16.156021+00:00","UpdateAtUtc":"2026-12-22T18:55:16.445379+00:00"}
```

- OK: ANTES DE MOVER: Viagem tem exatamente 1 lançamento
- OK: ANTES: Viagem existe e tem 0 lançamentos
- OK: ANTES: o lançamento movido está em Lazer
- OK: status da resposta 200 (sem bloqueio)
- OK: campo code igual a 200
- OK: resposta sem a mensagem de bloqueio
- OK: campo errors nulo
- OK: DEPOIS: Viagem não existe mais
- OK: DEPOIS: a categoria Lazer está idêntica
- OK: lançamentos de Lazer, inclusive o movido, idênticos antes e depois

## Bloqueio não gera registro de falha (log da API)

Comando: `docker logs --since 2026-12-22T18:55:12Z claudestore-api` (o log não é copiado para a evidência).

- Código de saída: 0; linhas lidas: 279
- Ocorrências de `Registro de falha. Data e hora (UTC):`: 0
- Ocorrências de `ClaudeStore.Api.Common.Logging.FailureLog`: 0

- OK: leitura do log teve código 0
- OK: log do período não está vazio
- OK: log do período contém comandos do EF
- OK: log do período contém o DELETE de categoria do caso 5
- OK: nenhum registro de falha: marcador 'Registro de falha. Data e hora (UTC):' ausente
- OK: nenhum registro de falha: marcador 'ClaudeStore.Api.Common.Logging.FailureLog' ausente

## Resumo final

- Verificações executadas: 70
- Falhas: 0
- Resultado: OK
