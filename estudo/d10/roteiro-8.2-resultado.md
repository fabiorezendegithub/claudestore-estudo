# Roteiro 8.2 - exclusão de categoria sem lançamentos e preservação

- Início: 2026-12-22 18:59:20 UTC (2026-12-22 15:59:20 -03:00 local)
- API: http://localhost:5500; contêineres: claudestore-api e claudestore-postgres
- Script: `estudo/d10/roteiro-8.2-exclusao.ps1`

## Caso 1 - Categoria vazia é excluída

Usuário de teste: roteiro82-***@teste.local (senha e cookie não são gravados)

- OK: lançamento 'Cinema' gravado na categoria 86 com valor -80 (saque)

**ANTES - tabela "Category" (todas do usuário)**

```json
{"Id":86,"Title":"Lazer","Description":"Criada pelo roteiro 8.2","UserId":"roteiro82-***@teste.local","CreatedAtUtc":"2026-12-22T18:59:20.596955+00:00","UpdateAtUtc":"2026-12-22T18:59:20.596955+00:00"}
{"Id":87,"Title":"Teste","Description":"Criada pelo roteiro 8.2","UserId":"roteiro82-***@teste.local","CreatedAtUtc":"2026-12-22T18:59:20.629772+00:00","UpdateAtUtc":"2026-12-22T18:59:20.629772+00:00"}
```

**ANTES - tabela "Transaction" (todos do usuário)**

```json
{"Id":79,"Title":"Cinema","Type":2,"Amount":-80.00,"PaidOrReceivedAt":null,"CategoryId":86,"UserId":"roteiro82-***@teste.local","CreatedAtUtc":"2026-12-22T18:59:20.619194+00:00","UpdateAtUtc":"2026-12-22T18:59:20.619194+00:00"}
```

- OK: ANTES: 'Teste' existe
- OK: ANTES: 'Teste' tem 0 lançamentos
- OK: ANTES: 1 outra(s) categoria(s) do usuário
- OK: ANTES: 1 lançamento(s) em outras categorias

**Pedido:** `DELETE /v1/categories/87` - **status da resposta:** 200

**Corpo da resposta (bruto)**

```json
{"data":{"id":87,"title":"Teste","description":"Criada pelo roteiro 8.2","userId":"roteiro82-***@teste.local","createdAtUtc":"2026-12-22T18:59:20.629772Z","updateAtUtc":"2026-12-22T18:59:20.629772Z","transactions":[]},"message":"Categoria removida com sucesso","errors":null,"code":200}
```

**DEPOIS - tabela "Category" (todas do usuário)**

```json
{"Id":86,"Title":"Lazer","Description":"Criada pelo roteiro 8.2","UserId":"roteiro82-***@teste.local","CreatedAtUtc":"2026-12-22T18:59:20.596955+00:00","UpdateAtUtc":"2026-12-22T18:59:20.596955+00:00"}
```

**DEPOIS - tabela "Transaction" (todos do usuário)**

```json
{"Id":79,"Title":"Cinema","Type":2,"Amount":-80.00,"PaidOrReceivedAt":null,"CategoryId":86,"UserId":"roteiro82-***@teste.local","CreatedAtUtc":"2026-12-22T18:59:20.619194+00:00","UpdateAtUtc":"2026-12-22T18:59:20.619194+00:00"}
```

Mensagem decodificada: "Categoria removida com sucesso"

- OK: status da resposta 200
- OK: campo code igual a 200
- OK: mensagem exatamente 'Categoria removida com sucesso' (sem bloqueio)
- OK: corpo só com os campos code, data, errors e message
- OK: campo data traz a categoria excluída (id e título)
- OK: campo errors nulo
- OK: corpo sem texto de exceção, pilha ou mensagem do banco
- OK: DEPOIS: 'Teste' não existe mais
- OK: DEPOIS: as outras categorias estão idênticas
- OK: DEPOIS: todos os lançamentos estão idênticos (mesma categoria e mesmos valores)
- OK: 'Teste' não aparece na lista do usuário (GET /v1/categories)
- OK: as outras categorias continuam na lista

