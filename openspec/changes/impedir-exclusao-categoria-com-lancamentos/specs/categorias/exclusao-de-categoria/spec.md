# Spec Delta

## Purpose

Define quando uma categoria pode ser excluída pelo seu dono, o que o usuário é informado em cada resultado da exclusão e a garantia de que excluir uma categoria nunca exclui um lançamento.

## ADDED Requirements

### Requirement: Bloqueio da exclusão de categoria com lançamentos
O sistema SHALL recusar a exclusão de uma categoria que possui ao menos um lançamento, de qualquer data e de qualquer tipo, mantendo a categoria.
Regra: É proibido que uma categoria seja excluída se ela possuir ao menos um lançamento.

#### Scenario: Categoria com exatamente um lançamento antigo é bloqueada
- **WHEN** o usuário A confirma a exclusão da categoria "Salário", que é dele e possui exatamente 1 lançamento, de março de 2023
- **THEN** a categoria "Salário" não é excluída e continua na lista de categorias do usuário A

#### Scenario: Categoria com zero lançamentos não é bloqueada
- **WHEN** o usuário A confirma a exclusão da categoria "Teste", que é dele e possui 0 lançamentos
- **THEN** a exclusão não é recusada por posse de lançamento

#### Scenario: Lançamento ainda sem data de pagamento também bloqueia
- **WHEN** o usuário A confirma a exclusão da categoria "Lazer", que é dele e possui 1 lançamento de saque de 80,00 sem data de pagamento
- **THEN** a categoria "Lazer" não é excluída

### Requirement: Exclusão de categoria sem lançamentos
O sistema SHALL excluir a categoria do usuário que não possui nenhum lançamento, depois que o usuário confirma a exclusão, sem pedir confirmação adicional.
Regra: É permitido que uma categoria seja excluída somente se ela não possuir nenhum lançamento.

#### Scenario: Categoria vazia é excluída após a confirmação
- **WHEN** o usuário A confirma a exclusão da categoria "Teste", que é dele e possui 0 lançamentos
- **THEN** a categoria "Teste" é excluída e deixa de aparecer na lista de categorias do usuário A

#### Scenario: Categoria esvaziada passa a poder ser excluída
- **WHEN** o usuário A exclui os 3 lançamentos da categoria "Mercado" e depois confirma a exclusão de "Mercado"
- **THEN** a categoria "Mercado" é excluída

#### Scenario: Categoria com lançamento não é excluída
- **WHEN** o usuário A confirma a exclusão da categoria "Mercado", que possui 3 lançamentos
- **THEN** a categoria "Mercado" continua existindo

### Requirement: Mensagem de bloqueio com motivo e orientação
O sistema SHALL informar ao usuário, quando a exclusão é recusada por posse de lançamento, a mensagem "Não é possível excluir a categoria {nome}: ela possui lançamentos. Exclua ou mova os lançamentos antes.", com o nome da categoria.
Regra: É obrigatório que toda recusa de exclusão por posse de lançamento informe ao usuário o nome da categoria, o motivo e a orientação de excluir ou mover os lançamentos.

#### Scenario: Bloqueio informa motivo e orientação
- **WHEN** o usuário A confirma a exclusão da categoria "Mercado", que possui 3 lançamentos
- **THEN** o usuário A é informado com a mensagem "Não é possível excluir a categoria Mercado: ela possui lançamentos. Exclua ou mova os lançamentos antes."

#### Scenario: Exclusão concluída não mostra a mensagem de bloqueio
- **WHEN** o usuário A confirma a exclusão da categoria "Teste", que possui 0 lançamentos
- **THEN** o usuário A não recebe a mensagem de bloqueio

### Requirement: Preservação dos lançamentos na exclusão de categoria
O sistema SHALL manter todos os lançamentos existentes, sem exclusão e sem alteração, em qualquer pedido de exclusão de categoria, inclusive quando um lançamento é registrado na categoria enquanto a exclusão está em andamento.
Regra: É impossível que a exclusão de uma categoria exclua algum lançamento.

