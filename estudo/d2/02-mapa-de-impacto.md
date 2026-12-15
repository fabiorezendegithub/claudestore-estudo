# D2 — Mapa de impacto preliminar

**Demanda:** impedir a exclusão de categoria que tem transações.
**Método:** leitura do código com `/openspec-explore`, sem alterar arquivos.

## Fluxo atual da exclusão

```
 TELA (Blazor)                    API                          BANCO
 ListCategories.razor.cs          DeleteCategoryEndpoint       Category 1 --- N Transaction
   OnDeleteAsync                    -> CategoryHandler           FK com ON DELETE CASCADE
     |  (diálogo "irreversível")        .DeleteAsync              (CategoryMapping e
     v                                   - acha por Id+UserId      TransactionMapping)
 Web CategoryHandler.DeleteAsync         - Remove + SaveChanges
     |  DELETE v1/categories/{id}        - 404 se não achar
     +---------------------------->      - 500 se exceção
                                        (endpoint: falha = HTTP 400)
 Views de relatório fazem JOIN em Category (não são afetadas)
```

## Componentes tocados

| Camada | Arquivo | O que acontece hoje | O que a mudança toca |
|---|---|---|---|
| API | `ClaudeStore.Api/Handlers/CategoryHandler.cs` (`DeleteAsync`) | Busca a categoria por `Id` e `UserId`, remove e grava. | Passa a checar se há transações antes de remover e devolve o motivo e a orientação. |
| API | `ClaudeStore.Api/Endpoints/Categories/DeleteCategoryEndpoint.cs` | Converte qualquer falha em HTTP 400, com o corpo `Response`. | Provavelmente nada, porque o formato de resposta se mantém. |
| Tela | `ClaudeStore.Web/Pages/Categories/ListCategories.razor.cs` (`OnDeleteAsync`) | Ignora o resultado do `DeleteAsync`, remove a categoria da lista e mostra "excluída" sempre. | **Obrigatório:** ler o resultado e mostrar a mensagem de bloqueio. |
| Tela | `ClaudeStore.Web/Handlers/CategoryHandler.cs` (`DeleteAsync`) | Lê o corpo da resposta mesmo em erro. | Provavelmente nada. |
| Banco | `CategoryMapping.cs` e `TransactionMapping.cs` | `OnDelete(DeleteBehavior.Cascade)`: a exclusão apaga as transações. | Decisão de arquitetura (D6): manter o cascade com a checagem só no código, ou trocar por `Restrict` com migração. |

## Dados

- Entidades: `Category` (1) e `Transaction` (N), ligadas por `CategoryId`, obrigatório.
- As migrações rodam sozinhas na subida da API (`Program.cs`, `MigrateAsync`).
- Nenhuma tabela nova.

## Integrações e dependências

- As views de relatório (`vwGetIncomesByCategory`, `vwGetExpensesByCategory`) fazem `JOIN` com `Category` e não são afetadas.
- Rotas de transação (criar, editar e excluir) continuam como estão.
- A orientação "apague ou mova as transações antes" é viável: a edição de transação tem um seletor de categoria, e a lista de transações tem botão de excluir.

## Não afetados

Criação e edição de categoria, relatórios e as regras de transação.

## Riscos já identificados

1. **A tela mente hoje.** Sem corrigir o `OnDeleteAsync`, uma API que bloqueia seria ignorada e a tela diria "excluída".
2. **Corrida.** Se a checagem ficar só no código e o `CASCADE` continuar, uma transação criada entre a checagem e o `Remove` seria apagada.
3. **Sem testes.** O projeto não tem projeto de teste. A verificação depende do D9.
