# Design

## Context

`GetByPeriodAsync` filtra e ordena por `CreatedAtUtc`. `PaidOrReceivedAt` aceita valor nulo. A lista de lançamentos da Web consome essa consulta. Motivação em proposal.md.

## Goals / Non-Goals

**Goals:**
- Trocar o campo usado no filtro por período, mantendo o filtro por `UserId`.

**Non-Goals:**
- Alterar o contrato do endpoint, o banco de dados ou os relatórios.

## Decisions

- Alterar o filtro na consulta existente, sem endpoint novo. Alternativa descartada: um parâmetro para escolher o campo de data, que a demanda não pede.

## Estratégia de testes

| Nível | O que cobre |
|---|---|
| Unidade | Cálculo dos limites do período |
| Integração | Filtro por data, limites e dono, com PostgreSQL |
| Interface (Playwright) | Lista de lançamentos do mês |

Trechos legados sem testes: `TransactionHandler.GetByPeriodAsync`, `GetTransactionsByPeriodEndpoint` e a página `ListTransactions`. O único teste existente é o de `DateTimeExtensions.GetLastDay`. O projeto não tem Playwright nem testes de integração.

## Risks / Trade-offs

- Lançamentos sem data de pagamento deixam de aparecer na lista se o filtro simplesmente trocar de campo → decidir o ponto em aberto 2 antes de implementar.
- A consulta devolve o texto da exceção na mensagem de erro, contra o contexto do projeto → fora do escopo; tratar em outra mudança.
- Os pontos em aberto 1 a 4 da proposta podem mudar specs e tarefas → confirmar com o PO antes do apply.