#### Scenario: Bloqueio preserva os lançamentos
- **WHEN** o usuário A confirma a exclusão da categoria "Mercado", que possui 3 lançamentos de 50,00, 120,00 e 35,90
- **THEN** os 3 lançamentos continuam existindo, na categoria "Mercado", com os mesmos valores

#### Scenario: Lançamento registrado durante a exclusão não é excluído
- **WHEN** o usuário A confirma a exclusão da categoria "Teste", que possui 0 lançamentos, e, enquanto a exclusão está em andamento, registra em outra aba um lançamento de 20,00 na categoria "Teste"
- **THEN** nenhum lançamento é excluído: ou a exclusão é recusada com a mensagem de bloqueio e o lançamento de 20,00 continua em "Teste", ou a exclusão termina antes e o registro do lançamento é recusado com "Categoria não encontrada"

### Requirement: Somente o dono exclui a categoria
O sistema SHALL permitir a exclusão de uma categoria apenas ao seu dono, e SHALL responder "Categoria não encontrada" quando a categoria não existe ou pertence a outro usuário, com ou sem lançamentos, sem revelar a existência dela.
Regra: É permitido que uma categoria seja excluída somente se o usuário que pede a exclusão for o dono da categoria.

#### Scenario: Dono exclui a própria categoria vazia
- **WHEN** o usuário A confirma a exclusão da categoria 5, "Teste", que é dele e possui 0 lançamentos
- **THEN** a categoria 5 é excluída

#### Scenario: Outro usuário tenta excluir categoria com lançamentos
- **WHEN** a usuária B pede a exclusão da categoria 7, que pertence ao usuário A e possui 3 lançamentos
- **THEN** a categoria 7 e os 3 lançamentos continuam existindo e a usuária B é informada com "Categoria não encontrada", sem a mensagem de bloqueio

#### Scenario: Respostas idênticas para categoria inexistente e de outro usuário
- **WHEN** a usuária B pede a exclusão da categoria 999, que não existe, e depois da categoria 7, que pertence ao usuário A
- **THEN** as duas respostas são idênticas, com a mensagem "Categoria não encontrada"

### Requirement: Anúncio de exclusão somente quando ela ocorreu
O sistema SHALL informar ao usuário que a categoria foi excluída, e retirá-la da lista de categorias, somente quando a exclusão foi concluída; em bloqueio, categoria não encontrada, falha ou sessão expirada, a categoria continua na lista e nenhuma exclusão é anunciada.
Regra: É proibido que o usuário seja informado da exclusão de uma categoria que não foi excluída.

#### Scenario: Exclusão concluída é anunciada
- **WHEN** o usuário A confirma a exclusão da categoria "Teste", que possui 0 lançamentos, e a exclusão é concluída
- **THEN** o usuário A é informado de que a categoria "Teste" foi excluída e ela sai da lista

#### Scenario: Bloqueio não é anunciado como exclusão
- **WHEN** o usuário A confirma a exclusão da categoria "Mercado", que possui 3 lançamentos
- **THEN** "Mercado" continua na lista e o usuário A não é informado de nenhuma exclusão

#### Scenario: Categoria não encontrada não é anunciada como exclusão
- **WHEN** o usuário A pede a exclusão da categoria 999, que não existe
- **THEN** o usuário A é informado com "Categoria não encontrada" e não é informado de nenhuma exclusão

#### Scenario: Sessão expirada não é anunciada como exclusão
- **WHEN** o usuário A confirma a exclusão da categoria "Teste" com a sessão expirada
- **THEN** "Teste" continua na lista, o usuário A é informado com "Não foi possível excluir a categoria Teste. Tente novamente em instantes." e não é informado de nenhuma exclusão