## Caso 2 - Exclusão concluída não afeta lançamentos de outra categoria

A spec não fixa os valores dos 2 lançamentos de "Mercado"; usados saques de 50,00 e 120,00 (gravados negativos).

Usuário de teste: roteiro82-***@teste.local (senha e cookie não são gravados)

- OK: lançamento 'Compra 1' gravado na categoria 88 com valor -50 (saque)
- OK: lançamento 'Compra 2' gravado na categoria 88 com valor -120 (saque)

**ANTES - tabela "Category" (todas do usuário)**

```json
{"Id":88,"Title":"Mercado","Description":"Criada pelo roteiro 8.2","UserId":"roteiro82-***@teste.local","CreatedAtUtc":"2026-12-22T18:59:21.658318+00:00","UpdateAtUtc":"2026-12-22T18:59:21.658318+00:00"}
{"Id":89,"Title":"Teste","Description":"Criada pelo roteiro 8.2","UserId":"roteiro82-***@teste.local","CreatedAtUtc":"2026-12-22T18:59:21.688054+00:00","UpdateAtUtc":"2026-12-22T18:59:21.688054+00:00"}
```

**ANTES - tabela "Transaction" (todos do usuário)**

```json
{"Id":80,"Title":"Compra 1","Type":2,"Amount":-50.00,"PaidOrReceivedAt":null,"CategoryId":88,"UserId":"roteiro82-***@teste.local","CreatedAtUtc":"2026-12-22T18:59:21.67087+00:00","UpdateAtUtc":"2026-12-22T18:59:21.67087+00:00"}
{"Id":81,"Title":"Compra 2","Type":2,"Amount":-120.00,"PaidOrReceivedAt":null,"CategoryId":88,"UserId":"roteiro82-***@teste.local","CreatedAtUtc":"2026-12-22T18:59:21.679989+00:00","UpdateAtUtc":"2026-12-22T18:59:21.679989+00:00"}
```

- OK: ANTES: 'Teste' existe
- OK: ANTES: 'Teste' tem 0 lançamentos
- OK: ANTES: 1 outra(s) categoria(s) do usuário
- OK: ANTES: 2 lançamento(s) em outras categorias

**Pedido:** `DELETE /v1/categories/89` - **status da resposta:** 200

**Corpo da resposta (bruto)**

```json
{"data":{"id":89,"title":"Teste","description":"Criada pelo roteiro 8.2","userId":"roteiro82-***@teste.local","createdAtUtc":"2026-12-22T18:59:21.688054Z","updateAtUtc":"2026-12-22T18:59:21.688054Z","transactions":[]},"message":"Categoria removida com sucesso","errors":null,"code":200}
```

**DEPOIS - tabela "Category" (todas do usuário)**

```json
{"Id":88,"Title":"Mercado","Description":"Criada pelo roteiro 8.2","UserId":"roteiro82-***@teste.local","CreatedAtUtc":"2026-12-22T18:59:21.658318+00:00","UpdateAtUtc":"2026-12-22T18:59:21.658318+00:00"}
```

**DEPOIS - tabela "Transaction" (todos do usuário)**

```json
{"Id":80,"Title":"Compra 1","Type":2,"Amount":-50.00,"PaidOrReceivedAt":null,"CategoryId":88,"UserId":"roteiro82-***@teste.local","CreatedAtUtc":"2026-12-22T18:59:21.67087+00:00","UpdateAtUtc":"2026-12-22T18:59:21.67087+00:00"}
{"Id":81,"Title":"Compra 2","Type":2,"Amount":-120.00,"PaidOrReceivedAt":null,"CategoryId":88,"UserId":"roteiro82-***@teste.local","CreatedAtUtc":"2026-12-22T18:59:21.679989+00:00","UpdateAtUtc":"2026-12-22T18:59:21.679989+00:00"}
```

