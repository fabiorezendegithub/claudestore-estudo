# Design

## Context

Motivação e escopo: ver `proposal.md`. Requisitos: ver `specs/categorias/exclusao-de-categoria/spec.md`.

Estado atual, conferido no código em 22/12/2026:

- `CategoryHandler.DeleteAsync` (Api) produz o bloqueio em **dois** pontos, e os dois usam `BlockedMessage(category.Title)`:
  1. **Checagem prévia:** `AnyAsync` em `Transactions`, com `CategoryId` e `UserId`. Só diz se existe lançamento.
  2. **Recusa do banco:** `catch (DbUpdateException)` com `ForeignKeyViolation.IsForeignKeyViolation` (SqlState `23503` ou `23001`), quando um lançamento surge entre a checagem e o `DELETE`.
- `ListCategoriesPage.OnDeleteAsync` (Web) mostra `result.Message` no 409, e o `CategoryHandler` do Web repassa a `Message` do corpo. O texto só existe na API.
- A mudança arquivada decidiu usar "existência, não contagem" (`openspec/changes/archive/2026-12-22-impedir-exclusao-categoria-com-lancamentos/design.md`, decisão F) e deixou a quantidade fora do escopo. Esta mudança revê os dois pontos. O arquivo da mudança anterior não é editado.
- As ADRs 0001 a 0004 continuam valendo. Nenhuma ADR nova é necessária.

## Goals / Non-Goals

**Goals:**

- Informar a quantidade certa nos dois pontos que produzem o bloqueio, sem nunca informar 0.
- Manter o resultado do pedido (409) quando a quantidade não puder ser confirmada.

**Non-Goals:**

- Garantir que a quantidade ainda valha quando o usuário lê a mensagem (decisão C).
- Mudar `ICategoryHandler`, `Response<T>`, o endpoint, o Web ou o banco.

## Decisions

### A. Checagem prévia por contagem

- **Decisão:** trocar o `AnyAsync` por um `CountAsync` com o mesmo filtro (`CategoryId` e `UserId`). Maior que 0 é bloqueio com a quantidade; 0 segue para a exclusão.
- **Motivo:** uma única consulta decide o bloqueio e fornece o número, então os dois nunca se contradizem.
- **Alternativa descartada:** manter o `AnyAsync` e contar depois, só no bloqueio. Evita contar tudo, mas abre uma janela entre as duas consultas em que a contagem pode dar 0.
- **Falha nesta contagem:** continua sendo falha inesperada (500 com registro de falha), como hoje.

### B. Nova contagem depois da recusa do banco

- **Decisão:** no `catch` da violação de FK, contar de novo com o mesmo filtro. A checagem prévia deu 0, então o número dela não serve.
- **A nova contagem precisa do próprio `try/catch`.** Uma exceção lançada dentro de um `catch` não é capturada pelo `catch (Exception)` seguinte do mesmo `try`: ela sairia do handler, sem o `Response` padrão e, em Development, possivelmente com detalhe técnico.
- **Se a nova contagem der 0 ou falhar (confirmado pelo PO em 22/12/2026):** responder 409 com o texto atual, sem número, e sem registro de falha.

| Alternativa | Por que não é a recomendada |
|---|---|
| Informar "1 lançamento" como mínimo | Pode ser falso quando a contagem deu 0 |
| Tentar excluir de novo quando der 0 | Muda o resultado do pedido e pode repetir a recusa |
| Responder 500 quando a contagem falhar | Hoje esse caso é 409; o banco já recusou por haver lançamento, então o motivo é conhecido |
| Responder 409, mas gerar registro de falha | Contraria o cenário vigente "Bloqueio não gera registro de falha" |

