# Roteiro 8.3 - dono e autenticação na exclusão de categoria

- Início: 2026-12-22 19:03:36 UTC (2026-12-22 16:03:36 -03:00 local)
- API: http://localhost:5500; contêineres: claudestore-api e claudestore-postgres
- Script: `estudo/d10/roteiro-8.3-dono-autenticacao.ps1`

- Usuário A: roteiro83-a-***@teste.local; usuária B: roteiro83-b-***@teste.local (senhas e cookies não são gravados)
- Ids: "Mercado" (7 da spec) = 92; "Reserva" (8 da spec) = 93; "Teste" (5 da spec) = 94; inexistente (999 da spec) = 1000095 (maior id da tabela + 1.000.000)
- Lançamentos de "Mercado": saques de 50,00, 120,00 e 35,90 (gravados negativos); a spec não fixa os valores nestes cenários.

## Caso 1 - Sem autenticação: categoria com 3 lançamentos

**ANTES - tabela "Category" (todas de A e B)**

```json
{"Id":92,"Title":"Mercado","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.962952+00:00","UpdateAtUtc":"2026-12-22T19:03:36.962952+00:00"}
{"Id":93,"Title":"Reserva","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.013598+00:00","UpdateAtUtc":"2026-12-22T19:03:37.013598+00:00"}
{"Id":94,"Title":"Teste","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.022094+00:00","UpdateAtUtc":"2026-12-22T19:03:37.022094+00:00"}
{"Id":95,"Title":"Lazer","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-b-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.031322+00:00","UpdateAtUtc":"2026-12-22T19:03:37.031322+00:00"}
```

**ANTES - tabela "Transaction" (todos de A e B)**

```json
{"Id":86,"Title":"Compra 1","Type":2,"Amount":-50.00,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.984418+00:00","UpdateAtUtc":"2026-12-22T19:03:36.984418+00:00"}
{"Id":87,"Title":"Compra 2","Type":2,"Amount":-120.00,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.99511+00:00","UpdateAtUtc":"2026-12-22T19:03:36.99511+00:00"}
{"Id":88,"Title":"Compra 3","Type":2,"Amount":-35.90,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.00486+00:00","UpdateAtUtc":"2026-12-22T19:03:37.00486+00:00"}
{"Id":89,"Title":"Cinema","Type":2,"Amount":-80.00,"PaidOrReceivedAt":null,"CategoryId":95,"UserId":"roteiro83-b-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.042399+00:00","UpdateAtUtc":"2026-12-22T19:03:37.042399+00:00"}
```

- OK: ANTES: a categoria 92 existe
- OK: ANTES: a categoria 92 tem 3 lançamento(s)

**Pedido sem cookie, sem X-Requested-With:** `DELETE /v1/categories/92`

Status observado: 302; caminho do Location (sem query string): /Account/Login

**Corpo da resposta (bruto)**

```text
(vazio)
```

- OK: pedido recusado, sem X-Requested-With (status 302 ou 401)

**Pedido sem cookie, com X-Requested-With: XMLHttpRequest:** `DELETE /v1/categories/92`

Status observado: 401; caminho do Location (sem query string): /Account/Login

**Corpo da resposta (bruto)**

```text
(vazio)
```

- OK: pedido recusado, com X-Requested-With: XMLHttpRequest (status 302 ou 401)

**DEPOIS - tabela "Category" (todas de A e B)**

```json
{"Id":92,"Title":"Mercado","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.962952+00:00","UpdateAtUtc":"2026-12-22T19:03:36.962952+00:00"}
{"Id":93,"Title":"Reserva","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.013598+00:00","UpdateAtUtc":"2026-12-22T19:03:37.013598+00:00"}
{"Id":94,"Title":"Teste","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.022094+00:00","UpdateAtUtc":"2026-12-22T19:03:37.022094+00:00"}
{"Id":95,"Title":"Lazer","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-b-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.031322+00:00","UpdateAtUtc":"2026-12-22T19:03:37.031322+00:00"}
```

