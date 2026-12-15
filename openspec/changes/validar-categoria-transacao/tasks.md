# Tasks

## 1. Validação da categoria no handler

- [x] 1.1 Criar em `TransactionHandler` um método privado que informa se existe uma categoria com o `Id` e o `UserId` da request, e verificar que `dotnet build ClaudeStore.sln` compila sem erros
- [x] 1.2 Em `CreateAsync`, chamar o método antes da inversão de sinal e devolver `Response` de código 404 com "Categoria não encontrada" sem gravar, e verificar pela leitura do código que os três cenários de criação da especificação são atendidos
- [x] 1.3 Em `UpdateAsync`, chamar o método depois de localizar a transação e devolver 404 com "Categoria não encontrada" sem alterar a transação, e verificar pela leitura do código que os três cenários de edição e o cenário de resposta idêntica são atendidos

## 2. Conferência

- [x] 2.1 Rodar `dotnet build ClaudeStore.sln` e `openspec validate validar-categoria-transacao --strict` e verificar 0 erros em ambos
- [x] 2.2 Conferir que nenhum arquivo fora de `TransactionHandler.cs` foi alterado com `git diff --stat`

## Workflow follow-up

- Automatizar os cenários da especificação quando existir projeto de testes (D9).
- Arquivar a mudança depois da revisão e do aceite.
