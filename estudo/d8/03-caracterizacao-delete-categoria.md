# D8 — Caracterização de `CategoryHandler.DeleteAsync` contra o Docker (tarefa 2.1)

Executada em 18/12/2026 contra o PostgreSQL do Docker (`claudestore-postgres`, banco `ClaudeStore`), com uma única conta de teste, antes de qualquer mudança no código de exclusão. Evidência do navegador (HAR), lida só nos campos método, URL, status e corpo; nenhum cookie, cabeçalho ou senha foi copiado. O volume de dados do Docker é descartável (recriado do zero nesta data).

## Resultados

| Passo | Situação | HTTP | Corpo (campos relevantes) | Conclusão |
|---|---|---|---|---|
| C1 | Categoria vazia | 200 | `message` "Categoria removida com sucesso", `code` 200 | Exclui direto (comportamento a preservar) |
| C2 | Categoria com 1 lançamento | 200 | igual ao C1, com `transactions: []` | Exclui a categoria **e apaga o lançamento sem aviso** |
| C3 | Contagem após C1 e C2 | n/a | de 4 categorias e 2 lançamentos para 2 categorias e 1 lançamento | CASCADE confirmado: o lançamento da categoria excluída sumiu; o outro (em outra categoria) ficou |
| D | Categoria inexistente (já excluída em outra aba) | **400** | `message` "Categoria não encontrada", `code` 404 | 404 do handler vira 400 no endpoint |
| E | Banco parado (`docker compose stop postgres`) | **400** | `message` "Não foi possível remover a categoria: An exception has been raised that is likely due to a transient failure.", `code` 500 | 500 do handler vira 400; a mensagem expõe `ex.Message` ao navegador |

Chave estrangeira antes de tudo: `FK_Transaction_Category_CategoryId`, `confdeltype = c` (`ON DELETE CASCADE`).

## Observações

1. O corpo de sucesso traz `userId` com o **e-mail** do usuário (`UserId` guarda `Identity.Name`). Reforça a decisão E: o registro de falha usa o identificador numérico.
2. Com o banco parado, a falha foi `57P01 terminating connection due to administrator command` (conexão do pool derrubada), e não "connection refused"; o EF Core a embrulhou em `InvalidOperationException` ("likely due to a transient failure"). O log da API traz a pilha completa com a exceção interna `PostgresException`.
3. **Não explicado, a verificar na tarefa 2.7:** nos dois HAR de falha (D e E) aparecem **duas** requisições `DELETE` para a mesma URL com 1 a 7 ms de diferença (a segunda sem corpo capturado); nos dois HAR de sucesso (C1 e C2) aparece uma só por exclusão. Pode ser artefato do HAR ou pedido duplicado do navegador ou da tela. Conferir na 2.7 contando as requisições `DELETE` por clique.
4. Os caracteres trocados nas mensagens ("n�o") apareceram só na leitura do HAR pelo terminal; a codificação da resposta da API não foi verificada.
