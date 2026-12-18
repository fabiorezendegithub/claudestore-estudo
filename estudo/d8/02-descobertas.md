# D8 — Descobertas durante a implementação

Registro de tudo o que a implementação mostrou e que a spec, o design ou o tasks.md não diziam. Nenhuma descoberta até aqui contradiz a especificação.

| # | Descoberta | Onde apareceu | Efeito | Decisão |
|---|---|---|---|---|
| 1 | O corpo vazio na resposta de exclusão faz o `CategoryHandler` do Web lançar `JsonException`, como o design previa (era "não verificado"). | Tarefa 2.5 (teste passou) | Confirma o comportamento legado que a tarefa 6.x vai tratar. | Sem ajuste. |
| 2 | `Response<T>` criado com código de falha tem `IsSuccess` falso. O defeito aparece só no objeto que volta do JSON (`Code` volta 200, `IsSuccess` verdadeiro). | Tarefa 2.4 | A caracterização fixa o defeito do objeto desserializado, não do original. | Sem ajuste; segue a decisão B1 (`Response<T>` não muda). |
| 3 | `IResult` não expõe o status HTTP. Os testes do endpoint conferem o tipo de `TypedResults` e o `StatusCode` dele. | Tarefa 2.3 | Limitação dos testes de unidade do endpoint. | Aceita; o status real é conferido no roteiro manual. |
| 4 | `ClaudeStore.Tests` compila com referência ao `ClaudeStore.Web` (Blazor WebAssembly), sem bUnit. | Tarefa 1.3 | Resolve o item "não verificado" do design. | Sem ajuste. |
| 5 | `IFailureLog`, `FailureLog` e `EmailMask` ficaram na Api (`Common/Logging`), não no Core. | Tarefa 3.2a | Resolve o item "não verificado" do design: só a Api usa, e o Core roda no Web (WASM). | Registrado; o PO pode rever no Gate 3. |
| 6 | A data do registro de falha sai em ISO 8601 UTC (`2026-12-10T14:32:00.0000000Z`), e não no formato dos cenários ("10/12/2026 14:32 UTC"). | Tarefa 3.2a | O valor em UTC é o mesmo; a spec exige UTC, não um formato. | Aceita; rever se o PO quiser o formato dos cenários. |
| 7 | A expressão regular da máscara cobre e-mails comuns, mas não domínios com acento nem parte local entre aspas. | Tarefa 3.1 | Um e-mail incomum poderia passar sem máscara. | Limite conhecido; avaliar na revisão do Gate 3. |
| 8 | Os logs do EF Core não trouxeram e-mail com o banco parado (parâmetros aparecem como `'?'`); o cenário do bloqueio por 23503 ainda falta (1.2b). | Tarefa 1.2a | A mitigação 1.4 não é acionada por esta verificação. | Parcial; fechar na 1.2b. |
| 9 | Com o banco parado e com a categoria já excluída em outra aba, a tela anunciou sucesso nos dois casos, embora a API devolvesse 400. | Tarefa 2.1 (observado pelo desenvolvedor) | Confirma na prática a caracterização 2.6: a tela descarta o resultado. | É o defeito que a mudança corrige (grupo 6). |
| 10 | O claim `NameIdentifier` vem do padrão do Identity (sem fábrica de claims própria), por leitura da configuração; não foi lido em execução. | Tarefa 1.1 | A decisão E se sustenta por configuração. | Confirmar em execução nas tarefas 8.4 e 8.5. |
| 11 | `Microsoft.EntityFrameworkCore.Database.Connection` grava erro com o banco parado. | Tarefa 1.2a | Era "não verificado". | Entra na lista de categorias a observar se a 1.4 for acionada. |
| 12 | Sessão expirada: a API responde **302** para `/Account/Login` (e esse destino dá 404 sem corpo), não 401. Efeito no navegador não verificado. | Tarefa 1.5 | A 6.1 e a 7.9b não podem esperar 401; tratam qualquer status fora de 200, 409, 400 e 500 como resposta inesperada. | Registrado em `estudo/d8/05`; confirmar no navegador na 7.9b. |
| 13 | `ShowMessageBoxAsync` é método de `IDialogService` e dá para simular com Moq; o `async void` do botão é testável com um `Renderer` mínimo. | Tarefa 2.7 | Resolve o item "não verificado" do design; a tarefa 6.3 pode ser guiada por teste de unidade. | Registrado em `estudo/d8/06`. |
| 14 | Dúvida aberta: as duas requisições `DELETE` por exclusão vistas no HAR dos casos de falha (observação 3 de `estudo/d8/03`). | Tarefas 2.1 e 2.7 | Pode ser artefato do HAR ou pedido duplicado. | Contar no F12 ou no Playwright (grupo 7). |
