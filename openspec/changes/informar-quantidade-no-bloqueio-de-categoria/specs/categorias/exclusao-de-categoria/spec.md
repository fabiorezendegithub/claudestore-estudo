# Spec Delta

## MODIFIED Requirements

### Requirement: Mensagem de bloqueio com motivo e orientação
O sistema SHALL informar ao usuário, em cada bloqueio, a mensagem de bloqueio, que, salvo na quantidade não confirmada, é: "Não é possível excluir a categoria {nome}: ela possui {n} lançamentos. Exclua ou mova os lançamentos antes." ou, com 1 lançamento, "Não é possível excluir a categoria {nome}: ela possui 1 lançamento. Exclua ou mova o lançamento antes."
Regra: É obrigatório que cada bloqueio informe a mensagem de bloqueio ao usuário que faz o pedido de exclusão.

#### Scenario: Bloqueio informa a mensagem de bloqueio
- **WHEN** o usuário A faz o pedido de exclusão da categoria "Mercado", que possui 3 lançamentos
- **THEN** o usuário A é informado com a mensagem "Não é possível excluir a categoria Mercado: ela possui 3 lançamentos. Exclua ou mova os lançamentos antes."

#### Scenario: Bloqueio não mostra a mensagem genérica de falha
- **WHEN** o usuário A faz o pedido de exclusão da categoria "Mercado", que possui 3 lançamentos
- **THEN** o usuário A não é informado com "Não foi possível excluir a categoria Mercado. Tente novamente em instantes."

#### Scenario: Exclusão concluída não mostra a mensagem de bloqueio
- **WHEN** o usuário A faz o pedido de exclusão da categoria "Teste", que possui 0 lançamentos
- **THEN** o usuário A não recebe a mensagem de bloqueio

#### Scenario: Um lançamento é informado no singular
- **WHEN** o usuário A faz o pedido de exclusão da categoria "Salário", que possui exatamente 1 lançamento
- **THEN** o usuário A é informado com a mensagem "Não é possível excluir a categoria Salário: ela possui 1 lançamento. Exclua ou mova o lançamento antes."

#### Scenario: Dois lançamentos são informados no plural
- **WHEN** o usuário A faz o pedido de exclusão da categoria "Lazer", que possui exatamente 2 lançamentos
- **THEN** o usuário A é informado com a mensagem "Não é possível excluir a categoria Lazer: ela possui 2 lançamentos. Exclua ou mova os lançamentos antes."

#### Scenario: Quantidade não inclui lançamentos de outra categoria nem de outro usuário
- **WHEN** o usuário A faz o pedido de exclusão da categoria "Mercado", que é dele e possui 3 lançamentos, a categoria "Lazer" dele possui 2 lançamentos e a usuária B é dona de outra categoria "Mercado", com 5 lançamentos
- **THEN** a mensagem de bloqueio informa ao usuário A "ela possui 3 lançamentos", e não 5, 8 nem 10

#### Scenario: Novo pedido informa a quantidade atualizada
- **WHEN** o pedido de exclusão da categoria "Mercado" recebeu bloqueio com "ela possui 3 lançamentos", o usuário A registra mais 1 lançamento em "Mercado" e faz um novo pedido de exclusão
- **THEN** a mensagem de bloqueio do novo pedido informa "ela possui 4 lançamentos"

#### Scenario: Lançamento registrado durante a exclusão entra na quantidade
- **WHEN** o usuário A faz o pedido de exclusão da categoria "Teste", que possui 0 lançamentos, registra um lançamento de 20,00 em "Teste" antes da resposta, o lançamento continua em "Teste" e o pedido recebe bloqueio
- **THEN** o usuário A é informado com a mensagem "Não é possível excluir a categoria Teste: ela possui 1 lançamento. Exclua ou mova o lançamento antes."

### Requirement: Resposta da exclusão sem detalhe técnico
O sistema SHALL devolver cada resposta a um pedido de exclusão sem detalhe técnico de falha, como texto de exceção, rastreamento de pilha ou mensagem do banco de dados, em qualquer resultado.
Regra: É proibido que uma resposta a um pedido de exclusão contenha detalhe técnico de falha.

#### Scenario: Falha inesperada sem detalhe técnico na resposta
- **WHEN** o usuário A faz o pedido de exclusão da categoria 5 e o banco de dados falha com o texto "Connection refused"
- **THEN** nenhum campo da resposta contém "Connection refused" nem qualquer outro trecho do texto da exceção

#### Scenario: Bloqueio traz somente a mensagem de bloqueio
- **WHEN** o usuário A faz o pedido de exclusão da categoria "Mercado", que possui 3 lançamentos
- **THEN** a mensagem da resposta é exatamente "Não é possível excluir a categoria Mercado: ela possui 3 lançamentos. Exclua ou mova os lançamentos antes." e nenhum campo da resposta contém texto de exceção

## ADDED Requirements

### Requirement: Mensagem de bloqueio sem quantidade confirmada
O sistema SHALL informar ao usuário, no bloqueio com quantidade não confirmada, a mensagem de bloqueio sem número: "Não é possível excluir a categoria {nome}: ela possui lançamentos. Exclua ou mova os lançamentos antes."
Regra: É obrigatório que cada mensagem de bloqueio informe a quantidade de lançamentos, salvo na quantidade não confirmada.
Regra: É proibido que uma mensagem de bloqueio informe uma quantidade de lançamentos menor que 1.

#### Scenario: Lançamento que sai da categoria antes da contagem
- **WHEN** o usuário A faz o pedido de exclusão da categoria "Teste", que possui 0 lançamentos, o pedido recebe bloqueio por um lançamento registrado durante o pedido, e esse lançamento é movido para "Lazer" antes de ser contado
- **THEN** a resposta tem status da resposta 409 e a mensagem é exatamente "Não é possível excluir a categoria Teste: ela possui lançamentos. Exclua ou mova os lançamentos antes.", sem "0 lançamentos"

#### Scenario: Falha ao contar depois do bloqueio
- **WHEN** o usuário A faz o pedido de exclusão da categoria "Teste", o pedido recebe bloqueio por um lançamento registrado durante o pedido, e o banco de dados falha com o texto "Connection refused" ao contar os lançamentos
- **THEN** a resposta tem status da resposta 409, a mensagem é exatamente "Não é possível excluir a categoria Teste: ela possui lançamentos. Exclua ou mova os lançamentos antes.", nenhum campo da resposta contém "Connection refused" e nenhum registro de falha é gerado

#### Scenario: Quantidade confirmada não usa a mensagem sem número
- **WHEN** o usuário A faz o pedido de exclusão da categoria "Mercado", que possui 3 lançamentos
- **THEN** o usuário A não é informado com "Não é possível excluir a categoria Mercado: ela possui lançamentos. Exclua ou mova os lançamentos antes."
