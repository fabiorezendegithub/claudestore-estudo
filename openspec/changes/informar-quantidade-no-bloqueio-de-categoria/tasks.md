# Tasks

Cada tarefa cabe em até meio dia. **[usuário]** marca o que o usuário roda ou decide. Nomes de teste no padrão `Metodo_Condicao_Resultado` e asserções com o `Assert` do xUnit (no E2E, também o `Expect` do Playwright). Sem pacote novo e sem migration.

## 1. Confirmações e vocabulário

- [x] 1.1 **[usuário]** Obter do PO as quatro confirmações: (1) 409 com a mensagem sem número quando a nova contagem der 0; (2) o mesmo quando ela falhar, sem registro de falha; (3) a quantidade vale para o momento do pedido; (4) número sem separador de milhar. Conferir: respostas registradas no `study-log.md` (D11). Se alguma for diferente, atualizar `design.md`, a especificação e estas tarefas antes de seguir
- [ ] 1.2 Atualizar `docs/vocabulario.md`: definição de "mensagem de bloqueio" com as três formas do texto; termos novos "quantidade de lançamentos" (número de lançamentos do dono numa categoria, encontrado durante o pedido de exclusão) e "quantidade não confirmada" (situação em que um lançamento registrado durante o pedido causa o bloqueio, mas a contagem seguinte dá 0 ou falha). Conferir: todos os termos das linhas "Regra:" do delta estão na página

## 2. API: quantidade na mensagem

- [ ] 2.1 Escrever o teste de contrato do filtro por dono, antes de mudar a consulta: categoria do usuário A com 3 lançamentos dele e 1 lançamento gravado direto no banco com outro `UserId`. Afirmar 409 por enquanto; a quantidade 3 entra na 2.3. Conferir: o teste passa com o código atual
- [ ] 2.2 Mudar `BlockedMessage` em `CategoryHandler` (Api) para receber a quantidade opcional, como `internal` (design, decisão D), com testes de unidade para ausente, 0, 1, 2 e 1000. Conferir: os cinco casos passam e nenhum texto contém "0 lançamentos" com quantidade 0
- [ ] 2.3 Trocar o `AnyAsync` por `CountAsync` com o mesmo filtro e passar a quantidade à mensagem (decisão A). No mesmo passo, ajustar `DeleteCategoryContratoTests`: auxiliar com quantidade, 1 nos testes das linhas 49, 64 e 80, 3 nos das linhas 396 e 410 e no teste da 2.1. Conferir: os testes de contrato passam
- [ ] 2.4 Acrescentar os testes de contrato: 2 lançamentos no plural; "Quantidade não inclui lançamentos de outra categoria nem de outro usuário"; "Novo pedido informa a quantidade atualizada" (de 3 para 4); "Quantidade confirmada não usa a mensagem sem número". Conferir: os quatro passam
- [ ] 2.5 Atualizar a constante de `ListCategoriesPageOnDeleteAsyncTests` para o texto com quantidade. Conferir: o teste do 409 passa sem mudança no código do Web

## 3. API: lançamento registrado durante a exclusão

- [ ] 3.1 Permitir que o interceptador de violação de FK dos testes de contrato execute uma ação antes de lançar a exceção, e escrever o teste "Lançamento registrado durante a exclusão entra na quantidade": a ação insere, por outro escopo da fábrica, 1 lançamento do dono e 1 com outro `UserId`, e a mensagem esperada continua "1 lançamento" (filtro por dono na nova contagem). Conferir: o teste falha com o código atual, porque a mensagem sai sem "1 lançamento"
- [ ] 3.2 Escrever o teste "Falha ao contar depois do bloqueio" (candidato: descartar o contexto na ação do interceptador, **não verificado**; se não servir, registrar no `design.md` a forma usada). Afirmar 409, mensagem sem número, corpo sem texto de exceção e nenhum registro de falha. Conferir: a condição de falha é de fato atingida na nova contagem, depois da 3.3
- [ ] 3.3 No `catch` da violação de FK, contar de novo com o mesmo filtro, em `try/catch` próprio; com 0 ou falha, usar a mensagem sem número (decisão B). Conferir: os testes da 3.1 e da 3.2 passam; retirar temporariamente o `try/catch` interno faz o da 3.2 falhar
- [ ] 3.4 Ajustar o teste atual `Delete_ViolacaoDeChaveEstrangeiraNaExclusao_Retorna409SemRegistroDeFalha`: nova contagem igual a 0, texto exato sem número e sem "0 lançamentos". Citar no comentário o cenário "Lançamento que sai da categoria antes da contagem". Conferir: o teste passa
- [ ] 3.5 **[usuário]** Rodar `dotnet build` e `dotnet test` na raiz. Conferir: 0 erros e todos os testes aprovados