Mensagem decodificada: "Categoria removida com sucesso"

- OK: status da resposta 200
- OK: campo code igual a 200
- OK: mensagem exatamente 'Categoria removida com sucesso' (sem bloqueio)
- OK: corpo só com os campos code, data, errors e message
- OK: campo data traz a categoria excluída (id e título)
- OK: campo errors nulo
- OK: corpo sem texto de exceção, pilha ou mensagem do banco
- OK: DEPOIS: 'Teste' não existe mais
- OK: DEPOIS: as outras categorias estão idênticas
- OK: DEPOIS: todos os lançamentos estão idênticos (mesma categoria e mesmos valores)
- OK: 'Teste' não aparece na lista do usuário (GET /v1/categories)
- OK: as outras categorias continuam na lista

## Caso 3 - Categoria esvaziada passa a poder ser excluída

A spec não fixa os valores dos 3 lançamentos de "Mercado"; usados saques de 50,00, 120,00 e 35,90 (gravados negativos).

Usuário de teste: roteiro82-***@teste.local (senha e cookie não são gravados)

**ANTES DE EXCLUIR OS LANÇAMENTOS - tabela "Category" (todas do usuário)**

```json
{"Id":90,"Title":"Lazer","Description":"Criada pelo roteiro 8.2","UserId":"roteiro82-***@teste.local","CreatedAtUtc":"2026-12-22T18:59:22.679449+00:00","UpdateAtUtc":"2026-12-22T18:59:22.679449+00:00"}
{"Id":91,"Title":"Mercado","Description":"Criada pelo roteiro 8.2","UserId":"roteiro82-***@teste.local","CreatedAtUtc":"2026-12-22T18:59:22.696262+00:00","UpdateAtUtc":"2026-12-22T18:59:22.696262+00:00"}
```

**ANTES DE EXCLUIR OS LANÇAMENTOS - tabela "Transaction" (todos do usuário)**

```json
{"Id":82,"Title":"Cinema","Type":2,"Amount":-80.00,"PaidOrReceivedAt":null,"CategoryId":90,"UserId":"roteiro82-***@teste.local","CreatedAtUtc":"2026-12-22T18:59:22.68838+00:00","UpdateAtUtc":"2026-12-22T18:59:22.68838+00:00"}
{"Id":83,"Title":"Compra 1","Type":2,"Amount":-50.00,"PaidOrReceivedAt":null,"CategoryId":91,"UserId":"roteiro82-***@teste.local","CreatedAtUtc":"2026-12-22T18:59:22.717073+00:00","UpdateAtUtc":"2026-12-22T18:59:22.717073+00:00"}
{"Id":84,"Title":"Compra 2","Type":2,"Amount":-120.00,"PaidOrReceivedAt":null,"CategoryId":91,"UserId":"roteiro82-***@teste.local","CreatedAtUtc":"2026-12-22T18:59:22.727116+00:00","UpdateAtUtc":"2026-12-22T18:59:22.727116+00:00"}
{"Id":85,"Title":"Compra 3","Type":2,"Amount":-35.90,"PaidOrReceivedAt":null,"CategoryId":91,"UserId":"roteiro82-***@teste.local","CreatedAtUtc":"2026-12-22T18:59:22.735992+00:00","UpdateAtUtc":"2026-12-22T18:59:22.735992+00:00"}
```

- OK: lançamento 'Cinema' gravado na categoria 90 com valor -80 (saque)
- OK: lançamento 'Compra 1' gravado na categoria 91 com valor -50 (saque)
- OK: lançamento 'Compra 2' gravado na categoria 91 com valor -120 (saque)
- OK: lançamento 'Compra 3' gravado na categoria 91 com valor -35.9 (saque)
- OK: 'Mercado' tem exatamente 3 lançamentos

