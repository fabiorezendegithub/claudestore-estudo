# categorias/exclusao-de-categoria Specification

## Purpose

Define quando uma categoria pode ser excluída pelo seu dono, o que o usuário é informado em cada resultado do pedido de exclusão e a garantia de que excluir uma categoria nunca exclui um lançamento.

## Requirements

### Requirement: Bloqueio da exclusão de categoria com lançamentos
O sistema SHALL recusar com bloqueio o pedido de exclusão de uma categoria que possui ao menos um lançamento do dono da categoria, de qualquer data e de qualquer tipo, mantendo a categoria.
Regra: É proibido que uma categoria seja excluída se ela possuir ao menos um lançamento.

#### Scenario: Categoria com exatamente um lançamento antigo recebe bloqueio
- **WHEN** o usuário A faz o pedido de exclusão da categoria "Salário", que é dele e possui exatamente 1 lançamento, de março de 2023
- **THEN** o pedido recebe bloqueio e a categoria "Salário" continua na lista de categorias do usuário A

#### Scenario: Lançamento sem data de pagamento também bloqueia
- **WHEN** o usuário A faz o pedido de exclusão da categoria "Lazer", que é dele e possui 1 lançamento de saque de 80,00 sem data de pagamento
- **THEN** o pedido recebe bloqueio e a categoria "Lazer" continua existindo

#### Scenario: Depósito com recebimento futuro também bloqueia
- **WHEN** o usuário A faz o pedido de exclusão da categoria "Freelance", que é dele e possui 1 lançamento de depósito de 1.500,00 com data de recebimento 10/01/2027, sendo hoje 16/12/2026
- **THEN** o pedido recebe bloqueio e a categoria "Freelance" continua existindo

#### Scenario: Categoria que perdeu o único lançamento não recebe bloqueio
- **WHEN** o usuário A move o único lançamento da categoria "Viagem" para a categoria "Lazer" e depois faz o pedido de exclusão de "Viagem", que fica com 0 lançamentos
- **THEN** o pedido não recebe bloqueio e resulta em exclusão concluída

### Requirement: Exclusão de categoria sem lançamentos
O sistema SHALL excluir a categoria sem lançamentos a pedido do dono, com as ressalvas da Regra.
Regra: É obrigatório que cada pedido de exclusão processado pelo servidor, do dono de uma categoria sem lançamentos, resulte em exclusão concluída, salvo na falha inesperada, quando um lançamento é registrado na categoria durante o pedido ou quando a categoria é excluída por outro pedido durante este.

#### Scenario: Categoria vazia é excluída
- **WHEN** o usuário A faz o pedido de exclusão da categoria "Teste", que é dele e possui 0 lançamentos
- **THEN** o pedido resulta em exclusão concluída e "Teste" deixa de aparecer na lista de categorias do usuário A

#### Scenario: Categoria esvaziada passa a poder ser excluída
- **WHEN** o usuário A exclui os 3 lançamentos da categoria "Mercado" e depois faz o pedido de exclusão de "Mercado"
- **THEN** o pedido não recebe bloqueio, resulta em exclusão concluída e "Mercado" deixa de existir

#### Scenario: Categoria excluída por outro pedido durante a exclusão
- **WHEN** o usuário A envia dois pedidos de exclusão da categoria "Teste" ao mesmo tempo, e o primeiro a exclui
- **THEN** o segundo recebe "Categoria não encontrada", com status 400, e não gera registro de falha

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

### Requirement: Preservação dos lançamentos na exclusão de categoria
O sistema SHALL manter todos os lançamentos existentes em qualquer pedido de exclusão de categoria, inclusive quando um lançamento é registrado na categoria enquanto o pedido de exclusão está em andamento.
Regra: É proibido que um pedido de exclusão de categoria exclua algum lançamento.

#### Scenario: Exclusão concluída não afeta lançamentos de outra categoria
- **WHEN** o usuário A faz o pedido de exclusão da categoria "Teste", que possui 0 lançamentos, e a categoria "Mercado" dele possui 2 lançamentos
- **THEN** o pedido resulta em exclusão concluída e os 2 lançamentos de "Mercado" continuam existindo

#### Scenario: Bloqueio preserva os lançamentos
- **WHEN** o usuário A faz o pedido de exclusão da categoria "Mercado", que possui 3 lançamentos de 50,00, 120,00 e 35,90
- **THEN** os 3 lançamentos continuam existindo, na categoria "Mercado", com os mesmos valores

