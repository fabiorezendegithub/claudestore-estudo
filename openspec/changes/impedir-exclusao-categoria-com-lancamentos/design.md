# Design

## Context

Motivação e escopo: ver `proposal.md` (Why e What Changes). Requisitos: ver `specs/categorias/exclusao-de-categoria/spec.md`. Termos: ver `docs/vocabulario.md`.

Estado atual relevante:

- A exclusão de categoria apaga os lançamentos em cascata no banco (`ON DELETE CASCADE` na migração aplicada).
- O endpoint de exclusão converte qualquer falha em HTTP 400 e devolve o texto da exceção.
- A tela de categorias anuncia "excluída" sem ler o resultado. No cliente, `IsSuccess` é sempre verdadeiro porque `Code` se perde na desserialização.
- Categorias e lançamentos guardam o e-mail do usuário como dono. O registro de falha exige o identificador numérico interno.
- A API não tem registro de erro (`ILogger`) hoje. O projeto não tem projeto de teste.

Este documento ainda não tem decisões de arquitetura. Elas ficam para o D6.

Hipóteses aceitas conscientemente:

- **H1, desempenho (não medido):** o tempo de resposta atual basta, segundo o PO. A checagem de lançamentos acrescenta uma consulta por exclusão. Não há meta numérica.
- **H4, corrida (a resolver no D6):** um lançamento registrado enquanto o pedido de exclusão está em andamento não pode ser excluído. Os dois finais aceitos estão no cenário da especificação. Como garantir isso é decisão do D6.
- **H6, dados existentes obedecem à regra de dono:** os dados atuais obedecem à regra estrutural "o dono de um lançamento é o mesmo dono da categoria a que o lançamento pertence". O PO confirmou que não há lançamento antigo em categoria de outro usuário, e a validação do D1 impede novos casos. Por isso o bloqueio considera só os lançamentos do dono.
- **H7, guarda do registro de falha:** o registro de falha não é apagado por enquanto, sem prazo definido.
- **H8, base legal (em aberto):** a base legal (LGPD) para guardar o identificador do usuário no registro de falha não foi definida. O encarregado de dados deve confirmar.
