# Proposal

## Why

Hoje, quando o usuário exclui uma categoria, todos os lançamentos dela são apagados junto, sem aviso. O diálogo de confirmação fala em "ação irreversível", mas não menciona lançamentos. O usuário perde histórico financeiro sem perceber, e a perda não pode ser desfeita.

Evidências (levantadas no D2 e conferidas no código):

- A ligação entre lançamento e categoria apaga em cascata no banco. Isso vale para a migração já aplicada (`20260630061332_InitialPostgres`), e não só para o mapeamento.
- A tela de categorias ignora o resultado da exclusão e sempre anuncia "Categoria {nome} excluída", mesmo quando a exclusão falha (`ListCategories.razor.cs`, `OnDeleteAsync`).
- Em falha, a API devolve o texto da exceção na mensagem ("Não foi possível remover a categoria: {ex.Message}"). A tela não mostra esse texto, porque descarta o resultado; ela só mostra ao usuário o texto técnico (`ex.Message`) quando o próprio cliente lança exceção (por exemplo, sem conexão com a API). Para suporte, hoje não existe registro do erro.

## What Changes

- Uma categoria com ao menos um lançamento do seu dono, de qualquer data e de qualquer tipo, não pode mais ser excluída (bloqueio).
- No bloqueio, o usuário vê a mensagem de bloqueio: "Não é possível excluir a categoria {nome}: ela possui lançamentos. Exclua ou mova os lançamentos antes." A categoria continua na lista e os lançamentos continuam intactos.
- Uma categoria sem lançamentos continua sendo excluída como hoje, depois do diálogo de confirmação atual, sem diálogo extra.
- Excluir uma categoria nunca exclui um lançamento.
- Categoria inexistente ou de outro usuário continua com "Categoria não encontrada", com ou sem lançamentos, com resposta idêntica nos dois casos e nada anunciado como excluído.
- Pedido sem autenticação continua recusado, sem alterar dados.
- Falha inesperada (o pedido chega a ser processado pela API e falha, por exemplo o banco recusa a conexão): a API responde HTTP 500 sem detalhe técnico, gera registro de falha, e o usuário vê "Não foi possível excluir a categoria {nome}. Tente novamente em instantes." A categoria continua na lista.
- Falha de comunicação (o pedido não é processado: servidor indisponível, sem conexão, sessão expirada): o usuário vê a mesma mensagem genérica e a categoria continua na lista. Não há status exigido nem registro de falha.
- O registro de falha contém data e hora em UTC, identificador da categoria, identificador numérico interno do usuário (exemplo: 42) e erro completo. O erro completo é gravado inteiro, com cada endereço de e-mail substituído por "***". O registro não contém endereço de e-mail. Os campos próprios do registro não contêm nome da categoria nem valores de lançamentos; o texto do erro completo só tem os e-mails trocados.
- A exclusão de categoria deixa de devolver texto de exceção em qualquer resultado.
- Uma nova confirmação da exclusão da mesma categoria, no mesmo ponto de uso, antes da resposta ao pedido anterior, não gera um segundo pedido nem a mensagem "Categoria não encontrada".
- A tela só anuncia "excluída" quando a exclusão foi concluída.
- Decisão do PO: status da resposta na exclusão de categoria: 200 na exclusão concluída (como hoje), 409 no bloqueio, 500 na falha inesperada e 400 em categoria não encontrada (como hoje). Os status 409 e 500 valem só para a exclusão de categoria e são uma exceção ao item "Mudar o status HTTP dos endpoints", listado como fora do escopo no D2.

### Fora do escopo

- Mover todos os lançamentos de uma categoria para outra de uma vez.
- Confirmação extra ("Tem certeza?") para categoria vazia, e mudança no texto do diálogo atual ("irreversível").
- Arquivar ou desativar categoria como alternativa à exclusão.
- Mostrar a quantidade de lançamentos na mensagem de bloqueio.
- Código de referência na mensagem de falha.
- Tratamento de sessão expirada (redirecionar ao login). Nesta mudança, a sessão expirada é falha de comunicação e só mostra a mensagem genérica.
- Bloqueio por lançamento de outro usuário numa categoria (ver H6 em Impact).
- Evitar pedido repetido vindo de outra aba ou de outro aparelho. Só o mesmo ponto de uso é exigido.
- Prazo de guarda e apagamento do registro de falha (ver H7 em Impact).
- Resposta para identificador malformado na rota da exclusão (exemplo: texto no lugar de número).
- Status da resposta para pedido sem autenticação. Continua como hoje.
- O mesmo vazamento de texto de exceção nos outros métodos (criar, editar, consultar e listar categorias, e as rotas de lançamento). É demanda separada.
- **Defeito conhecido, demanda separada:** a tela de edição de lançamento pré-seleciona a primeira categoria da lista no lugar da categoria atual do lançamento. Ao salvar, o lançamento pode mudar de categoria sem o usuário perceber. Isso afeta a orientação "mova os lançamentos", mas não é tratado aqui.
- Exigência nova de tempo de resposta (ver H1 em Impact).

## Capabilities