#### Scenario: Lançamento registrado durante a exclusão não é excluído
- **WHEN** o usuário A faz o pedido de exclusão da categoria "Teste", que possui 0 lançamentos, e, antes da resposta desse pedido, o usuário A registra um lançamento de 20,00 na categoria "Teste"
- **THEN** nenhum lançamento é excluído, e o resultado é um destes dois: o pedido de exclusão recebe bloqueio e o lançamento de 20,00 continua na categoria "Teste"; ou o pedido de exclusão resulta em exclusão concluída e o lançamento de 20,00 não é registrado

### Requirement: Somente o dono exclui a categoria
O sistema SHALL responder com categoria não encontrada, sem excluir nada, ao pedido de exclusão de uma categoria que não existe ou que pertence a outro usuário, com ou sem lançamentos.
Regra: É proibido que uma categoria seja excluída por um pedido de exclusão feito por um usuário que não é o dono dela.

#### Scenario: Dono exclui a própria categoria vazia
- **WHEN** o usuário A faz o pedido de exclusão da categoria 5, "Teste", que é dele e possui 0 lançamentos
- **THEN** a categoria 5 é excluída

#### Scenario: Outro usuário tenta excluir categoria com lançamentos
- **WHEN** a usuária B faz o pedido de exclusão da categoria 7, que pertence ao usuário A e possui 3 lançamentos
- **THEN** a categoria 7 e os 3 lançamentos continuam existindo e a usuária B é informada com "Categoria não encontrada", sem a mensagem de bloqueio

#### Scenario: Outro usuário tenta excluir categoria vazia
- **WHEN** a usuária B faz o pedido de exclusão da categoria 8, que pertence ao usuário A e possui 0 lançamentos
- **THEN** a categoria 8 continua existindo e a usuária B é informada com "Categoria não encontrada"

### Requirement: Resposta idêntica para categoria inexistente e de outro usuário
O sistema SHALL devolver, para o pedido de exclusão de uma categoria de outro usuário, a mesma resposta, com o mesmo status da resposta e a mesma mensagem, que devolve para uma categoria que não existe.
Regra: É obrigatório que cada resposta a um pedido de exclusão de uma categoria de outro usuário seja idêntica à resposta a um pedido de exclusão de uma categoria que não existe.

#### Scenario: Respostas idênticas para categoria inexistente e categoria de outro usuário
- **WHEN** a usuária B faz o pedido de exclusão da categoria 999, que não existe, e depois da categoria 8, que pertence ao usuário A e possui 0 lançamentos
- **THEN** as duas respostas são idênticas, com status da resposta 400 e a mensagem "Categoria não encontrada"

#### Scenario: Lançamentos da categoria de outro usuário não mudam a resposta
- **WHEN** a usuária B faz o pedido de exclusão da categoria 999, que não existe, e depois da categoria 7, que pertence ao usuário A e possui 3 lançamentos
- **THEN** as duas respostas são idênticas, com status da resposta 400 e a mensagem "Categoria não encontrada", e nenhuma delas traz a mensagem de bloqueio

### Requirement: Recusa de pedido sem autenticação
O sistema SHALL recusar cada pedido sem autenticação, sem excluir nenhuma categoria e sem alterar nenhum lançamento.
Regra: É proibido que um pedido sem autenticação resulte em exclusão de categoria.

#### Scenario: Pedido sem autenticação é recusado
- **WHEN** um pedido sem autenticação pede a exclusão da categoria 7, que pertence ao usuário A e possui 3 lançamentos
- **THEN** o pedido é recusado, a categoria 7 continua existindo e os 3 lançamentos continuam iguais

#### Scenario: Pedido sem autenticação de categoria vazia é recusado
- **WHEN** um pedido sem autenticação pede a exclusão da categoria 5, que pertence ao usuário A e possui 0 lançamentos
- **THEN** o pedido é recusado e a categoria 5 continua existindo

#### Scenario: Pedido sem autenticação de categoria inexistente é recusado
- **WHEN** um pedido sem autenticação pede a exclusão da categoria 999, que não existe
- **THEN** o pedido é recusado e nenhuma categoria é excluída

#### Scenario: Pedido do dono autenticado não é recusado
- **WHEN** o usuário A, autenticado, faz o pedido de exclusão da categoria 6, "Viagem", que é dele e possui 0 lançamentos
- **THEN** o pedido não é recusado e a categoria 6 é excluída