- **Quando a contagem dá 0:** (1) o lançamento saiu da categoria logo depois da recusa; ou (2) a categoria só tem lançamentos de outro usuário. O caso 2 contraria a regra estrutural do vocabulário e é a hipótese H6 já aceita. Hoje ele também termina em 409 com o texto sem número, portanto não há mudança.
- **Consequência aceita:** a falha da nova contagem não fica no registro de falha. O EF Core costuma gravar o próprio `Error` (**não verificado** para este caso).

### C. O que a quantidade promete

- **Decisão:** a quantidade é a encontrada pelo servidor durante o pedido. Se lançamentos forem registrados, movidos ou excluídos depois, a mensagem já mostrada não muda; um novo pedido traz o número atualizado (cenário "Novo pedido informa a quantidade atualizada").
- **Alternativa descartada:** travar a categoria ou atualizar a mensagem na tela. O custo não se justifica para um texto de orientação.
- **Confirmado pelo PO em 22/12/2026:** essa promessa basta.

### D. Montagem do texto

- **Decisão:** `BlockedMessage` recebe o nome e a quantidade opcional: 1 usa o singular; 2 ou mais, o plural; ausente, 0 ou negativo, o texto sem número. Assim "0 lançamentos" é impossível por construção. O método passa de `private` a `internal` para ter teste de unidade (o `InternalsVisibleTo` para `ClaudeStore.Tests` já é usado pelo teste do endpoint).
- **Formato do número (confirmado pelo PO em 22/12/2026):** algarismos sem separador de milhar ("1000 lançamentos"), que é a leitura literal de `{n}`.
- **`{nome}`, e não `{título}`:** o pedido escreve `{título}`, mas o vocabulário define "nome da categoria" e proíbe "título". Só o nome do espaço reservado muda; o texto mostrado é o pedido.

### E. Compatibilidade

- **API nova com Web antigo** (aba aberta ou cache): o Web já mostra a mensagem da API no 409, então aparece o texto novo.
- **Web novo com API antiga:** não há Web novo nesta mudança.
- Um cliente que compare o texto exato de `message` quebraria. No repositório, só os testes e os roteiros do D10 fazem isso. O sinal estável para clientes é o status 409.

### Estratégia de testes por nível

| Nível | O que cobre |
|---|---|
| Unidade (`dotnet test`) | `BlockedMessage`: ausente, 0, 1, 2 e 1000. Tela: repassa sem alterar a mensagem recebida no 409 |
| Contrato (`dotnet test`, banco InMemory) | Texto exato com 1, 2 e 3 lançamentos; filtro por dono e categoria; novo pedido; recusa simulada do banco com nova contagem igual a 1, igual a 0 e com falha |
| Interface (`ClaudeStore.E2E`, Playwright) | Todo cenário novo ou alterado observável na tela, com o título exato do cenário |
| Roteiro manual (PostgreSQL do Docker) | Corrida real: a recusa do banco seguida da contagem que informa 1 |
| Carga | Não se aplica: não há requisito de desempenho |

Fora do Playwright, com motivo:

- "Lançamento registrado durante a exclusão entra na quantidade": a tela não controla o instante da recusa. Fica em contrato e no roteiro manual.
- "Lançamento que sai da categoria antes da contagem" e "Falha ao contar depois do bloqueio": exigem agir entre a recusa e a contagem. Ficam só em contrato, com a recusa simulada.
- "Bloqueio traz somente a mensagem de bloqueio": a tela não mostra o corpo da resposta. Fica em contrato.

O InMemory não aplica FK. Por isso o contrato simula a recusa com um interceptador:

- O teste atual da recusa cria a categoria **sem** lançamentos. Com esta mudança, ele passa a exercitar a contagem igual a 0, e não o "1 lançamento".
- Para a contagem igual a 1, o interceptador precisa inserir um lançamento, por outro escopo da fábrica, antes de lançar a exceção.
- Para a falha da contagem, o teste não descarta o contexto (candidato inicial, não testado: a exceção seria outra e uma consulta já preparada poderia não falhar). A ação registra 1 lançamento e troca, no contexto do pedido, `Transactions` por um `DbSet` simulado (Moq) que lança "Connection refused". Se a contagem não falhasse, a mensagem traria "1 lançamento"; o teste também confere que a consulta simulada foi chamada.

