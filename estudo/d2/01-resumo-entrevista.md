# D2 — Resumo da entrevista socrática

**Demanda:** ao excluir uma categoria, todas as transações dela são apagadas junto, sem nenhum aviso.
**Entrevistado (papel de PO):** o próprio desenvolvedor. Respostas baseadas no que sabe do domínio.

## Problema

O usuário pode perder transações sem perceber, porque a exclusão da categoria apaga em cascata tudo que está ligado a ela, sem aviso nem confirmação.

## Atores

- **Usuário autenticado do ClaudeStore**, dono das próprias categorias e transações. É quem exclui categorias, pela tela do site (Blazor) ou pela API.

## Decisões de produto (papel de PO)

1. Categoria em uso **não pode ser excluída**.
2. "Em uso" significa ter **qualquer** transação ligada a ela, de qualquer data (exemplo: uma única transação de 2023 já bloqueia).
3. Para excluir, o usuário **apaga ou move as transações antes**, uma a uma.
4. A mensagem de bloqueio traz **o motivo e a orientação** do que fazer (exemplo: "a categoria possui transações; exclua ou mova as transações antes").
5. A mensagem aparece **na tela do site**, e não só na resposta da API.
6. Categoria **sem transações** é excluída direto, como hoje, sem confirmação extra.
7. Categoria inexistente ou de outro usuário continua com a resposta de hoje ("Categoria não encontrada"). Quando a categoria é de outro usuário e também tem transações, a resposta é a mesma, sem revelar que ela existe.
8. Tempo de resposta: **o de hoje basta**, sem exigência nova.

## Regras

- É obrigatório que uma categoria com ao menos uma transação não seja excluída.
- É obrigatório que o bloqueio informe o motivo e a orientação ao usuário.
- É obrigatório que uma categoria sem transações possa ser excluída diretamente.
- É obrigatório que o bloqueio não apague nem altere nenhuma transação.

## Exceções

- Categoria inexistente: "Categoria não encontrada", igual a hoje.
- Categoria de outro usuário (com ou sem transações): "Categoria não encontrada", igual a hoje.

## Controle de acesso

Igual a hoje: o usuário só enxerga e exclui as próprias categorias.

## Critério de aceite (resultado observável)

- **A. Categoria com transações:** o usuário tenta excluir "Mercado" (3 transações). Aparece o aviso, a categoria continua na lista e as 3 transações continuam existindo.
- **B. Categoria vazia:** o usuário exclui "Teste" (sem transações). Ela some da lista, sem aviso.
- **C. Depois de esvaziar:** o usuário apaga as 3 transações de "Mercado" e tenta excluir de novo. Agora a exclusão funciona.

## Fora do escopo

- Mover todas as transações para outra categoria de uma vez.
- Confirmação extra ("Tem certeza?") para categoria vazia.
- Arquivar ou desativar categoria como alternativa à exclusão.
- Mostrar a quantidade de transações na mensagem.
- Mudar o status HTTP dos endpoints.

## Hipóteses (a confirmar no código ou com o PO)

| # | Hipótese | Como confirmar |
|---|---|---|
| H1 | O tempo de resposta de hoje é aceitável. Não foi medido. | Medir uma exclusão no ambiente local, se necessário. |
| H2 | A tela de categorias já tem um jeito de mostrar erros devolvidos pela API. | Ler o código do Web (D2, passos 3 e 4). |
| H3 | O usuário consegue apagar ou mover transações pela edição, o que torna a orientação da mensagem possível de seguir. | Ler o código do Web e da API de transações. |
| H4 | Uma transação criada **ao mesmo tempo** que a exclusão pode escapar da verificação. O comportamento não foi definido. | Decidir no D2 (mapa de exemplos) ou D6 (design). |
| H5 | Transações sem data de pagamento (`PaidOrReceivedAt` vazia) também contam como "em uso". Inferido de "qualquer transação". | Confirmar com o PO. |