### Requirement: Status da resposta da exclusão
O sistema SHALL devolver o status da resposta conforme o resultado do pedido de exclusão: 200 na exclusão concluída, 409 no bloqueio, 400 em categoria não encontrada e 500 na falha inesperada.
Regra: É obrigatório que cada resposta a um pedido de exclusão tenha o status da resposta definido para o seu resultado.

#### Scenario: Exclusão concluída devolve 200
- **WHEN** o usuário A faz o pedido de exclusão da categoria 5, "Teste", que possui 0 lançamentos
- **THEN** a resposta tem status da resposta 200

#### Scenario: Bloqueio devolve 409
- **WHEN** o usuário A faz o pedido de exclusão da categoria "Mercado", que possui 3 lançamentos
- **THEN** a resposta tem status da resposta 409, e não 400

#### Scenario: Categoria não encontrada devolve 400
- **WHEN** o usuário A faz o pedido de exclusão da categoria 999, que não existe
- **THEN** a resposta tem status da resposta 400

#### Scenario: Falha inesperada devolve 500
- **WHEN** o usuário A faz o pedido de exclusão da categoria 5 e o banco de dados recusa a conexão durante o processamento
- **THEN** a resposta tem status da resposta 500

### Requirement: Anúncio de exclusão somente quando ela ocorreu
O sistema SHALL informar ao usuário que a categoria foi excluída, e retirá-la da lista de categorias, quando o pedido de exclusão resulta em exclusão concluída.
Regra: É proibido que o usuário seja informado da exclusão de uma categoria cujo pedido de exclusão não resultou em exclusão concluída.

#### Scenario: Exclusão concluída é anunciada
- **WHEN** o usuário A faz o pedido de exclusão da categoria "Teste", que possui 0 lançamentos, e o pedido resulta em exclusão concluída
- **THEN** o usuário A é informado de que a categoria "Teste" foi excluída e ela sai da lista

#### Scenario: Bloqueio não é anunciado como exclusão
- **WHEN** o usuário A faz o pedido de exclusão da categoria "Mercado", que possui 3 lançamentos
- **THEN** "Mercado" continua na lista e o usuário A não é informado de nenhuma exclusão

#### Scenario: Categoria não encontrada não é anunciada como exclusão
- **WHEN** o usuário A faz o pedido de exclusão da categoria 999, que não existe
- **THEN** o usuário A é informado com "Categoria não encontrada" e não é informado de nenhuma exclusão

#### Scenario: Falha inesperada não é anunciada como exclusão
- **WHEN** o usuário A faz o pedido de exclusão da categoria "Teste" e o banco de dados recusa a conexão durante o processamento
- **THEN** "Teste" continua na lista e o usuário A não é informado de nenhuma exclusão

#### Scenario: Falha de comunicação não é anunciada como exclusão
- **WHEN** o usuário A faz o pedido de exclusão da categoria "Teste" com a sessão expirada
- **THEN** "Teste" continua na lista e o usuário A não é informado de nenhuma exclusão

### Requirement: Mensagem genérica na falha inesperada
O sistema SHALL informar ao usuário a mensagem genérica de falha, "Não foi possível excluir a categoria {nome}. Tente novamente em instantes.", em cada falha inesperada, mantendo a categoria na lista.
Regra: É obrigatório que cada falha inesperada informe a mensagem genérica de falha ao usuário que faz o pedido de exclusão.

#### Scenario: Falha inesperada mostra somente a mensagem genérica
- **WHEN** o usuário A faz o pedido de exclusão da categoria "Teste" e o banco de dados recusa a conexão com o texto "Connection refused"
- **THEN** a mensagem informada ao usuário A é exatamente "Não foi possível excluir a categoria Teste. Tente novamente em instantes.", sem o trecho "Connection refused", e "Teste" continua na lista

#### Scenario: Exclusão concluída não mostra a mensagem genérica
- **WHEN** o usuário A faz o pedido de exclusão da categoria "Teste", que possui 0 lançamentos, e o pedido resulta em exclusão concluída
- **THEN** o usuário A não é informado com "Não foi possível excluir a categoria Teste. Tente novamente em instantes."

### Requirement: Mensagem genérica na falha de comunicação
O sistema SHALL informar ao usuário a mensagem genérica de falha, "Não foi possível excluir a categoria {nome}. Tente novamente em instantes.", em cada falha de comunicação.
Regra: É obrigatório que cada falha de comunicação informe a mensagem genérica de falha ao usuário que faz o pedido de exclusão.