### Testes que hoje afirmam o texto antigo

| Arquivo | Onde | O que muda |
|---|---|---|
| `ClaudeStore.Tests/Contrato/DeleteCategoryContratoTests.cs` | auxiliar `MensagemDeBloqueio` (linha 34); usos nas linhas 49, 64, 80, 396, 410 e 432 | Recebe a quantidade: 1 (49, 64, 80) e 3 (396, 410). A linha 432 fica com o texto sem número |
| `ClaudeStore.Tests/ListCategoriesPageOnDeleteAsyncTests.cs` | constante `BloqueioMensagem` (linha 37) | Texto com quantidade |
| `ClaudeStore.E2E/Infra/E2ETestBase.cs` | auxiliar `BlockedMessage` (linha 29) | Recebe a quantidade |
| `ClaudeStore.E2E/Categorias/BloqueioDaExclusaoTests.cs` | linhas 32, 45, 58 e 104 | 3 lançamentos (32, 45, 58) e 1 (104) |
| `ClaudeStore.E2E/Categorias/PedidoRepetidoTests.cs` | linha 104 | 3 lançamentos |
| `ClaudeStore.E2E/Categorias/ExclusaoConcluidaTests.cs` | `BlockedFragment` (linha 14; usos em 40, 97 e 120) e linha 39 | **Asserções de ausência**, ver abaixo |
| `ClaudeStore.E2E/Falhas/ContainersParadosTests.cs` | linha 73 | **Asserção de ausência**, ver abaixo |

**Asserções de ausência:** esses testes verificam que o texto antigo **não** aparece. Sem ajuste, continuariam passando mesmo que a mensagem nova aparecesse. Devem procurar o trecho comum às três formas: "Não é possível excluir a categoria".

`estudo/d10/roteiro-8.1-bloqueio.ps1` e `roteiro-8.4-corrida.ps1` também afirmam o texto antigo e sobrescrevem o próprio resultado. São evidência do D10: não são editados nem rodados de novo.

### Trechos legados sem testes

- `DeleteAsync` tem testes de contrato para os dois pontos do bloqueio; não precisa de caracterização nova.
- O filtro por `UserId` da checagem prévia não tem teste em que a categoria do dono tenha também um lançamento de outro usuário. A tarefa 2.1 cobre isso antes da troca da consulta.

## Risks / Trade-offs

- [Exceção na nova contagem escapa do handler] → `try/catch` próprio e teste de contrato da falha.
- [Teste de ausência que passa sem verificar nada] → trocar o trecho procurado junto com o texto (tarefa 4.2).
- [Categoria com muitos lançamentos deixa a contagem mais lenta] → há índice em `CategoryId`; sem meta de tempo e não medido (H1). Rever se surgir reclamação.
- [Contagem depois da recusa não exercitada em banco real pelos testes automáticos] → roteiro manual da corrida no PostgreSQL 16 do Compose. O `23001`, do PostgreSQL 18, continua coberto só por unidade.
- [Quantidade desatualizada ao ser lida] → aceito (decisão C).

## Migration Plan

- Sem migration e sem ordem obrigatória entre API e Web. Implantar com `docker compose up --build -d`.
- Reversão: voltar a versão anterior da API. Nenhum dado muda.

## Open Questions

- **Base legal (LGPD) para informar ao dono a quantidade dos próprios lançamentos:** em aberto. Provável: execução de contrato, por ser função do serviço pedido pelo titular. Responsável: encarregado de dados. Não muda a especificação nem as tarefas: nada novo é guardado, registrado em log ou mostrado a terceiros.

As confirmações do PO (decisões B, C e D) não ficam aqui porque podem mudar a especificação: são a tarefa 1.1, antes de qualquer código.
