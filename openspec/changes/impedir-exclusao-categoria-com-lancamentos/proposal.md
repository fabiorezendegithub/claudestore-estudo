# Proposal

## Why

Hoje, quando o usuário exclui uma categoria, todos os lançamentos dela são apagados junto, sem aviso. O diálogo de confirmação fala em "ação irreversível", mas não menciona lançamentos. O usuário perde histórico financeiro sem perceber, e a perda não pode ser desfeita.

Evidências (levantadas no D2 e conferidas no código):

- A ligação entre lançamento e categoria apaga em cascata no banco. Isso vale para a migração já aplicada (`20260630061332_InitialPostgres`), e não só para o mapeamento.
- A tela de categorias ignora o resultado da exclusão e sempre anuncia "Categoria {nome} excluída", mesmo quando a exclusão falha (`ListCategories.razor.cs`, `OnDeleteAsync`).
- Em falha, a API devolve o texto da exceção na mensagem ("Não foi possível remover a categoria: {ex.Message}"), e a tela mostra ao usuário o texto técnico da exceção. Para suporte, hoje não existe registro do erro.

## What Changes

- Uma categoria com ao menos um lançamento, de qualquer data e de qualquer tipo, não pode mais ser excluída.
- No bloqueio, o usuário vê: "Não é possível excluir a categoria {nome}: ela possui lançamentos. Exclua ou mova os lançamentos antes." A categoria continua na lista e os lançamentos continuam intactos.
- Uma categoria sem lançamentos continua sendo excluída como hoje, depois do diálogo de confirmação atual, sem diálogo extra.
- Excluir uma categoria nunca exclui um lançamento.
- Categoria inexistente ou de outro usuário continua com "Categoria não encontrada", com ou sem lançamentos, e nada é anunciado como excluído.
- Qualquer outra falha (conexão, servidor, sessão expirada) mostra "Não foi possível excluir a categoria {nome}. Tente novamente em instantes." A categoria continua na lista.
- A exclusão de categoria deixa de devolver texto de exceção e passa a registrar o erro completo, com data e hora, identificador da categoria e usuário.
- Um pedido repetido de exclusão enquanto outro está em andamento não gera um segundo pedido nem a mensagem "Categoria não encontrada".
- A tela só anuncia "excluída" quando a exclusão aconteceu de fato.
- Decisão do PO: no bloqueio por lançamentos, a API responde HTTP 409 com a mensagem de bloqueio.
- Decisão do PO: na falha inesperada da exclusão, a API responde HTTP 500, sem detalhe técnico.
- Decisão do PO: os status 409 e 500 valem só para a exclusão de categoria e são uma exceção ao item "Mudar o status HTTP dos endpoints", listado como fora do escopo no D2. "Categoria não encontrada" continua como hoje (HTTP 400).

### Fora do escopo

- Mover todos os lançamentos de uma categoria para outra de uma vez.
- Confirmação extra ("Tem certeza?") para categoria vazia, e mudança no texto do diálogo atual ("irreversível").
- Arquivar ou desativar categoria como alternativa à exclusão.
- Mostrar a quantidade de lançamentos na mensagem de bloqueio.
- Código de referência na mensagem de falha.
- Tratamento de sessão expirada (redirecionar ao login). Nesta mudança, a sessão expirada só cai na mensagem genérica.
- O mesmo vazamento de texto de exceção nos outros métodos (criar, editar, consultar e listar categorias, e as rotas de lançamento). É demanda separada.
- **Defeito conhecido, demanda separada:** a tela de edição de lançamento pré-seleciona a primeira categoria da lista no lugar da categoria atual do lançamento. Ao salvar, o lançamento pode mudar de categoria sem o usuário perceber. Isso afeta a orientação "mova os lançamentos", mas não é tratado aqui.
- Exigência nova de tempo de resposta (ver H1 em Impact).

## Capabilities

### New Capabilities
- `categorias/exclusao-de-categoria`: regras de quando uma categoria pode ser excluída, o que o usuário vê em cada resultado (exclusão, bloqueio, não encontrada, falha) e a garantia de que nenhum lançamento é excluído junto.

### Modified Capabilities
<!-- Nenhuma. O projeto ainda não tem especificação vigente em openspec/specs/. -->

## Impact

- **API:** `ClaudeStore.Api/Handlers/CategoryHandler.cs` (`DeleteAsync`) e `ClaudeStore.Api/Endpoints/Categories/DeleteCategoryEndpoint.cs`. Hoje o endpoint converte qualquer falha em HTTP 400, inclusive "Categoria não encontrada".
- **Banco:** o `ON DELETE CASCADE` entre lançamento e categoria está na migração aplicada. Mudar só o mapeamento não altera o banco existente. Como tratar isso é decisão do D6.
- **Web:** `ClaudeStore.Web/Pages/Categories/ListCategories.razor.cs` (`OnDeleteAsync`) precisa considerar o resultado da exclusão. `ClaudeStore.Web/Handlers/CategoryHandler.cs` lê o corpo da resposta mesmo em erro.
- **Observação técnica (sem virar requisito):** `ClaudeStore.Core/Responses/Response.cs` perde o `Code` na desserialização. O construtor usado pelo JSON fixa o código padrão e `Code` não tem setter. Por isso, no cliente, `IsSuccess` é sempre verdadeiro. Isso afeta como a tela distingue sucesso, bloqueio e falha. A forma de resolver fica para o D6.
- **Registro de erro:** a API não usa `ILogger` hoje. O registro pedido é uma capacidade nova no projeto.
- **Dependências:** nenhum pacote novo previsto.
- **Testes:** o projeto não tem projeto de teste. Os cenários ficam escritos para automação no D9.
- **H1, desempenho (não medido):** o PO considera aceitável o tempo de resposta atual. A checagem de lançamentos acrescenta uma consulta por exclusão. Não há meta de tempo nesta mudança.
- **H4, corrida:** um lançamento criado ao mesmo tempo que a exclusão não pode ser apagado (invariante da especificação). Como garantir isso é decisão do D6.