**DEPOIS - tabela "Transaction" (todos de A e B)**

```json
{"Id":86,"Title":"Compra 1","Type":2,"Amount":-50.00,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.984418+00:00","UpdateAtUtc":"2026-12-22T19:03:36.984418+00:00"}
{"Id":87,"Title":"Compra 2","Type":2,"Amount":-120.00,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.99511+00:00","UpdateAtUtc":"2026-12-22T19:03:36.99511+00:00"}
{"Id":88,"Title":"Compra 3","Type":2,"Amount":-35.90,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.00486+00:00","UpdateAtUtc":"2026-12-22T19:03:37.00486+00:00"}
{"Id":89,"Title":"Cinema","Type":2,"Amount":-80.00,"PaidOrReceivedAt":null,"CategoryId":95,"UserId":"roteiro83-b-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.042399+00:00","UpdateAtUtc":"2026-12-22T19:03:37.042399+00:00"}
```

- OK: categorias de A e B idênticas antes e depois (nenhuma sumiu)
- OK: lançamentos de A e B idênticos antes e depois

## Caso 2 - Sem autenticação: categoria vazia

**ANTES - tabela "Category" (todas de A e B)**

```json
{"Id":92,"Title":"Mercado","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.962952+00:00","UpdateAtUtc":"2026-12-22T19:03:36.962952+00:00"}
{"Id":93,"Title":"Reserva","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.013598+00:00","UpdateAtUtc":"2026-12-22T19:03:37.013598+00:00"}
{"Id":94,"Title":"Teste","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.022094+00:00","UpdateAtUtc":"2026-12-22T19:03:37.022094+00:00"}
{"Id":95,"Title":"Lazer","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-b-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.031322+00:00","UpdateAtUtc":"2026-12-22T19:03:37.031322+00:00"}
```

**ANTES - tabela "Transaction" (todos de A e B)**

```json
{"Id":86,"Title":"Compra 1","Type":2,"Amount":-50.00,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.984418+00:00","UpdateAtUtc":"2026-12-22T19:03:36.984418+00:00"}
{"Id":87,"Title":"Compra 2","Type":2,"Amount":-120.00,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.99511+00:00","UpdateAtUtc":"2026-12-22T19:03:36.99511+00:00"}
{"Id":88,"Title":"Compra 3","Type":2,"Amount":-35.90,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.00486+00:00","UpdateAtUtc":"2026-12-22T19:03:37.00486+00:00"}
{"Id":89,"Title":"Cinema","Type":2,"Amount":-80.00,"PaidOrReceivedAt":null,"CategoryId":95,"UserId":"roteiro83-b-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.042399+00:00","UpdateAtUtc":"2026-12-22T19:03:37.042399+00:00"}
```

- OK: ANTES: a categoria 94 existe
- OK: ANTES: a categoria 94 tem 0 lançamento(s)

**Pedido sem cookie, sem X-Requested-With:** `DELETE /v1/categories/94`

Status observado: 302; caminho do Location (sem query string): /Account/Login

**Corpo da resposta (bruto)**

```text
(vazio)
```

- OK: pedido recusado, sem X-Requested-With (status 302 ou 401)

**Pedido sem cookie, com X-Requested-With: XMLHttpRequest:** `DELETE /v1/categories/94`

Status observado: 401; caminho do Location (sem query string): /Account/Login

**Corpo da resposta (bruto)**

```text
(vazio)
```

- OK: pedido recusado, com X-Requested-With: XMLHttpRequest (status 302 ou 401)

**DEPOIS - tabela "Category" (todas de A e B)**

```json
{"Id":92,"Title":"Mercado","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.962952+00:00","UpdateAtUtc":"2026-12-22T19:03:36.962952+00:00"}
{"Id":93,"Title":"Reserva","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.013598+00:00","UpdateAtUtc":"2026-12-22T19:03:37.013598+00:00"}
{"Id":94,"Title":"Teste","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.022094+00:00","UpdateAtUtc":"2026-12-22T19:03:37.022094+00:00"}
{"Id":95,"Title":"Lazer","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-b-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.031322+00:00","UpdateAtUtc":"2026-12-22T19:03:37.031322+00:00"}
```

