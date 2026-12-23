# transacoes/categoria-da-transacao Specification

## Purpose

Garante que toda transação criada ou editada pertença a uma categoria existente do próprio usuário, e define a resposta quando isso não ocorre.

## Requirements

### Requirement: Categoria válida na criação da transação
O sistema SHALL recusar a criação de uma transação cuja categoria informada não exista ou não pertença ao usuário autenticado, sem gravar a transação.

#### Scenario: Criação com categoria do próprio usuário
- **WHEN** o usuário A cria uma transação de saque de 50,00 informando a categoria 7, que pertence ao usuário A
- **THEN** a transação é criada com a categoria 7 e a resposta tem código 201

#### Scenario: Criação com categoria inexistente
- **WHEN** o usuário A cria uma transação informando a categoria 999, que não existe
- **THEN** nenhuma transação é gravada e a resposta tem código 404 com a mensagem "Categoria não encontrada"

#### Scenario: Criação com categoria de outro usuário
- **WHEN** o usuário A cria uma transação informando a categoria 8, que pertence ao usuário B
- **THEN** nenhuma transação é gravada e a resposta tem código 404 com a mensagem "Categoria não encontrada"

### Requirement: Categoria válida na edição da transação
O sistema SHALL recusar a edição de uma transação quando a categoria informada não existir ou não pertencer ao usuário autenticado, mantendo a transação com os valores anteriores.

#### Scenario: Edição trocando para categoria do próprio usuário
- **WHEN** o usuário A edita a transação 20, que está na categoria 7, informando a categoria 9, que pertence ao usuário A
- **THEN** a transação 20 passa a ter a categoria 9 e a resposta tem código 200

#### Scenario: Edição com categoria inexistente
- **WHEN** o usuário A edita a transação 20, que está na categoria 7, informando a categoria 999, que não existe
- **THEN** a transação 20 continua na categoria 7 com os valores anteriores e a resposta tem código 404 com a mensagem "Categoria não encontrada"

#### Scenario: Edição com categoria de outro usuário
- **WHEN** o usuário A edita a transação 20, que está na categoria 7, informando a categoria 8, que pertence ao usuário B
- **THEN** a transação 20 continua na categoria 7 com os valores anteriores e a resposta tem código 404 com a mensagem "Categoria não encontrada"

### Requirement: Resposta de categoria inválida sem detalhe interno
O sistema SHALL responder categoria inexistente e categoria de outro usuário com o mesmo código e a mesma mensagem, sem incluir texto de exceção do banco de dados.

#### Scenario: Respostas idênticas para os dois casos
- **WHEN** o usuário A cria uma transação com a categoria 999 inexistente e outra com a categoria 8 do usuário B
- **THEN** as duas respostas têm código 404 e mensagem "Categoria não encontrada", sem nenhum trecho de mensagem do banco de dados
