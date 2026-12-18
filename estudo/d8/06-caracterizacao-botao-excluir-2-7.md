# D8 — Caracterização de `OnDeleteButtonClickedAsync` e do botão de excluir (tarefa 2.7)

Registro de 18/12/2026.

## O que foi verificado

- `ShowMessageBoxAsync` é método da própria `IDialogService` (MudBlazor 9.4.0, três sobrecargas, retorno `Task<bool?>`): **simulável com Moq**. A caracterização é teste de unidade (`ClaudeStore.Tests/ListCategoriesPageOnDeleteButtonClickedAsyncTests.cs`), 42 testes passando no total.
- Cancelar (resposta `false` ou `null`): o handler não é chamado, a lista fica intacta e nenhum aviso é mostrado.
- Confirmar: `Handler.DeleteAsync` é chamado uma vez com o id da categoria, a categoria sai da lista, a tela anuncia "Categoria X excluída" e só depois o `StateHasChanged` é executado (o teste espera a segunda renderização).
- Lição do teste: `OnInitializedAsync` da página chama `Handler.GetAllAsync` ao renderizar; sem configurar esse método no mock, a página mostra um erro no snackbar (a primeira versão do teste falhou por isso).

## Pela leitura do código (não verificado em execução)

- O botão de excluir (`MudIconButton` em `ListCategories.razor`) não tem `Disabled` nem estado de ocupado: continua habilitado durante a exclusão.
- Dois cliques rápidos podem abrir dois diálogos; confirmando os dois, `OnDeleteAsync` roda duas vezes e saem dois `DELETE`, sem guarda de id em andamento. É o que a tarefa 6.3 corrige.

## Em aberto

- Contagem real de requisições `DELETE` por clique no navegador (a dúvida das duas requisições vista no HAR das falhas, observação 3 de `estudo/d8/03`). Conferir no F12 ou no Playwright (grupo 7).
