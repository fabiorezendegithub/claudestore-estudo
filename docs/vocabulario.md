# Vocabulário de negócio do ClaudeStore

Vocabulário usado nas regras de negócio (linhas "Regra:" das especificações). Uma regra só pode usar termos desta página. O código pode ter outros nomes. Por exemplo, a classe `Transaction` representa o termo **lançamento**.

## Termos

| Termo | Definição | Sinônimos proibidos |
|---|---|---|
| **usuário** | Pessoa autenticada no ClaudeStore que registra e consulta a própria movimentação financeira. | cliente, conta |
| **dono** | O usuário a quem uma categoria ou um lançamento pertence. | proprietário, autor |
| **categoria** | Agrupamento, criado por um usuário, que classifica os lançamentos dele (exemplo: "Mercado"). Cada categoria tem um nome e um identificador. | grupo, tipo |
| **nome da categoria** | Texto que o usuário dá a uma categoria para reconhecê-la. | título |
| **identificador da categoria** | Número que distingue uma categoria de todas as outras (exemplo: 7). | código |
| **lançamento** | Registro de uma entrada ou saída de dinheiro do usuário, com valor, tipo (depósito ou saque) e, opcionalmente, data de pagamento ou recebimento. | **transação**, movimentação |
| **exclusão de categoria** | Ato pelo qual uma categoria deixa de existir para o seu dono. | remoção, deleção, apagar |
| **pedido de exclusão** | Solicitação feita por um usuário para excluir uma determinada categoria. Fica em andamento até receber um resultado. | requisição |
| **resposta** | Resultado devolvido ao usuário para um pedido de exclusão: exclusão concluída, bloqueio, categoria não encontrada ou falha. | retorno |
| **bloqueio** | Recusa de um pedido de exclusão porque a categoria possui ao menos um lançamento. | impedimento, trava |
| **mensagem de bloqueio** | Texto informado ao usuário no bloqueio, com o nome da categoria, o motivo e a orientação: "Não é possível excluir a categoria {nome}: ela possui lançamentos. Exclua ou mova os lançamentos antes." | aviso de erro |
| **categoria não encontrada** | Resultado de um pedido de exclusão para uma categoria que não existe ou que não pertence ao usuário que pede. | categoria inválida |
| **falha inesperada** | Resultado de um pedido de exclusão que não termina em exclusão concluída, bloqueio nem categoria não encontrada (exemplo: servidor indisponível). | erro genérico |
| **mensagem genérica de falha** | Texto informado ao usuário numa falha inesperada: "Não foi possível excluir a categoria {nome}. Tente novamente em instantes." | mensagem de erro técnico |
| **detalhe técnico de falha** | Qualquer texto interno produzido pela falha, como mensagem de exceção, rastreamento de pilha ou mensagem do banco de dados. | stack trace |
| **registro de falha** | Anotação guardada para consulta do suporte, com data e hora, identificador da categoria, usuário e erro completo. | log |
| **erro completo** | Todo o detalhe técnico de falha de uma falha inesperada, sem cortes. | — |

## Fatos

- Um usuário é dono de uma categoria.
- Um usuário é dono de um lançamento.
- Um lançamento pertence a uma categoria.
- Uma categoria possui lançamentos.
- Um usuário faz um pedido de exclusão de uma categoria.
- Um pedido de exclusão recebe uma resposta.
- Um bloqueio informa a mensagem de bloqueio ao usuário.
- Uma falha inesperada informa a mensagem genérica de falha ao usuário.
- Uma falha inesperada gera um registro de falha.

## Regras estruturais

- Cada categoria tem exatamente um dono.
- Cada lançamento tem exatamente um dono.
- Cada lançamento pertence a exatamente uma categoria.
- O dono de um lançamento é o mesmo dono da categoria a que o lançamento pertence.
- Cada pedido de exclusão se refere a exatamente uma categoria e é feito por exatamente um usuário.
- Cada pedido de exclusão recebe exatamente uma resposta.
- Nas regras de negócio, o termo é **lançamento**. **Transação** é sinônimo proibido.
