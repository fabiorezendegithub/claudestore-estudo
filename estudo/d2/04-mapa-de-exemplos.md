# D2 — Mapa de exemplos (mapeamento por exemplos)

**Demanda:** impedir a exclusão de categoria que tem transações.
Cada regra tem exemplos concretos e perguntas. Perguntas marcadas com **PO** são decisões de produto ainda abertas.

## R1 — Categoria com ao menos uma transação não pode ser excluída

| Exemplos | Perguntas |
|---|---|
| **E1.** "Mercado" tem 3 transações. O usuário confirma o diálogo de exclusão. A categoria continua na lista e as 3 transações continuam existindo. | Nenhuma. É o caso central. |
| **E2.** "Salário" tem uma única transação, de março de 2023. Mesmo assim bloqueia. | Nenhuma. Decidido: qualquer data bloqueia. |
| **E3.** "Lazer" tem uma transação sem data de pagamento (ainda não paga). Bloqueia. | Nenhuma. Decidido pelo PO e confirmado pelo código (a ligação é por `CategoryId`). |
| **E4.** A categoria tem transação de **depósito** e de **retirada**. Os dois tipos contam. | Nenhuma. |

## R2 — O bloqueio informa o motivo e a orientação, na tela

| Exemplos | Perguntas |
|---|---|
| **E5.** Ao bloquear "Mercado", a tela mostra um aviso de erro com algo como: "Não é possível excluir a categoria Mercado: ela possui transações. Exclua ou mova as transações antes." | **PO:** o texto exato fica para a especificação (D3). Vale citar o nome da categoria? |
| **E6.** Depois do aviso, "Mercado" continua na lista e **não** aparece "Categoria excluída". | Nenhuma. Hoje a tela mostra "excluída" sempre, e isso muda. |
| **E7.** A mensagem fala em "mover" e a edição de transação tem o seletor de categoria, então o usuário consegue seguir a orientação. | Nenhuma. Confirmado no código. |

## R3 — Categoria sem transações é excluída direto (depois do diálogo atual)

| Exemplos | Perguntas |
|---|---|
| **E8.** "Teste" não tem transações. O usuário confirma o diálogo "ação irreversível" e ela some da lista, com o aviso de sucesso. | Nenhuma. Diálogo mantido, sem segundo diálogo. |
| **E9.** O usuário apaga as 3 transações de "Mercado" e tenta excluir de novo. Agora funciona. | Nenhuma. É o critério de aceite C. |
| **E10.** O usuário **move** as 3 transações de "Mercado" para "Casa" pela edição e depois exclui "Mercado". Funciona. | Nenhuma. |
| **E11.** O usuário cancela o diálogo. Nada muda. | Nenhuma. Comportamento de hoje. |

## R4 — Acesso: o usuário só mexe nas próprias categorias

| Exemplos | Perguntas |
|---|---|
| **E12.** A usuária B tenta excluir a categoria 7, que é do usuário A e tem transações. Resposta: "Categoria não encontrada", sem revelar que a categoria existe. | Nenhuma. Decidido pelo PO. |
| **E13.** O usuário tenta excluir a categoria 999, que não existe. "Categoria não encontrada". | Nenhuma. Igual a hoje. |

## Exemplos de falha técnica relevantes ao usuário

| Exemplos | Perguntas |
|---|---|
| **F1. API fora do ar** ao excluir. A tela mostra uma mensagem de erro e **mantém** a categoria na lista. | **PO:** qual texto para falha de conexão? Hoje a tela mostra a mensagem técnica da exceção. |
| **F2. Banco indisponível.** A API devolve erro 500. A tela mostra erro, mantém a categoria, e não mostra "excluída". | **PO:** mesmo texto de F1, ou separado? |
| **F3. Corrida.** O usuário está criando uma transação na categoria em outra aba enquanto exclui a categoria na primeira. A transação nova **não** pode ser apagada em silêncio. | **Arquitetura (D6):** checar só no código ou travar também no banco (`Restrict`)? Ver H4. |
| **F4. Duplo clique** em "excluir". O segundo pedido chega depois do primeiro. Resposta de "Categoria não encontrada", e a tela não mostra erro confuso. | **PO:** a tela deve ignorar o segundo clique enquanto o primeiro processa? |
| **F5. Sessão expirada.** O usuário confirma a exclusão com a sessão vencida. | **PO:** fora do escopo (comportamento de login igual aos outros fluxos)? Hipótese: sim. |

## Perguntas para o PO consolidadas

1. Texto exato da mensagem de bloqueio, e se cita o nome da categoria. (D3)
2. Texto para falha de conexão e para erro do servidor. (D3)
3. A tela deve bloquear o segundo clique durante a exclusão?
4. Sessão expirada: fora do escopo?
5. Corrida (F3): decisão técnica no D6.
