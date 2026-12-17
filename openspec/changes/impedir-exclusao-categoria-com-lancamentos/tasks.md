# Tasks

Cada tarefa cabe em até meio dia. Testes de caracterização vêm antes de alterar cada trecho legado (ver `design.md`, "Trechos legados sem testes"). Nomes de teste no padrão `Metodo_Condicao_Resultado`, com condição e resultado em português, e asserções com o `Assert` do xUnit.

## 1. Preparação e verificações

- [ ] 1.1 Verificar se o cookie de login traz o identificador numérico do usuário no claim `NameIdentifier` (login pelo Swagger e leitura dos claims, ou leitura da configuração do Identity); registrar a evidência em `estudo/`. Se não trouxer, parar e rever a decisão E com o PO
- [ ] 1.2 Verificar se os logs do EF Core (nível `Error`) mostram, numa falha de banco, texto da exceção com endereço de e-mail; registrar em `estudo/` e propor a mitigação (por exemplo, nível da categoria `Microsoft.EntityFrameworkCore.Database.Command`) ao PO
- [ ] 1.3 Adicionar a `ProjectReference` de `ClaudeStore.Tests` para `ClaudeStore.Web` e verificar que `dotnet build` e `dotnet test` passam (não verificado se compila sem bUnit)
- [ ] 1.4 Obter do PO a decisão sobre o desvio da regra Playwright do `config.yaml` (ver `design.md`, Estratégia de testes); se exigir Playwright, pedir confirmação para o pacote e acrescentar as tarefas

## 2. Caracterização dos trechos legados (antes de alterar)

- [ ] 2.1 Roteiro manual de caracterização de `CategoryHandler.DeleteAsync` (Api) contra o PostgreSQL do Docker: categoria vazia excluída (200), categoria inexistente (400 com "Categoria não encontrada"), categoria com lançamentos excluída **com** os lançamentos (`CASCADE`), e a FK `FK_Transaction_Category_CategoryId` com `ON DELETE CASCADE`; evidência em `estudo/`
- [ ] 2.2 Mudar só a visibilidade de `DeleteCategoryEndpoint.HandleAsync` (de `private` para `internal` com `InternalsVisibleTo` para `ClaudeStore.Tests`, ou `public`), sem alterar comportamento; verificar com `dotnet build`
- [ ] 2.3 Testes de caracterização de `DeleteCategoryEndpoint.HandleAsync`: sucesso vira 200; 404 e 500 do handler viram 400; `UserId` vem de `user.Identity?.Name`
- [ ] 2.4 Testes de caracterização de `Response<T>`: o `Code` não sobrevive à ida e volta no JSON e `IsSuccess` fica verdadeiro
- [ ] 2.5 Testes de caracterização de `Web CategoryHandler.DeleteAsync` com `HttpMessageHandler` simulado: lê o corpo em qualquer status; sem corpo devolve `Response` com código 400
- [ ] 2.6 Testes de caracterização de `ListCategoriesPage.OnDeleteAsync` com Moq de `ICategoryHandler` e `ISnackbar`: remove da lista e anuncia "excluída" qualquer que seja o resultado; no `catch` mostra `ex.Message`

## 3. Registro de falha (E2)

- [ ] 3.1 Testes e função de máscara de e-mail: os cenários "E-mail no erro completo é substituído por \"***\"", "Cada e-mail do erro completo é substituído", "Erro sem e-mail é registrado sem alteração" e "Texto do erro com nome e valor é mantido"
- [ ] 3.2 Testes e implementação da interface de registro de falha (nome sugerido `IFailureLog`) com `ILogger` simulado: data e hora em UTC, identificador da categoria, identificador do usuário, erro completo com exceções internas e rastreamento de pilha mascarado; a exceção nunca é passada como objeto ao `ILogger`; nenhum campo próprio com nome da categoria ou valor do lançamento
- [ ] 3.3 Registrar a implementação com `AddTransient` em `BuilderExtension`; verificar com `dotnet build`

## 4. Banco: FK `Restrict` (A2)

- [ ] 4.1 **Pedir confirmação ao usuário** antes de criar a migration (`CLAUDE.md`). Sem a confirmação, não seguir com 4.2
- [ ] 4.2 Trocar `DeleteBehavior.Cascade` por `Restrict` em `CategoryMapping` e `TransactionMapping` e criar a migration nova com `[DbContext]` e `[Migration]`, `Up` para `Restrict` e `Down` de volta para `Cascade`, com o snapshot atualizado; verificar com `dotnet build`
- [ ] 4.3 Subir com `docker compose up --build` e conferir no banco que a FK passou a `RESTRICT`; evidência em `estudo/`

