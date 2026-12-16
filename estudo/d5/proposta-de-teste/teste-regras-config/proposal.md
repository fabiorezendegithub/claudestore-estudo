# Proposal

## Why

A consulta de lançamentos por período filtra pela data de cadastro, e não pela data de pagamento ou recebimento (`PaidOrReceivedAt`). Um lançamento pode aparecer num mês diferente daquele em que o dinheiro entrou ou saiu.

Origem: demanda informada pelo usuário no teste do módulo D5. Não há item no Azure DevOps.

## What Changes

- **BREAKING**: o filtro por período passa a usar a data de pagamento ou recebimento no lugar da data de cadastro.

## Capabilities

### New Capabilities
- `lancamentos-por-periodo`: consulta dos lançamentos de um usuário num período.

### Modified Capabilities

Nenhuma (`openspec/specs/` está vazio).

## Impact

Consulta por período na API (`TransactionHandler.GetByPeriodAsync`) e, por consequência, a lista de lançamentos na interface Web. Sem migration prevista.

## Out of Scope

- Relatórios e views que já usam `PaidOrReceivedAt` (`ReportHandler`).
- Criação e edição de lançamentos.
- Correção das mensagens de erro que hoje incluem o texto da exceção.

## Pontos em aberto (PO)

1. "Relatório de lançamentos por período" é a lista de lançamentos por período? Esta proposta assume que sim, por ser a única consulta por período que ainda filtra pela data de cadastro.
2. Lançamento sem data de pagamento ou recebimento: fica fora, ou aparece de outra forma?
3. A ordenação continua pela data de cadastro ou muda?
4. Fuso horário usado para definir os limites do período.
5. Base legal (LGPD) para o tratamento dos lançamentos.
6. `docs/vocabulario.md` não define "data de pagamento ou recebimento", "período", "consulta" nem "data de cadastro", usados nas linhas "Regra:" da spec.