**DEPOIS - tabela "Transaction" (todos de A e B)**

```json
{"Id":86,"Title":"Compra 1","Type":2,"Amount":-50.00,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.984418+00:00","UpdateAtUtc":"2026-12-22T19:03:36.984418+00:00"}
{"Id":87,"Title":"Compra 2","Type":2,"Amount":-120.00,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.99511+00:00","UpdateAtUtc":"2026-12-22T19:03:36.99511+00:00"}
{"Id":88,"Title":"Compra 3","Type":2,"Amount":-35.90,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.00486+00:00","UpdateAtUtc":"2026-12-22T19:03:37.00486+00:00"}
{"Id":89,"Title":"Cinema","Type":2,"Amount":-80.00,"PaidOrReceivedAt":null,"CategoryId":95,"UserId":"roteiro83-b-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.042399+00:00","UpdateAtUtc":"2026-12-22T19:03:37.042399+00:00"}
```

- OK: categorias de A e B idênticas antes e depois (nenhuma sumiu)
- OK: lançamentos de A e B idênticos antes e depois

## Caso 3 - Sem autenticação: categoria inexistente

**ANTES - tabela "Category" (todas de A e B)**

```json
{"Id":92,"Title":"Mercado","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.962952+00:00","UpdateAtUtc":"2026-12-22T19:03:36.962952+00:00"}
{"Id":93,"Title":"Reserva","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.013598+00:00","UpdateAtUtc":"2026-12-22T19:03:37.013598+00:00"}
{"Id":94,"Title":"Teste","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.022094+00:00","UpdateAtUtc":"2026-12-22T19:03:37.022094+00:00"}
{"Id":95,"Title":"Lazer","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-b-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.031322+00:00","UpdateAtUtc":"2026-12-22T19:03:37.031322+00:00"}
```

**ANTES - tabela "Transaction" (todos de A e B)**

```json
{"Id":86,"Title":"Compra 1","Type":2,"Amount":-50.00,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.984418+00:00","UpdateAtUtc":"2026-12-22T19:03:36.984418+00:00"}
{"Id":87,"Title":"Compra 2","Type":2,"Amount":-120.00,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.99511+00:00","UpdateAtUtc":"2026-12-22T19:03:36.99511+00:00"}
{"Id":88,"Title":"Compra 3","Type":2,"Amount":-35.90,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.00486+00:00","UpdateAtUtc":"2026-12-22T19:03:37.00486+00:00"}
{"Id":89,"Title":"Cinema","Type":2,"Amount":-80.00,"PaidOrReceivedAt":null,"CategoryId":95,"UserId":"roteiro83-b-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.042399+00:00","UpdateAtUtc":"2026-12-22T19:03:37.042399+00:00"}
```

- OK: ANTES: a categoria 1000095 não existe
- OK: ANTES: a categoria 1000095 tem 0 lançamento(s)

**Pedido sem cookie, sem X-Requested-With:** `DELETE /v1/categories/1000095`

Status observado: 302; caminho do Location (sem query string): /Account/Login

**Corpo da resposta (bruto)**

```text
(vazio)
```

- OK: pedido recusado, sem X-Requested-With (status 302 ou 401)

**Pedido sem cookie, com X-Requested-With: XMLHttpRequest:** `DELETE /v1/categories/1000095`

Status observado: 401; caminho do Location (sem query string): /Account/Login

**Corpo da resposta (bruto)**

```text
(vazio)
```

- OK: pedido recusado, com X-Requested-With: XMLHttpRequest (status 302 ou 401)

**DEPOIS - tabela "Category" (todas de A e B)**