## 5. API: handler e endpoint (A2, C1, E2, F1)

- [ ] 5.1 Acrescentar a `DeleteCategoryRequest` a propriedade do identificador numérico do usuário e preenchê-la no endpoint a partir do claim verificado em 1.1; teste de unidade com `ClaimsPrincipal` montado
- [ ] 5.2 `CategoryHandler.DeleteAsync` (Api): busca por `Id` e `UserId` antes da checagem; `AnyAsync` de lançamentos do dono; bloqueio com 409 e a mensagem de bloqueio; 400 "Categoria não encontrada"; 200 na exclusão concluída; violação `23503` vira bloqueio sem registro de falha; 500 com texto fixo, sem `ex.Message`, `Errors` nulo e chamada ao registro de falha; verificar com `dotnet build`
- [ ] 5.3 Endpoint: `switch` explícito 200, 409, 400, 500 (outro código vira 500) e `.Produces` com 409, 400 e 500; ajustar os testes de 2.3 ao novo comportamento e cobrir os cenários de "Status da resposta da exclusão", "Resposta idêntica para categoria inexistente e de outro usuário" e "Resposta da exclusão sem detalhe técnico" com `ICategoryHandler` simulado

## 6. Web (B1, D1)

- [ ] 6.1 `Web CategoryHandler.DeleteAsync`: `Response` com o status HTTP e a `Message` do corpo para 200, 409, 400 e 500; exceção para 401, status inesperado, corpo ilegível e falha de comunicação; ajustar os testes de 2.5 e cobrir cada caso
- [ ] 6.2 `ListCategoriesPage.OnDeleteAsync`: decisão pelo status, mensagem genérica de falha montada com o nome da categoria no 500 e no `catch`, sem `ex.Message`; ajustar os testes de 2.6 e cobrir "Anúncio de exclusão somente quando ela ocorreu", "Mensagem de bloqueio com motivo e orientação", "Mensagem genérica na falha inesperada" e "Mensagem genérica na falha de comunicação"
- [ ] 6.3 Pedido repetido: conjunto de ids em andamento em `OnDeleteAsync` (o id sai no `finally`) e botão desabilitado em `ListCategories.razor` enquanto o pedido está em andamento; testes de "Confirmação repetida durante a exclusão" e "Novo pedido depois que o anterior terminou"

## 7. Roteiro manual e evidências

- [ ] 7.1 Roteiro manual contra o PostgreSQL do Docker (Swagger ou `curl` e consulta SQL antes e depois), por requisito: "Bloqueio da exclusão de categoria com lançamentos" (1 lançamento antigo, sem data de pagamento, depósito futuro, categoria esvaziada), "Exclusão de categoria sem lançamentos", "Preservação dos lançamentos na exclusão de categoria" (valores intactos e lançamentos de outra categoria), "Somente o dono exclui a categoria" e "Resposta idêntica para categoria inexistente e de outro usuário" (dois usuários), "Recusa de pedido sem autenticação"; evidência em `estudo/`
- [ ] 7.2 Roteiro manual da corrida: excluir a categoria e registrar um lançamento nela ao mesmo tempo (duas sessões); conferir que o resultado é um dos dois finais aceitos e que nenhum lançamento foi excluído; evidência em `estudo/`
- [ ] 7.3 Roteiro manual da falha inesperada: banco parado durante o pedido; conferir 500 sem detalhe técnico na resposta, mensagem genérica na tela e registro de falha no log da API com data e hora em UTC, identificadores e e-mails trocados por `***`; evidência em `estudo/`
- [ ] 7.4 Roteiro manual da interface no navegador (`http://localhost:5000`): mensagem de bloqueio, anúncio só na exclusão concluída, mensagem genérica com a API parada, botão desabilitado durante o pedido; evidência em `estudo/`

## 8. Documentação e finalização

- [ ] 8.1 Atualizar no `CLAUDE.md` a frase "qualquer falha do handler vira HTTP 400 (`BadRequest`)" para registrar a exceção da exclusão de categoria (200, 409, 400, 500) e o padrão de registro de falha (`docs/adr/0001-padrao-de-registro-de-falha.md`)
- [ ] 8.2 Registrar como demandas separadas: B2 (`docs/adr/0002-resultado-e-status-http-dos-handlers.md`) e o erro técnico mostrado como sucesso ao criar lançamento
- [ ] 8.3 Verificar a definição de finalizado: `dotnet build` com 0 erros, `dotnet test` passando, `openspec validate impedir-exclusao-categoria-com-lancamentos --strict` passando e diff sem segredo
