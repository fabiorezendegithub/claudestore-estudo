# D6 — Mapa de impacto técnico (passo 1)

**Mudança:** `openspec/changes/impedir-exclusao-categoria-com-lancamentos` (15 requisitos na spec).
**Método:** leitura do código, sem alterar nada. Tudo abaixo foi conferido nos arquivos citados; o que não foi, está marcado "não verificado".
No código a classe `Transaction` é o **lançamento** do negócio (ver `docs/vocabulario.md`).

## 1. Componentes afetados

| Camada | Arquivo | O que muda | Requisitos |
|---|---|---|---|
| Core | `ClaudeStore.Core/Responses/Response.cs` | `Code` não tem setter e o construtor do JSON fixa o padrão: no cliente o código se perde e `IsSuccess` é sempre verdadeiro. Precisa ser corrigido ou contornado. | Anúncio só quando concluída; mensagens; status |
| Core | `ClaudeStore.Core/Handlers/ICategoryHandler.cs` | Possível novo contrato de resultado (bloqueio x não encontrada x falha). A conferir. | Bloqueio; mensagens |
| Api | `ClaudeStore.Api/Handlers/CategoryHandler.cs` (`DeleteAsync`) | Contar lançamentos antes de remover; devolver bloqueio; parar de devolver `ex.Message`; registrar a falha. | Bloqueio; Exclusão sem lançamentos; Preservação; Sem detalhe técnico; Registro de falha; Sem dados pessoais |
| Api | `ClaudeStore.Api/Endpoints/Categories/DeleteCategoryEndpoint.cs` | Hoje toda falha vira `BadRequest` (400). Passa a mapear 200, 409, 400 e 500. Obter o identificador numérico do usuário (hoje só `user.Identity?.Name`, que é o e-mail). | Status da resposta; Somente o dono; Resposta idêntica; Sem autenticação |
| Api | `ClaudeStore.Api/Endpoints/Endpoint.cs` | Nada: o grupo `v1/categories` já tem `RequireAuthorization()`. | Sem autenticação |
| Api | `ClaudeStore.Api/Common/Api/BuilderExtension.cs` | Provável registro de serviço de registro de falha (não verificado onde). | Registro de falha |
| Web | `ClaudeStore.Web/Pages/Categories/ListCategories.razor.cs` (`OnDeleteAsync`) | Hoje ignora o resultado, remove da lista e mostra "excluída" sempre. Passa a ler o resultado, mostrar a mensagem certa e tratar exceção de comunicação com a mensagem genérica. | Anúncio; Mensagem de bloqueio; Genérica (falha inesperada e de comunicação); Pedido repetido |
| Web | `ClaudeStore.Web/Handlers/CategoryHandler.cs` (`DeleteAsync`) | Lê o corpo mesmo em erro; sem corpo ou com HTTP de erro cai em `Response(null, 400, ...)`. Precisa distinguir 409, 500 e falha de comunicação. | Mensagens; Falha de comunicação |
| Web | `ClaudeStore.Web/Pages/Categories/ListCategories.razor` | Botão de excluir chama `OnDeleteButtonClickedAsync` (`async void`). Controle de pedido em andamento fica aqui. | Pedido repetido |
| Banco | `ClaudeStore.Api/Data/Mappings/CategoryMapping.cs` e `TransactionMapping.cs` | Ambos declaram `OnDelete(DeleteBehavior.Cascade)`. | Preservação (corrida) |
| Banco | `ClaudeStore.Api/Migrations/20260630061332_InitialPostgres.cs` | FK `FK_Transaction_Category_CategoryId` com `ReferentialAction.Cascade`. Mudar o mapeamento sozinho não muda o banco já migrado. | Preservação |
| Banco | `ClaudeStore.Api/Migrations/AppDbContextModelSnapshot.cs` | Acompanha qualquer migration nova. | Preservação |

