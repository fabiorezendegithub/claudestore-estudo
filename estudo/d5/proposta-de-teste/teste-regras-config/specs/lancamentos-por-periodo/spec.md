# Spec Delta

## Purpose

Permite que o usuário consulte os próprios lançamentos cujo pagamento ou recebimento ocorreu num período.

## ADDED Requirements

### Requirement: Filtro pela data de pagamento ou recebimento
O sistema SHALL selecionar os lançamentos de um período pela data de pagamento ou recebimento, com o primeiro e o último dia incluídos, e MUST NOT usar a data de cadastro nessa seleção. Lançamento sem essa data: ponto em aberto (proposal.md, ponto 2). Dado pessoal: lançamentos; base legal (LGPD) ainda não definida (ponto em aberto).

Regra: É proibido que a consulta de um período apresente um lançamento cuja data de pagamento ou recebimento esteja fora desse período.

#### Scenario: Pago dentro do período e cadastrado fora
- **WHEN** o usuário consulta março e tem um lançamento pago em março e cadastrado em abril
- **THEN** o lançamento é apresentado

#### Scenario: Cadastrado dentro do período e pago fora
- **WHEN** o usuário consulta março e tem um lançamento cadastrado em março e pago em abril
- **THEN** o lançamento não é apresentado

#### Scenario: Pago no último dia do período
- **WHEN** o lançamento tem data de pagamento às 23:59 do último dia do período (fuso: ponto em aberto, proposal.md, ponto 4)
- **THEN** o lançamento é apresentado

### Requirement: Consulta restrita ao dono
O sistema SHALL apresentar somente os lançamentos do usuário autenticado, com essa restrição validada no servidor. Dado pessoal: lançamentos; base legal (LGPD) ainda não definida (ponto em aberto).

Regra: É proibido que um usuário consulte um lançamento de que não é dono.

#### Scenario: Lançamento de outro usuário no mesmo período
- **WHEN** o usuário consulta um período em que outro usuário tem um lançamento pago
- **THEN** o lançamento do outro usuário não é apresentado