#### Scenario: Servidor indisponível mostra a mensagem genérica
- **WHEN** o usuário A faz o pedido de exclusão da categoria "Teste" e o servidor está indisponível
- **THEN** o usuário A é informado com "Não foi possível excluir a categoria Teste. Tente novamente em instantes." e "Teste" continua na lista

#### Scenario: Sem conexão mostra a mensagem genérica
- **WHEN** o usuário A faz o pedido de exclusão da categoria "Teste" sem conexão com a internet
- **THEN** o usuário A é informado com "Não foi possível excluir a categoria Teste. Tente novamente em instantes." e "Teste" continua na lista

#### Scenario: Sessão expirada mostra a mensagem genérica
- **WHEN** o usuário A faz o pedido de exclusão da categoria "Teste" com a sessão expirada
- **THEN** o usuário A é informado com "Não foi possível excluir a categoria Teste. Tente novamente em instantes." e "Teste" continua na lista

#### Scenario: Pedido processado pelo servidor não é tratado como falha de comunicação
- **WHEN** o usuário A faz o pedido de exclusão da categoria "Teste", que já foi excluída em outra aba, e o servidor responde categoria não encontrada
- **THEN** o usuário A é informado com "Categoria não encontrada" e não é informado com "Não foi possível excluir a categoria Teste. Tente novamente em instantes."

### Requirement: Resposta da exclusão sem detalhe técnico
O sistema SHALL devolver cada resposta a um pedido de exclusão sem detalhe técnico de falha, como texto de exceção, rastreamento de pilha ou mensagem do banco de dados, em qualquer resultado.
Regra: É proibido que uma resposta a um pedido de exclusão contenha detalhe técnico de falha.

#### Scenario: Falha inesperada sem detalhe técnico na resposta
- **WHEN** o usuário A faz o pedido de exclusão da categoria 5 e o banco de dados falha com o texto "Connection refused"
- **THEN** nenhum campo da resposta contém "Connection refused" nem qualquer outro trecho do texto da exceção

#### Scenario: Bloqueio traz somente a mensagem de bloqueio
- **WHEN** o usuário A faz o pedido de exclusão da categoria "Mercado", que possui 3 lançamentos
- **THEN** a mensagem da resposta é exatamente "Não é possível excluir a categoria Mercado: ela possui 3 lançamentos. Exclua ou mova os lançamentos antes." e nenhum campo da resposta contém texto de exceção

### Requirement: Registro de falha da exclusão
O sistema SHALL gerar, para cada falha inesperada, um registro de falha com a data e hora em UTC, o identificador da categoria, o identificador do usuário que faz o pedido de exclusão e o erro completo.
Regra: É obrigatório que cada falha inesperada gere um registro de falha com a data e hora em UTC, o identificador da categoria, o identificador do usuário e o erro completo, sem outro corte além da substituição de cada endereço de e-mail por "***".

#### Scenario: Falha inesperada é registrada
- **WHEN** o usuário A, de identificador do usuário 42, faz o pedido de exclusão da categoria 5 às 14:32 UTC de 10/12/2026 e o banco de dados falha com o texto "Connection refused"
- **THEN** existe um registro de falha com a data e hora em UTC 10/12/2026 14:32 UTC, o identificador da categoria 5, o identificador do usuário 42 e o erro completo contendo "Connection refused"

#### Scenario: Horário local diferente de UTC é registrado em UTC
- **WHEN** o usuário A, em Brasília, faz o pedido de exclusão da categoria 5 às 11:32 do horário local de 10/12/2026 (14:32 UTC) e o banco de dados falha com o texto "Connection refused"
- **THEN** o registro de falha tem a data e hora em UTC 10/12/2026 14:32 UTC, e não 11:32

#### Scenario: Bloqueio não gera registro de falha
- **WHEN** o usuário A faz o pedido de exclusão da categoria "Mercado", que possui 3 lançamentos
- **THEN** nenhum registro de falha é gerado para esse pedido

#### Scenario: Falha de comunicação não exige registro de falha
- **WHEN** o usuário A faz o pedido de exclusão da categoria "Teste" e o servidor está indisponível
- **THEN** nenhum registro de falha é exigido para esse pedido

