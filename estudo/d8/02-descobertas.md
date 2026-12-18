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
| 8 | Os logs do próprio EF Core continuam sem máscara. | Tarefas 1.2a e 1.4 | Pendente das verificações com Docker. | Aberto. |