```json
{"Id":92,"Title":"Mercado","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.962952+00:00","UpdateAtUtc":"2026-12-22T19:03:36.962952+00:00"}
{"Id":93,"Title":"Reserva","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.013598+00:00","UpdateAtUtc":"2026-12-22T19:03:37.013598+00:00"}
{"Id":94,"Title":"Teste","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.022094+00:00","UpdateAtUtc":"2026-12-22T19:03:37.022094+00:00"}
{"Id":95,"Title":"Lazer","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-b-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.031322+00:00","UpdateAtUtc":"2026-12-22T19:03:37.031322+00:00"}
```

**DEPOIS - tabela "Transaction" (todos de A e B)**

```json
{"Id":86,"Title":"Compra 1","Type":2,"Amount":-50.00,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.984418+00:00","UpdateAtUtc":"2026-12-22T19:03:36.984418+00:00"}
{"Id":87,"Title":"Compra 2","Type":2,"Amount":-120.00,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.99511+00:00","UpdateAtUtc":"2026-12-22T19:03:36.99511+00:00"}
{"Id":88,"Title":"Compra 3","Type":2,"Amount":-35.90,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.00486+00:00","UpdateAtUtc":"2026-12-22T19:03:37.00486+00:00"}
{"Id":89,"Title":"Cinema","Type":2,"Amount":-80.00,"PaidOrReceivedAt":null,"CategoryId":95,"UserId":"roteiro83-b-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.042399+00:00","UpdateAtUtc":"2026-12-22T19:03:37.042399+00:00"}
```

- OK: categorias de A e B idênticas antes e depois (nenhuma sumiu)
- OK: lançamentos de A e B idênticos antes e depois
- OK: DEPOIS: a categoria 1000095 continua não existindo

## Caso 4 - Outro usuário: categoria de A com 3 lançamentos (e resposta idêntica)

**ANTES - tabela "Category" (todas de A e B)**

```json
{"Id":92,"Title":"Mercado","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.962952+00:00","UpdateAtUtc":"2026-12-22T19:03:36.962952+00:00"}
{"Id":93,"Title":"Reserva","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.013598+00:00","UpdateAtUtc":"2026-12-22T19:03:37.013598+00:00"}
{"Id":94,"Title":"Teste","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.022094+00:00","UpdateAtUtc":"2026-12-22T19:03:37.022094+00:00"}
{"Id":95,"Title":"Lazer","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-b-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.031322+00:00","UpdateAtUtc":"2026-12-22T19:03:37.031322+00:00"}
```

**ANTES - tabela "Transaction" (todos de A e B)**

```json
{"Id":86,"Title":"Compra 1","Type":2,"Amount":-50.00,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.984418+00:00","UpdateAtUtc":"2026-12-22T19:03:36.984418+00:00"}
{"Id":87,"Title":"Compra 2","Type":2,"Amount":-120.00,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.99511+00:00","UpdateAtUtc":"2026-12-22T19:03:36.99511+00:00"}
{"Id":88,"Title":"Compra 3","Type":2,"Amount":-35.90,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.00486+00:00","UpdateAtUtc":"2026-12-22T19:03:37.00486+00:00"}
{"Id":89,"Title":"Cinema","Type":2,"Amount":-80.00,"PaidOrReceivedAt":null,"CategoryId":95,"UserId":"roteiro83-b-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.042399+00:00","UpdateAtUtc":"2026-12-22T19:03:37.042399+00:00"}
```

- OK: ANTES: a categoria 92 existe e pertence a A
- OK: ANTES: a categoria 92 tem 3 lançamento(s)
- OK: ANTES: a categoria 1000095 não existe

**Pedido de B (categoria inexistente):** `DELETE /v1/categories/1000095` - **status da resposta:** 400

**Corpo da resposta (bruto)**

```json
{"data":null,"message":"Categoria não encontrada","errors":null,"code":400}
```