**Pedido:** `DELETE /v1/transactions/83` - **status da resposta:** 200

**Pedido:** `DELETE /v1/transactions/84` - **status da resposta:** 200

**Pedido:** `DELETE /v1/transactions/85` - **status da resposta:** 200

- OK: o lançamento de Lazer ficou idêntico depois de excluir os 3 de Mercado

**ANTES - tabela "Category" (todas do usuário)**

```json
{"Id":90,"Title":"Lazer","Description":"Criada pelo roteiro 8.2","UserId":"roteiro82-***@teste.local","CreatedAtUtc":"2026-12-22T18:59:22.679449+00:00","UpdateAtUtc":"2026-12-22T18:59:22.679449+00:00"}
{"Id":91,"Title":"Mercado","Description":"Criada pelo roteiro 8.2","UserId":"roteiro82-***@teste.local","CreatedAtUtc":"2026-12-22T18:59:22.696262+00:00","UpdateAtUtc":"2026-12-22T18:59:22.696262+00:00"}
```

**ANTES - tabela "Transaction" (todos do usuário)**

```json
{"Id":82,"Title":"Cinema","Type":2,"Amount":-80.00,"PaidOrReceivedAt":null,"CategoryId":90,"UserId":"roteiro82-***@teste.local","CreatedAtUtc":"2026-12-22T18:59:22.68838+00:00","UpdateAtUtc":"2026-12-22T18:59:22.68838+00:00"}
```

- OK: ANTES: 'Mercado' existe
- OK: ANTES: 'Mercado' tem 0 lançamentos
- OK: ANTES: 1 outra(s) categoria(s) do usuário
- OK: ANTES: 1 lançamento(s) em outras categorias

**Pedido:** `DELETE /v1/categories/91` - **status da resposta:** 200

**Corpo da resposta (bruto)**

```json
{"data":{"id":91,"title":"Mercado","description":"Criada pelo roteiro 8.2","userId":"roteiro82-***@teste.local","createdAtUtc":"2026-12-22T18:59:22.696262Z","updateAtUtc":"2026-12-22T18:59:22.696262Z","transactions":[]},"message":"Categoria removida com sucesso","errors":null,"code":200}
```

**DEPOIS - tabela "Category" (todas do usuário)**

```json
{"Id":90,"Title":"Lazer","Description":"Criada pelo roteiro 8.2","UserId":"roteiro82-***@teste.local","CreatedAtUtc":"2026-12-22T18:59:22.679449+00:00","UpdateAtUtc":"2026-12-22T18:59:22.679449+00:00"}
```

**DEPOIS - tabela "Transaction" (todos do usuário)**

```json
{"Id":82,"Title":"Cinema","Type":2,"Amount":-80.00,"PaidOrReceivedAt":null,"CategoryId":90,"UserId":"roteiro82-***@teste.local","CreatedAtUtc":"2026-12-22T18:59:22.68838+00:00","UpdateAtUtc":"2026-12-22T18:59:22.68838+00:00"}
```

Mensagem decodificada: "Categoria removida com sucesso"

- OK: status da resposta 200
- OK: campo code igual a 200
- OK: mensagem exatamente 'Categoria removida com sucesso' (sem bloqueio)
- OK: corpo só com os campos code, data, errors e message
- OK: campo data traz a categoria excluída (id e título)
- OK: campo errors nulo
- OK: corpo sem texto de exceção, pilha ou mensagem do banco
- OK: DEPOIS: 'Mercado' não existe mais
- OK: DEPOIS: as outras categorias estão idênticas
- OK: DEPOIS: todos os lançamentos estão idênticos (mesma categoria e mesmos valores)
- OK: 'Mercado' não aparece na lista do usuário (GET /v1/categories)
- OK: as outras categorias continuam na lista

## Resumo final

- Verificações executadas: 57
- Falhas: 0
- Resultado: OK