### Requirement: Registro de falha sem dados pessoais
O sistema SHALL gerar o registro de falha sem nome da categoria e sem valor do lançamento nos campos próprios do registro de falha, identificando o usuário somente pelo identificador do usuário e substituindo por "***" cada endereço de e-mail que aparecer no erro completo, com o restante do texto intacto.
Regra: É proibido que um registro de falha contenha um endereço de e-mail.
Regra: É proibido que um campo próprio do registro de falha contenha o nome da categoria ou valor do lançamento.

#### Scenario: Registro de falha identifica o usuário pelo número interno
- **WHEN** o usuário A, de identificador do usuário 42 e e-mail do usuário "a@exemplo.com", faz o pedido de exclusão da categoria 5, "Teste", e o banco de dados falha com o texto "Connection refused"
- **THEN** o registro de falha contém o identificador do usuário 42, não contém "a@exemplo.com" e nenhum campo próprio contém "Teste"

#### Scenario: Registro de falha não contém valores de lançamentos
- **WHEN** o usuário A faz o pedido de exclusão da categoria 7, "Mercado", que possui 3 lançamentos de 50,00, 120,00 e 35,90, e o banco de dados falha com o texto "Connection refused" durante a verificação dos lançamentos
- **THEN** nenhum campo próprio do registro de falha contém "Mercado", "50,00", "120,00" nem "35,90"

#### Scenario: Texto do erro com nome e valor é mantido
- **WHEN** o usuário A faz o pedido de exclusão da categoria 7, "Mercado", e o banco de dados falha com o texto "Falha em Mercado, valor 50,00"
- **THEN** o erro completo do registro de falha contém, sem alteração, o texto "Falha em Mercado, valor 50,00", junto com as mensagens das exceções internas e o rastreamento de pilha da falha

#### Scenario: E-mail no erro completo é substituído por "***"
- **WHEN** o usuário A, de identificador do usuário 42 e e-mail do usuário "a@exemplo.com", faz o pedido de exclusão da categoria 5 e o banco de dados falha com o texto "Falha ao consultar dados de ana@exemplo.com: Connection refused"
- **THEN** o erro completo do registro de falha contém o texto "Falha ao consultar dados de ***: Connection refused", junto com as mensagens das exceções internas e o rastreamento de pilha da falha, e não contém "ana@exemplo.com" em nenhum trecho

#### Scenario: Cada e-mail do erro completo é substituído
- **WHEN** o usuário A faz o pedido de exclusão da categoria 5 e o banco de dados falha com o texto "Conflito entre ana@exemplo.com e bia@exemplo.com"
- **THEN** o erro completo do registro de falha contém o texto "Conflito entre *** e ***", junto com as mensagens das exceções internas e o rastreamento de pilha da falha, e não contém "ana@exemplo.com" nem "bia@exemplo.com" em nenhum trecho

#### Scenario: Erro sem e-mail é registrado sem alteração
- **WHEN** o usuário A faz o pedido de exclusão da categoria 5 e o banco de dados falha com o texto "Connection refused"
- **THEN** o erro completo do registro de falha contém, sem alteração, o texto "Connection refused", junto com as mensagens das exceções internas e o rastreamento de pilha da falha, e nenhum trecho dele é substituído por "***"

### Requirement: Pedido repetido de exclusão em andamento
O sistema SHALL fazer um único pedido de exclusão quando o usuário confirma de novo a exclusão da mesma categoria, no mesmo ponto de uso, antes da resposta ao pedido anterior.
Regra: É proibido que um segundo pedido de exclusão de uma categoria seja feito pelo usuário no mesmo ponto de uso enquanto um pedido de exclusão dessa categoria estiver em andamento nesse ponto de uso.

#### Scenario: Confirmação repetida durante a exclusão
- **WHEN** o usuário A confirma a exclusão da categoria "Teste", que possui 0 lançamentos, e confirma de novo, no mesmo ponto de uso, antes da resposta ao primeiro pedido
- **THEN** apenas um pedido de exclusão é feito, "Teste" é excluída e o usuário A não recebe a mensagem "Categoria não encontrada"

#### Scenario: Novo pedido depois que o anterior terminou
- **WHEN** o pedido de exclusão da categoria "Mercado" recebeu bloqueio, o usuário A exclui os 3 lançamentos e faz de novo, no mesmo ponto de uso, o pedido de exclusão de "Mercado"
- **THEN** o novo pedido é feito e resulta em exclusão concluída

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