- OK: categoria inexistente: status da resposta 400
- OK: categoria inexistente: campo code igual a 400
- OK: categoria inexistente: mensagem exatamente 'Categoria não encontrada' (sem a de bloqueio)
- OK: categoria inexistente: corpo só com os campos code, data, errors e message
- OK: categoria inexistente: campos data e errors nulos

**Pedido de B (categoria de A):** `DELETE /v1/categories/92` - **status da resposta:** 400

**Corpo da resposta (bruto)**

```json
{"data":null,"message":"Categoria não encontrada","errors":null,"code":400}
```

- OK: categoria de A: status da resposta 400
- OK: categoria de A: campo code igual a 400
- OK: categoria de A: mensagem exatamente 'Categoria não encontrada' (sem a de bloqueio)
- OK: categoria de A: corpo só com os campos code, data, errors e message
- OK: categoria de A: campos data e errors nulos

- OK: as duas respostas têm o mesmo status
- OK: as duas respostas têm o corpo bruto idêntico

**DEPOIS - tabela "Category" (todas de A e B)**

```json
{"Id":92,"Title":"Mercado","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.962952+00:00","UpdateAtUtc":"2026-12-22T19:03:36.962952+00:00"}
{"Id":93,"Title":"Reserva","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.013598+00:00","UpdateAtUtc":"2026-12-22T19:03:37.013598+00:00"}
{"Id":94,"Title":"Teste","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.022094+00:00","UpdateAtUtc":"2026-12-22T19:03:37.022094+00:00"}
{"Id":95,"Title":"Lazer","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-b-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.031322+00:00","UpdateAtUtc":"2026-12-22T19:03:37.031322+00:00"}
```

**DEPOIS - tabela "Transaction" (todos de A e B)**

```json
{"Id":86,"Title":"Compra 1","Type":2,"Amount":-50.00,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.984418+00:00","UpdateAtUtc":"2026-12-22T19:03:36.984418+00:00"}
{"Id":87,"Title":"Compra 2","Type":2,"Amount":-120.00,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.99511+00:00","UpdateAtUtc":"2026-12-22T19:03:36.99511+00:00"}
{"Id":88,"Title":"Compra 3","Type":2,"Amount":-35.90,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.00486+00:00","UpdateAtUtc":"2026-12-22T19:03:37.00486+00:00"}
{"Id":89,"Title":"Cinema","Type":2,"Amount":-80.00,"PaidOrReceivedAt":null,"CategoryId":95,"UserId":"roteiro83-b-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.042399+00:00","UpdateAtUtc":"2026-12-22T19:03:37.042399+00:00"}
```

- OK: categorias de A e B idênticas antes e depois (nenhuma sumiu)
- OK: lançamentos de A e B idênticos antes e depois

## Caso 5 - Outro usuário: categoria de A vazia (e resposta idêntica)

**ANTES - tabela "Category" (todas de A e B)**

```json
{"Id":92,"Title":"Mercado","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.962952+00:00","UpdateAtUtc":"2026-12-22T19:03:36.962952+00:00"}
{"Id":93,"Title":"Reserva","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.013598+00:00","UpdateAtUtc":"2026-12-22T19:03:37.013598+00:00"}
{"Id":94,"Title":"Teste","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.022094+00:00","UpdateAtUtc":"2026-12-22T19:03:37.022094+00:00"}
{"Id":95,"Title":"Lazer","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-b-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.031322+00:00","UpdateAtUtc":"2026-12-22T19:03:37.031322+00:00"}
```

**ANTES - tabela "Transaction" (todos de A e B)**

```json
{"Id":86,"Title":"Compra 1","Type":2,"Amount":-50.00,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.984418+00:00","UpdateAtUtc":"2026-12-22T19:03:36.984418+00:00"}
{"Id":87,"Title":"Compra 2","Type":2,"Amount":-120.00,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.99511+00:00","UpdateAtUtc":"2026-12-22T19:03:36.99511+00:00"}
{"Id":88,"Title":"Compra 3","Type":2,"Amount":-35.90,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.00486+00:00","UpdateAtUtc":"2026-12-22T19:03:37.00486+00:00"}
{"Id":89,"Title":"Cinema","Type":2,"Amount":-80.00,"PaidOrReceivedAt":null,"CategoryId":95,"UserId":"roteiro83-b-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.042399+00:00","UpdateAtUtc":"2026-12-22T19:03:37.042399+00:00"}
```