### Requirement: Mensagem genérica em falha da exclusão
O sistema SHALL informar ao usuário a mensagem "Não foi possível excluir a categoria {nome}. Tente novamente em instantes." em qualquer falha da exclusão que não seja bloqueio nem categoria não encontrada, mantendo a categoria na lista.
Regra: É obrigatório que toda falha da exclusão de categoria que não seja bloqueio nem categoria não encontrada seja informada ao usuário com a mensagem genérica de falha.

#### Scenario: Servidor indisponível mostra a mensagem genérica
- **WHEN** o usuário A confirma a exclusão da categoria "Teste" e o servidor está indisponível
- **THEN** o usuário A é informado com "Não foi possível excluir a categoria Teste. Tente novamente em instantes." e "Teste" continua na lista

#### Scenario: Falha não mostra texto técnico ao usuário
- **WHEN** o usuário A confirma a exclusão da categoria "Teste" e o banco de dados recusa a conexão com o texto "Connection refused"
- **THEN** a mensagem informada ao usuário A é exatamente "Não foi possível excluir a categoria Teste. Tente novamente em instantes.", sem o trecho "Connection refused"

### Requirement: Resposta da exclusão sem detalhe técnico
O sistema SHALL responder ao pedido de exclusão de categoria sem incluir texto de exceção, rastreamento de pilha ou mensagem do banco de dados, em qualquer resultado.
Regra: É proibido que a resposta a um pedido de exclusão de categoria contenha detalhe técnico de falha.

#### Scenario: Falha inesperada sem detalhe técnico na resposta
- **WHEN** o usuário A pede a exclusão da categoria 5 e o banco de dados falha com o texto "Connection refused"
- **THEN** a resposta tem status HTTP 500 e não contém "Connection refused" nem qualquer outro trecho do texto da exceção

#### Scenario: Bloqueio sem detalhe técnico na resposta
- **WHEN** o usuário A pede a exclusão da categoria "Mercado", que possui 3 lançamentos
- **THEN** a resposta tem status HTTP 409 e contém somente a mensagem de bloqueio, sem texto de exceção

### Requirement: Registro de falha da exclusão
O sistema SHALL registrar toda falha inesperada da exclusão de categoria com a data e hora, o identificador da categoria, o usuário que pediu a exclusão e o erro completo, para consulta do suporte.
Regra: É obrigatório que toda falha inesperada da exclusão de categoria gere um registro de falha com a data e hora, o identificador da categoria, o usuário e o erro completo.

#### Scenario: Falha inesperada é registrada
- **WHEN** o usuário A pede a exclusão da categoria 5 às 14:32 de 10/12/2026 e o banco de dados falha com o texto "Connection refused"
- **THEN** existe um registro de falha com a data e hora 10/12/2026 14:32, a categoria 5, o usuário A e o erro completo contendo "Connection refused"

#### Scenario: Bloqueio não é registrado como falha inesperada
- **WHEN** o usuário A pede a exclusão da categoria "Mercado", que possui 3 lançamentos
- **THEN** nenhum registro de falha inesperada é criado para esse pedido

### Requirement: Pedido repetido de exclusão em andamento
O sistema SHALL ignorar um novo pedido de exclusão da mesma categoria enquanto um pedido de exclusão dela estiver em andamento, sem gerar segundo pedido nem a mensagem "Categoria não encontrada".
Regra: É proibido que um segundo pedido de exclusão de uma categoria seja iniciado enquanto um pedido de exclusão dessa categoria estiver em andamento.

#### Scenario: Confirmação repetida durante a exclusão
- **WHEN** o usuário A confirma a exclusão da categoria "Teste", que possui 0 lançamentos, e confirma de novo antes de o primeiro pedido terminar
- **THEN** apenas um pedido de exclusão é feito, "Teste" é excluída e o usuário A não recebe a mensagem "Categoria não encontrada"

#### Scenario: Novo pedido depois que o anterior terminou
- **WHEN** a exclusão da categoria "Mercado" foi recusada por bloqueio, o usuário A exclui os 3 lançamentos e pede de novo a exclusão de "Mercado"
- **THEN** o novo pedido é feito e "Mercado" é excluída
