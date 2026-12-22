# Proposal

## Why

Quando a exclusão de uma categoria recebe bloqueio, a mensagem diz que ela possui lançamentos, mas não diz quantos. O usuário não sabe se precisa excluir ou mover 1 lançamento ou 200 antes de tentar de novo.

**Origem da demanda:** decisão do PO em 22/12/2026, registrada no `study-log.md` (D11). A mudança `impedir-exclusao-categoria-com-lancamentos`, que criou a mensagem, deixou a quantidade fora do escopo e já foi arquivada; por isso esta é uma mudança nova.

## What Changes

- A mensagem de bloqueio passa a informar a quantidade de lançamentos da categoria:
  - com 1 lançamento: "Não é possível excluir a categoria {nome}: ela possui 1 lançamento. Exclua ou mova o lançamento antes."
  - com 2 ou mais: "Não é possível excluir a categoria {nome}: ela possui {n} lançamentos. Exclua ou mova os lançamentos antes."
- A quantidade considera só os lançamentos do dono naquela categoria.
- A quantidade também é informada quando o bloqueio vem de um lançamento registrado durante o pedido de exclusão.
- **Confirmado pelo PO em 22/12/2026:** se, nesse último caso, a quantidade não puder ser confirmada (a contagem dá 0 ou falha), o pedido continua recebendo bloqueio, com a mensagem atual, sem número. O sistema nunca informa "0 lançamentos". Ver `design.md`, decisão B.

Não mudam: quando há bloqueio, o status 409, as demais mensagens, o registro de falha e a preservação dos lançamentos. Não há mudança **BREAKING**: só o texto do campo `message` da resposta 409 muda.

### Fora do escopo

- Informar o período ou as datas dos lançamentos na mensagem.
- Listar os lançamentos da categoria ou oferecer um atalho para eles.
- Migration ou qualquer mudança no banco de dados.
- Devolver a quantidade num campo próprio da resposta.
- Mostrar a quantidade antes do pedido (na lista de categorias ou no diálogo de confirmação).
- Mover todos os lançamentos de uma vez.
- Meta de tempo de resposta (ver Impact).

## Capabilities

### New Capabilities

Nenhuma.

### Modified Capabilities

- `categorias/exclusao-de-categoria`:
  - "Mensagem de bloqueio com motivo e orientação" (alterado): a mensagem passa a trazer a quantidade, no singular ou no plural.
  - "Resposta da exclusão sem detalhe técnico" (alterado): o cenário que cita o texto exato da mensagem passa a trazer a quantidade.
  - "Mensagem de bloqueio sem quantidade confirmada" (novo, confirmado pelo PO em 22/12/2026): o que informar quando a quantidade não pode ser confirmada.

## Impact

- **API:** `ClaudeStore.Api/Handlers/CategoryHandler.cs` (`DeleteAsync` e `BlockedMessage`). O endpoint não muda.
- **Web:** nenhuma mudança de código. A tela já mostra no 409 a mensagem que vem da API.
- **Banco:** nenhuma migration. A checagem de existência vira contagem, com o mesmo filtro.
- **Dependências:** nenhum pacote novo.
- **Testes:** os testes de contrato, de unidade da tela e de interface que afirmam o texto antigo mudam (lista em `design.md`).
- **Documentação:** `docs/vocabulario.md` (definição de "mensagem de bloqueio" e termos novos).
- **Permissão:** sem mudança. Outro usuário continua recebendo "Categoria não encontrada", sem saber se há lançamentos nem quantos.
- **Desempenho:** contar lê todos os lançamentos da categoria, e não só o primeiro. Continua valendo a hipótese H1 da mudança arquivada: não há meta de tempo, e nada foi medido.
- **Dados pessoais (base legal em aberto):** a quantidade de lançamentos é informação sobre a vida financeira de um usuário identificado, mostrada só a ele. Nada novo é guardado. A base legal (LGPD) não foi definida; ver `design.md`, Open Questions.