## 4. Interface (Playwright)

- [ ] 4.1 Mudar `BlockedMessage` em `E2ETestBase` para receber a quantidade e ajustar os usos: 3 em `BloqueioDaExclusaoTests` (linhas 32, 45 e 58) e em `PedidoRepetidoTests` (linha 104); 1 no `Theory` (linha 104). Conferir: `dotnet build ClaudeStore.E2E` termina com 0 erros
- [ ] 4.2 Trocar as asserções de ausência de `ExclusaoConcluidaTests` (linhas 14, 39, 40, 97 e 120) e de `ContainersParadosTests` (linha 73) para o trecho "Não é possível excluir a categoria". Conferir: a busca por "ela possui lançamentos" nos arquivos `.cs` de `ClaudeStore.E2E` não encontra nada (depois da 4.5, só o teste dela)
- [ ] 4.3 Criar em `BloqueioDaExclusaoTests` os testes "Um lançamento é informado no singular" e "Dois lançamentos são informados no plural", com o texto exato e o título do cenário em `DisplayName`. Conferir: aprovados na 4.6
- [ ] 4.4 Criar o teste "Quantidade não inclui lançamentos de outra categoria nem de outro usuário", com a segunda conta em outro contexto do navegador. Conferir: aprovado na 4.6
- [ ] 4.5 Criar os testes "Novo pedido informa a quantidade atualizada" (de 3 para 4, com o lançamento criado pela API) e "Quantidade confirmada não usa a mensagem sem número" (esperar a mensagem com 3 antes de afirmar a ausência). Conferir: aprovados na 4.6
- [ ] 4.6 **[usuário]** Com o Docker no ar, sem `.env` na raiz e sem `ConnectionStrings__DefaultConnection` na sessão, e com a aplicação fora de uso, rodar `docker compose up --build -d`, `dotnet build ClaudeStore.E2E` e `dotnet test ClaudeStore.E2E`. Conferir: todos aprovados, com a saída guardada em `estudo/d11/e2e-resultado.txt`

## 5. Corrida no PostgreSQL real

- [ ] 5.1 Criar `estudo/d11/roteiro-corrida.ps1` a partir de `estudo/d10/roteiro-8.4-corrida.ps1`, com resultado em `estudo/d11/roteiro-corrida-resultado.md` e esperando "ela possui 1 lançamento. Exclua ou mova o lançamento antes.". Não alterar os arquivos do D10. Conferir: o roteiro não grava em `estudo/d10/`, não contém segredo e só escreve na conta de teste que ele cria
- [ ] 5.2 **[usuário]** Com a imagem da 4.6 no ar, rodar `pwsh -File estudo/d11/roteiro-corrida.ps1`. Conferir: na corrida forçada, 409 com "1 lançamento", lançamento preservado e nenhum registro de falha; saída 0

## 6. Verificação final

- [ ] 6.1 Conferir a definição de finalizado do `CLAUDE.md`: build, testes e E2E aprovados (3.5 e 4.6, repetidos se o código mudou depois), documentação atualizada e diff sem segredo. Conferir também que `dotnet format --verify-no-changes` não aponta erro novo nos arquivos alterados. Registrar os resultados no `study-log.md` (D11)
- [ ] 6.2 Rodar `openspec validate informar-quantidade-no-bloqueio-de-categoria --strict` e conferir que cada cenário do delta tem teste ou motivo registrado no `design.md`. Conferir: validação sem erro e nenhum cenário sem cobertura

## Workflow follow-up

- Commit, push e PR só com confirmação do usuário.
- Arquivar a mudança depois do aceite do PO e conferir que `openspec/specs/categorias/exclusao-de-categoria/spec.md` ficou com 16 requisitos e nenhum cenário perdido.