### New Capabilities
- `categorias/exclusao-de-categoria`: regras de quando uma categoria pode ser excluída, o que o usuário vê em cada resultado (exclusão concluída, bloqueio, categoria não encontrada, falha inesperada, falha de comunicação), o status da resposta, o registro de falha e a garantia de que nenhum lançamento é excluído junto.

### Modified Capabilities
<!-- Nenhuma. O projeto ainda não tem especificação vigente em openspec/specs/. -->

## Impact

- **API:** `ClaudeStore.Api/Handlers/CategoryHandler.cs` (`DeleteAsync`) e `ClaudeStore.Api/Endpoints/Categories/DeleteCategoryEndpoint.cs`. Hoje o endpoint converte qualquer falha em HTTP 400, inclusive "Categoria não encontrada".
- **Banco:** o `ON DELETE CASCADE` entre lançamento e categoria está na migração aplicada. Mudar só o mapeamento não altera o banco existente. Como tratar isso é decisão do D6.
- **Web:** `ClaudeStore.Web/Pages/Categories/ListCategories.razor.cs` (`OnDeleteAsync`) precisa considerar o resultado da exclusão. `ClaudeStore.Web/Handlers/CategoryHandler.cs` lê o corpo da resposta mesmo em erro.
- **Observação técnica (sem virar requisito):** `ClaudeStore.Core/Responses/Response.cs` perde o `Code` na desserialização. O construtor usado pelo JSON fixa o código padrão e `Code` não tem setter. Por isso, no cliente, `IsSuccess` é sempre verdadeiro. Isso afeta como a tela distingue sucesso, bloqueio e falha. A forma de resolver fica para o D6.
- **Observação técnica (sem virar requisito):** o endpoint identifica o usuário por `user.Identity?.Name`, que é o e-mail, e é isso que as categorias e os lançamentos guardam como dono. O registro de falha exige o identificador numérico interno do usuário. Como obtê-lo é decisão do D6.
- **Registro de erro:** nenhum handler da API usa `ILogger` hoje; o único log é o `LogWarning` de `Program.cs`, no laço de nova tentativa da migração na inicialização. O registro de falha pedido é uma capacidade nova no projeto.
- **Permissão:** só o dono exclui a sua categoria. Categoria inexistente e categoria de outro usuário têm resposta idêntica, sem revelar que a categoria existe. Pedido sem autenticação é recusado.
- **Dados pessoais:** o registro de falha identifica o usuário só pelo identificador numérico interno. Não guarda endereço de e-mail (no erro completo, cada um é substituído por "***"). Os campos próprios não guardam nome da categoria nem valores de lançamentos. A resposta não traz detalhe técnico.
- **Dependências:** nenhum pacote novo em `ClaudeStore.Tests`. Os testes de interface (decisão do PO no D6) pedem o pacote `Microsoft.Playwright` num projeto separado, `ClaudeStore.E2E`, com confirmação do usuário (ver `design.md`, decisão G); o projeto fica fora da `ClaudeStore.slnx`. **Revisão (22/12/2026):** no D9, o PO aprovou em 21/12/2026 `Microsoft.AspNetCore.Mvc.Testing` e `Microsoft.EntityFrameworkCore.InMemory` (10.0.16) em `ClaudeStore.Tests` (`estudo/d9/01-confirmacoes.md`).
- **Testes:** o projeto `ClaudeStore.Tests` (xUnit e Moq) existe, mas só tem um teste. A estratégia por nível está no `design.md`; os testes de interface (Playwright) entram nesta mudança (decisão G). A automação com PostgreSQL real fica para o D9. **Revisão (22/12/2026):** a entrega inclui 24 testes de contrato (`ClaudeStore.Tests/Contrato/`, API em memória) e a linha `IsRelational()` no `Program.cs` (`study-log.md`, D9). O PostgreSQL real é exercitado pelos roteiros manuais e pelo E2E, não pelo `dotnet test`.
- **H1, desempenho (não medido):** o PO considera aceitável o tempo de resposta atual. A checagem de lançamentos acrescenta uma consulta por exclusão. Não há meta de tempo nesta mudança.
- **H4, corrida:** um lançamento criado ao mesmo tempo que a exclusão não pode ser apagado (invariante da especificação). Como garantir isso é decisão do D6.
- **H6, lançamentos de outro usuário (hipótese aceita pelo PO):** o bloqueio considera só os lançamentos do dono da categoria. O PO confirmou que não há dados antigos com lançamento em categoria de outro usuário, e a validação do D1 (mudança `validar-categoria-transacao`) impede novos casos. A política de FK sem cascata em dados financeiros está na `docs/adr/0004-fk-sem-cascata-em-dados-financeiros.md`.
- **H7, guarda do registro de falha (hipótese aceita pelo PO):** o registro de falha é guardado sem prazo, por decisão do PO no D6 (17/12/2026). O destino durável é demanda separada; ver `design.md` (H7).
- **H8, base legal do registro (em aberto):** a base legal (LGPD) para guardar o identificador do usuário no registro de falha não foi definida. Fica para o encarregado de dados confirmar.