Não afetados: criar e editar categoria, relatórios (as views `vwGetIncomesByCategory` e `vwGetExpensesByCategory` fazem JOIN em `Category`, em `20260711000001_AddReportsViews.cs`), rotas de lançamento.

## 2. Dados

- Relação: `Category` 1 — N `Transaction`, por `Transaction.CategoryId` (`bigint`, obrigatório). Dono por `UserId` (`varchar(160)`, guarda o e-mail) nas duas tabelas.
- Comportamento atual: a exclusão apaga os lançamentos. A FK da migration aplicada é `ON DELETE CASCADE` (`InitialPostgres.cs`, linhas 76-81), e o mapeamento dos dois lados também diz `Cascade`. As migrations rodam na subida da API.
- Consulta de contagem (a fazer): lançamentos com `CategoryId == id` e `UserId == request.UserId` (spec H6: só o dono). Padrão já usado no projeto: `TransactionHandler.CategoryExistsAsync` (`ClaudeStore.Api/Handlers/TransactionHandler.cs`, linha 154), por Id e UserId.
- Índices existentes: `IX_Transaction_CategoryId` (migration inicial, linha 255). Não há índice em `Transaction.UserId` nem composto `(CategoryId, UserId)`. Para checar existência por categoria, o índice atual basta (H1: desempenho não medido).
- Corrida: com o `CASCADE` mantido, um lançamento criado entre a contagem e o `Remove` seria apagado. Sem nova tabela.
- Endereços de e-mail como dono: confirmado pelas colunas `UserId varchar`. O identificador numérico do usuário está em `ClaudeStore.Api/Models/User.cs` (`IdentityUser<long>`): como chegar nele a partir do pedido não foi verificado.

## 3. Integrações

- Web chama `DELETE v1/categories/{id}` (cookie, via `CookieHandler`) e a API devolve `Response<Category?>` em JSON.
- Hoje a API responde 200 (concluída) ou 400 (qualquer falha, inclusive "Categoria não encontrada"). O handler gera internamente 200, 404 e 500, mas o endpoint só testa `IsSuccess`.
- Onde o `Code` se perde: `Response<T>.Code` só tem getter e o construtor `[JsonConstructor]` usa `Configuration.DefaultStatusCode`. Ao desserializar no Web, o `Code` volta ao padrão e `IsSuccess` fica sempre verdadeiro.
- Vazamento: na falha, `DeleteAsync` devolve "Não foi possível remover a categoria: {ex.Message}" e a tela mostra `ex.Message` no `catch`.
- Status exigidos pela spec: 200, 409 (novo), 400, 500 (novo). Sem autenticação: continua como hoje (o grupo exige autorização).
- Log: a API não usa `ILogger` em nenhum handler. O registro de falha é capacidade nova (data e hora UTC, id da categoria, id numérico do usuário, erro completo com e-mails trocados por `***`).
- Falha de comunicação (servidor fora, sem conexão, sessão expirada): no Web aparece como exceção de `HttpClient` ou corpo ilegível. Não há tratamento de 401 no cliente (não verificado em `CookieHandler`).

## 4. Testes

- Existe: `ClaudeStore.Tests` (xUnit 2.9.3 e Moq 4.21.0, referencia Core e Api). Um único teste: `DateTimeExtensionsTests.GetLastDay_FevereiroDeAnoBissexto_RetornaDia29`. Nenhum teste de handler, endpoint ou tela.
- Trechos legados sem teste que serão tocados (pedem teste de caracterização antes): `CategoryHandler.DeleteAsync` (Api), `DeleteCategoryEndpoint.HandleAsync`, `Response<T>` (serialização do `Code`), `Web CategoryHandler.DeleteAsync`, `ListCategoriesPage.OnDeleteAsync`.
- Dá para testar com xUnit e Moq: lógica do handler da API (exige `AppDbContext`; não há pacote InMemory nem Sqlite no projeto de testes, então isso depende de decisão ou de isolar a consulta em interface; não verificado se há provider disponível); `Response<T>` com `System.Text.Json` (ida e volta do `Code`); `Web CategoryHandler` com `HttpMessageHandler` simulado; `ListCategoriesPage` com `Moq` de `ICategoryHandler`, `ISnackbar` e `IDialogService` (a classe usa propriedades `[Inject]` públicas; o `async void` do diálogo é difícil de testar, mas `OnDeleteAsync` é público).
- Não dá para testar só com xUnit e Moq: a corrida (precisa de PostgreSQL real, concorrência) e o efeito real do `CASCADE` (migration no banco). Registro de falha: depende da forma escolhida.
- `dotnet test` roda hoje só esse teste (CLAUDE.md da raiz: build e test são parte da definição de finalizado).