- OK: ANTES: a categoria 93 existe e pertence a A
- OK: ANTES: a categoria 93 tem 0 lançamento(s)
- OK: ANTES: a categoria 1000095 não existe

**Pedido de B (categoria inexistente):** `DELETE /v1/categories/1000095` - **status da resposta:** 400

**Corpo da resposta (bruto)**

```json
{"data":null,"message":"Categoria não encontrada","errors":null,"code":400}
```

- OK: categoria inexistente: status da resposta 400
- OK: categoria inexistente: campo code igual a 400
- OK: categoria inexistente: mensagem exatamente 'Categoria não encontrada' (sem a de bloqueio)
- OK: categoria inexistente: corpo só com os campos code, data, errors e message
- OK: categoria inexistente: campos data e errors nulos

**Pedido de B (categoria de A):** `DELETE /v1/categories/93` - **status da resposta:** 400

**Corpo da resposta (bruto)**

```json
{"data":null,"message":"Categoria não encontrada","errors":null,"code":400}
```

- OK: categoria de A: status da resposta 400
- OK: categoria de A: campo code igual a 400
- OK: categoria de A: mensagem exatamente 'Categoria não encontrada' (sem a de bloqueio)
- OK: categoria de A: corpo só com os campos code, data, errors e message
- OK: categoria de A: campos data e errors nulos

- OK: as duas respostas têm o mesmo status
- OK: as duas respostas têm o corpo bruto idêntico

**DEPOIS - tabela "Category" (todas de A e B)**

```json
{"Id":92,"Title":"Mercado","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.962952+00:00","UpdateAtUtc":"2026-12-22T19:03:36.962952+00:00"}
{"Id":93,"Title":"Reserva","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.013598+00:00","UpdateAtUtc":"2026-12-22T19:03:37.013598+00:00"}
{"Id":94,"Title":"Teste","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.022094+00:00","UpdateAtUtc":"2026-12-22T19:03:37.022094+00:00"}
{"Id":95,"Title":"Lazer","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-b-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.031322+00:00","UpdateAtUtc":"2026-12-22T19:03:37.031322+00:00"}
```

**DEPOIS - tabela "Transaction" (todos de A e B)**

```json
{"Id":86,"Title":"Compra 1","Type":2,"Amount":-50.00,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.984418+00:00","UpdateAtUtc":"2026-12-22T19:03:36.984418+00:00"}
{"Id":87,"Title":"Compra 2","Type":2,"Amount":-120.00,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.99511+00:00","UpdateAtUtc":"2026-12-22T19:03:36.99511+00:00"}
{"Id":88,"Title":"Compra 3","Type":2,"Amount":-35.90,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.00486+00:00","UpdateAtUtc":"2026-12-22T19:03:37.00486+00:00"}
{"Id":89,"Title":"Cinema","Type":2,"Amount":-80.00,"PaidOrReceivedAt":null,"CategoryId":95,"UserId":"roteiro83-b-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.042399+00:00","UpdateAtUtc":"2026-12-22T19:03:37.042399+00:00"}
```

- OK: categorias de A e B idênticas antes e depois (nenhuma sumiu)
- OK: lançamentos de A e B idênticos antes e depois

## Caso 6 - Dono exclui a própria categoria vazia

**ANTES - tabela "Category" (todas de A e B)**

