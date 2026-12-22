# Vocabulário de negócio do ClaudeStore

Vocabulário usado nas regras de negócio (linhas "Regra:" das especificações). Uma regra só pode usar termos desta página. O código pode ter outros nomes. Por exemplo, a classe `Transaction` representa o termo **lançamento**.

## Termos

| Termo | Definição | Sinônimos proibidos |
|---|---|---|
| **usuário** | Pessoa autenticada no ClaudeStore que registra e consulta a própria movimentação financeira. | cliente, conta |
| **identificador do usuário** | Número interno que distingue um usuário de todos os outros (exemplo: 42). Não é o e-mail do usuário. | código do usuário |
| **e-mail do usuário** | Endereço de e-mail com que o usuário se identifica no ClaudeStore. É dado pessoal. | login |
| **endereço de e-mail** | Qualquer endereço de e-mail, do usuário ou de outra pessoa (exemplo: "ana@exemplo.com"). É dado pessoal. | — |
| **dono** | O usuário a quem uma categoria ou um lançamento pertence. | proprietário, autor |
| **categoria** | Agrupamento, criado por um usuário, que classifica os lançamentos dele (exemplo: "Mercado"). Cada categoria tem um nome e um identificador. | grupo, tipo |
| **nome da categoria** | Texto que o usuário dá a uma categoria para reconhecê-la. | título |
| **identificador da categoria** | Número que distingue uma categoria de todas as outras (exemplo: 7). | código |
| **lançamento** | Registro de uma entrada ou saída de dinheiro do usuário, com valor, tipo (depósito ou saque) e, opcionalmente, data de pagamento ou recebimento. | **transação**, movimentação |
| **valor do lançamento** | Quantia em dinheiro de um lançamento (exemplo: 1.500,00). | montante |
| **exclusão de categoria** | Ato pelo qual uma categoria deixa de existir para o seu dono. | remoção, deleção, apagar |
| **pedido de exclusão** | Solicitação para excluir uma determinada categoria. É feita por um usuário, exceto no pedido sem autenticação. Fica em andamento até receber uma resposta ou terminar em falha de comunicação. | requisição |
| **pedido sem autenticação** | Pedido de exclusão feito por alguém que não está autenticado como usuário. | acesso anônimo |
| **ponto de uso** | Lugar de onde o usuário faz pedidos de exclusão (exemplo: a lista de categorias aberta numa aba do navegador). Outra aba ou outro aparelho é outro ponto de uso. | tela, aba |
| **resposta** | Resultado devolvido pelo servidor a um pedido de exclusão processado: exclusão concluída, bloqueio, categoria não encontrada ou falha inesperada. | retorno |
| **status da resposta** | Número que acompanha a resposta e indica o resultado a quem fez o pedido: 200 na exclusão concluída, 409 no bloqueio, 400 em categoria não encontrada e 500 na falha inesperada. | código de retorno |
| **exclusão concluída** | Resultado de um pedido de exclusão em que a categoria foi excluída. | sucesso |
| **bloqueio** | Recusa de um pedido de exclusão porque a categoria possui ao menos um lançamento. | impedimento, trava |
| **mensagem de bloqueio** | Texto informado ao usuário no bloqueio, com o nome da categoria, o motivo, com a quantidade de lançamentos, e a orientação. Com 1 lançamento: "Não é possível excluir a categoria {nome}: ela possui 1 lançamento. Exclua ou mova o lançamento antes." Com 2 ou mais: "Não é possível excluir a categoria {nome}: ela possui {n} lançamentos. Exclua ou mova os lançamentos antes." Na quantidade não confirmada, sem número: "Não é possível excluir a categoria {nome}: ela possui lançamentos. Exclua ou mova os lançamentos antes." | aviso de erro |
| **quantidade de lançamentos** | Número de lançamentos do dono numa categoria, encontrado durante o pedido de exclusão (exemplo: 3). | — |
| **quantidade não confirmada** | Situação em que um lançamento registrado durante o pedido de exclusão causa o bloqueio, mas a contagem seguinte dá 0 ou falha. | — |
| **categoria não encontrada** | Resultado de um pedido de exclusão para uma categoria que não existe ou que não pertence ao usuário que faz o pedido de exclusão. | categoria inválida |
| **falha inesperada** | Resultado de um pedido de exclusão processado pelo servidor que não termina em exclusão concluída, bloqueio nem categoria não encontrada (exemplo: o banco de dados recusa a conexão durante o processamento). | erro genérico |
| **falha de comunicação** | Situação em que o pedido de exclusão não é processado pelo servidor (exemplos: servidor indisponível, sem conexão, sessão expirada). Não tem resposta definida nem registro de falha. | erro de rede |
| **mensagem genérica de falha** | Texto informado ao usuário numa falha inesperada ou numa falha de comunicação: "Não foi possível excluir a categoria {nome}. Tente novamente em instantes." | mensagem de erro técnico |
| **detalhe técnico de falha** | Qualquer texto interno produzido pela falha, como mensagem de exceção, rastreamento de pilha ou mensagem do banco de dados. | stack trace |
| **registro de falha** | Anotação guardada para consulta do suporte, com data e hora em UTC, identificador da categoria, identificador do usuário e erro completo. Não contém endereço de e-mail. Os campos próprios não contêm nome da categoria nem valor do lançamento. | log |
| **campo próprio do registro de falha** | Cada campo do registro de falha que não é o erro completo: data e hora em UTC, identificador da categoria e identificador do usuário. | — |
| **erro completo** | Todo o detalhe técnico de falha de uma falha inesperada, sem cortes, com cada endereço de e-mail que aparecer no texto substituído por "***". | — |
| **data e hora em UTC** | Data e hora expressas em Tempo Universal Coordenado (UTC), e não no horário local (exemplo: 10/12/2026 14:32 UTC). | horário local |

## Fatos

- Um usuário é dono de uma categoria.
- Um usuário é dono de um lançamento.
- Um usuário tem um identificador do usuário e um e-mail do usuário.
- Um lançamento pertence a uma categoria.
- Uma categoria possui lançamentos.
- Um usuário faz um pedido de exclusão de uma categoria, a partir de um ponto de uso.
- Um pedido de exclusão processado pelo servidor recebe uma resposta.
- Uma resposta tem um status da resposta.
- Um bloqueio informa a mensagem de bloqueio ao usuário.
- Uma falha inesperada informa a mensagem genérica de falha ao usuário.
- Uma falha de comunicação informa a mensagem genérica de falha ao usuário.
- Uma falha inesperada gera um registro de falha.

## Regras estruturais

- Cada categoria tem exatamente um dono.
- Cada lançamento tem exatamente um dono.
- Cada lançamento pertence a exatamente uma categoria.
- O dono de um lançamento é o mesmo dono da categoria a que o lançamento pertence.
- Cada usuário tem exatamente um identificador do usuário.
- Cada pedido de exclusão se refere a exatamente uma categoria.
- Cada pedido de exclusão processado pelo servidor recebe exatamente uma resposta.
- Cada resposta tem exatamente um status da resposta.
- Nas regras de negócio, o termo é **lançamento**. **Transação** é sinônimo proibido.