## 5. Pontos de decisão para o design.md

1. **Onde fica a regra de bloqueio:** só no handler da API, na FK do banco, ou nos dois.
2. **Cascade do banco:** manter, ou trocar por `Restrict`/`NoAction` com migration nova, dado que mudar só o mapeamento não altera o banco já aplicado.
3. **Corrida (H4):** como impedir que um lançamento criado durante a exclusão seja apagado (transação, restrição no banco ou outra forma).
4. **Como o handler comunica o resultado:** o `Response` atual não separa bloqueio, não encontrada e falha de forma que sobreviva ao JSON.
5. **Correção do `Response<T>`:** o `Code` se perde na desserialização, e a escolha vale para todos os handlers do Web.
6. **Mapeamento de status no endpoint:** como traduzir resultado em 200, 409, 400 e 500 só para a exclusão de categoria, sem mudar os outros endpoints.
7. **Como o Web recebe e mostra a mensagem:** onde a mensagem de bloqueio e a genérica são montadas (API ou tela) e como o nome da categoria entra nelas.
8. **Falha de comunicação no Web:** como distinguir pedido não processado de resposta processada, inclusive 401 por sessão expirada.
9. **Registro de falha:** a API não tem `ILogger`; falta definir mecanismo, destino e formato dos campos.
10. **Substituição de e-mails por `***`:** onde acontece e como garantir que todo o erro completo passa por ela.
11. **Identificador numérico do usuário:** o endpoint só tem o e-mail (`user.Identity?.Name`); como obter o id sem expor e-mail.
12. **Pedido repetido:** como o ponto de uso evita o segundo pedido (estado na tela) e o que `async void` faz com isso.
13. **Reversão e implantação:** como desfazer a migration, se houver, e como ficam dados e versões ao subir.
14. **Estratégia de testes:** como testar o handler sem provider de banco no projeto de testes e quais testes de caracterização vêm antes.
15. **Consulta de contagem:** existência ou contagem, e a escolha do filtro (só `UserId` do dono, H6).

## 6. Diagrama C4 (contêiner)

```mermaid
C4Container
    title ClaudeStore - exclusão de categoria (D6)
    Person(user, "Usuário", "Dono das categorias e lançamentos")
    System_Boundary(cs, "ClaudeStore") {
        Container(web, "Web", "Blazor WebAssembly, MudBlazor", "ListCategories.razor.cs e Web CategoryHandler. MUDA: ler resultado, mensagens, pedido repetido")
        Container(api, "API", "Minimal API .NET 10, EF Core", "DeleteCategoryEndpoint e Api CategoryHandler. MUDA: bloqueio, status 409/500, sem texto de exceção, registro de falha")
        ContainerDb(db, "PostgreSQL", "Npgsql", "Category 1-N Transaction. FK com CASCADE. MUDA (decisão): FK e migration")
    }
    Rel(user, web, "Usa", "HTTP, porta 5000")
    Rel(web, api, "DELETE v1/categories/{id}", "JSON, cookie, porta 5500. Response perde o Code (Core)")
    Rel(api, db, "Conta lançamentos e exclui", "EF Core / SQL")
```