```json
{"Id":92,"Title":"Mercado","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.962952+00:00","UpdateAtUtc":"2026-12-22T19:03:36.962952+00:00"}
{"Id":93,"Title":"Reserva","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.013598+00:00","UpdateAtUtc":"2026-12-22T19:03:37.013598+00:00"}
{"Id":94,"Title":"Teste","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.022094+00:00","UpdateAtUtc":"2026-12-22T19:03:37.022094+00:00"}
{"Id":95,"Title":"Lazer","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-b-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.031322+00:00","UpdateAtUtc":"2026-12-22T19:03:37.031322+00:00"}
```

**ANTES - tabela "Transaction" (todos de A e B)**

```json
{"Id":86,"Title":"Compra 1","Type":2,"Amount":-50.00,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.984418+00:00","UpdateAtUtc":"2026-12-22T19:03:36.984418+00:00"}
{"Id":87,"Title":"Compra 2","Type":2,"Amount":-120.00,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.99511+00:00","UpdateAtUtc":"2026-12-22T19:03:36.99511+00:00"}
{"Id":88,"Title":"Compra 3","Type":2,"Amount":-35.90,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.00486+00:00","UpdateAtUtc":"2026-12-22T19:03:37.00486+00:00"}
{"Id":89,"Title":"Cinema","Type":2,"Amount":-80.00,"PaidOrReceivedAt":null,"CategoryId":95,"UserId":"roteiro83-b-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.042399+00:00","UpdateAtUtc":"2026-12-22T19:03:37.042399+00:00"}
```

- OK: ANTES: "Teste" existe e tem 0 lançamentos

**Pedido de A:** `DELETE /v1/categories/94` - **status da resposta:** 200

**Corpo da resposta (bruto)**

```json
{"data":{"id":94,"title":"Teste","description":"Criada pelo roteiro 8.3","userId":"roteiro83-a-***@teste.local","createdAtUtc":"2026-12-22T19:03:37.022094Z","updateAtUtc":"2026-12-22T19:03:37.022094Z","transactions":[]},"message":"Categoria removida com sucesso","errors":null,"code":200}
```

**DEPOIS - tabela "Category" (todas de A e B)**

```json
{"Id":92,"Title":"Mercado","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.962952+00:00","UpdateAtUtc":"2026-12-22T19:03:36.962952+00:00"}
{"Id":93,"Title":"Reserva","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.013598+00:00","UpdateAtUtc":"2026-12-22T19:03:37.013598+00:00"}
{"Id":95,"Title":"Lazer","Description":"Criada pelo roteiro 8.3","UserId":"roteiro83-b-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.031322+00:00","UpdateAtUtc":"2026-12-22T19:03:37.031322+00:00"}
```

**DEPOIS - tabela "Transaction" (todos de A e B)**

```json
{"Id":86,"Title":"Compra 1","Type":2,"Amount":-50.00,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.984418+00:00","UpdateAtUtc":"2026-12-22T19:03:36.984418+00:00"}
{"Id":87,"Title":"Compra 2","Type":2,"Amount":-120.00,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:36.99511+00:00","UpdateAtUtc":"2026-12-22T19:03:36.99511+00:00"}
{"Id":88,"Title":"Compra 3","Type":2,"Amount":-35.90,"PaidOrReceivedAt":null,"CategoryId":92,"UserId":"roteiro83-a-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.00486+00:00","UpdateAtUtc":"2026-12-22T19:03:37.00486+00:00"}
{"Id":89,"Title":"Cinema","Type":2,"Amount":-80.00,"PaidOrReceivedAt":null,"CategoryId":95,"UserId":"roteiro83-b-***@teste.local","CreatedAtUtc":"2026-12-22T19:03:37.042399+00:00","UpdateAtUtc":"2026-12-22T19:03:37.042399+00:00"}
```

- OK: status da resposta 200
- OK: campo code igual a 200 e mensagem 'Categoria removida com sucesso'
- OK: DEPOIS: "Teste" não existe mais
- OK: DEPOIS: as outras categorias estão idênticas
- OK: DEPOIS: todos os lançamentos estão idênticos

## Resumo final

- Verificações executadas: 59
- Falhas: 0
- Resultado: OK
