# D2 — Lista de hipóteses e perguntas respondidas pelo código

## Respondidas pela leitura do código

| # | Pergunta ou hipótese | Resposta | Evidência |
|---|---|---|---|
| H2 | A tela de categorias já mostra erros devolvidos pela API? | **Não.** | `ListCategories.razor.cs`, `OnDeleteAsync`: o resultado do `Handler.DeleteAsync` não é lido. Depois vem `Categories.RemoveAll` e `Snackbar.Add("Categoria ... excluída")`, sempre. Já a lista de transações lê o resultado da exclusão. |
| H3 | O usuário consegue apagar ou mover transações antes de excluir a categoria? | **Sim.** | `EditTransaction.razor` tem um `MudSelect` de categoria (move uma a uma). `ListTransactions.razor.cs` tem exclusão de transação. |
| H5 | Transação sem data de pagamento também conta como "em uso"? | **Sim, por construção.** | A ligação é por `CategoryId` (obrigatório). `PaidOrReceivedAt` não entra na relação. |

## Ainda abertas

| # | Hipótese | Situação | Como fechar |
|---|---|---|---|
| H1 | O tempo de resposta atual é aceitável para a exclusão com a nova checagem. | Não medido. O PO disse "o de hoje basta". | Medir no D8 ou D12, se necessário. A checagem acrescenta uma consulta por categoria. |
| H4 | Uma transação criada ao mesmo tempo que a exclusão pode ser apagada. | Possível enquanto o `ON DELETE CASCADE` existir. | Decisão no D6: checar só no código, ou trocar para `Restrict` com migração. |

## Decisões que surgiram da leitura (para o PO confirmar)

1. **Manter o diálogo de confirmação atual.** Hoje existe "Esta é uma ação irreversível! Deseja continuar?". A decisão 6 ("direto, como hoje") foi entendida como manter esse diálogo, sem acrescentar outro. **Confirmado pelo PO: o diálogo atual fica, sem segundo diálogo.**
2. **O diálogo atual fala em "irreversível", mas não menciona transações.** Texto fora do escopo, só registrado.
3. **A tela precisa ler o resultado da exclusão.** Não é opcional: sem isso, o bloqueio da API não aparece para o usuário.

## Perguntas respondíveis só pelo código que ficaram abertas

Nenhuma. As perguntas sobre comportamento atual foram respondidas acima.
