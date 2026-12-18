# D7 — Decisões do PO sobre o `tasks.md`

Data: 18/12/2026. O PO aceitou as 5 recomendações da seção 5 de `estudo/d7/01-analise-do-tasks.md`. Elas foram aplicadas em `openspec/changes/impedir-exclusao-categoria-com-lancamentos/tasks.md` (44 → 56 tarefas), e o mapa está em `estudo/d7/02-mapa-de-dependencias.md`. Nas tarefas, a origem aparece como `PO D7-n`.

| # | Decisão | Resposta do PO | Onde foi aplicada no `tasks.md` |
|---|---|---|---|
| D7-1 | Pedir as duas confirmações (migration e Playwright) juntas, logo no início? | **Sim.** A migration, porém, só é criada depois da caracterização do `CASCADE` (2.1) | Nova 1.0 pede as duas; 4.1 e 7.1 viram barreiras que conferem a resposta; 4.1 também exige a 2.1 |
| D7-2 | O que fica em paralelo e o que não fica? | **Paralelo:** trilhas API, Web e escrita dos testes E2E (arquivos distintos). **Não paralelo:** a trilha da migration e qualquer tarefa que use o Docker, e tarefas no mesmo arquivo | Marcação `paralelo: G…` ou `serial: Docker` no fim de cada tarefa; regras e trilha em `02-mapa-de-dependencias.md` |
| D7-3 | Dividir 1.2, 4.4, 5.2 e 9.1 e mover a 7.9 para antes da 7.8? | **Sim** | 1.2a/1.2b, 4.4a/4.4b, 5.2a/5.2b/5.2c, 9.1a/9.1b; a antiga 7.9 virou 7.8 e a antiga 7.8 virou 7.9a/7.9b. Também foi dividida a 3.2 (3.2a/3.2b), como a análise sugeria |
| D7-4 | Criar a caracterização de `OnDeleteButtonClickedAsync` (nova 2.7) antes da 6.3 e ajustar 8.3, 8.1 e 6.2? | **Sim**, por roteiro manual curto se `IDialogService` não for simulável | Nova 2.7; 6.3 passa a depender dela; 8.3 enumera os 3 cenários sem autenticação; 8.1 confere o corpo da resposta; a asserção sobre `IFailureLog` saiu da 6.2, e o cenário "Falha de comunicação não exige registro de falha" fica satisfeito por construção na Api (5.2c) |
| D7-5 | Criar tarefa para a implantação em Supabase? | **Sim**: perguntar ao usuário se há base; se houver, conferir a FK antes e depois e ter o script da 4.4a revisado; se não, registrar fora do escopo | 4.5 (pergunta e registro) e 9.4 (implantação condicional, feita pelo usuário; era a 4.6, movida pela D7-7) |

Decisões complementares do PO, também de 18/12/2026:

| # | Decisão | Resposta do PO | Onde foi aplicada |
|---|---|---|---|
| D7-6 | O cenário "Falha de comunicação não exige registro de falha" precisa de teste na API? | **Aceita:** fica satisfeito por construção (a tela não chama o registro de falha); sem teste na API | Tarefa 5.2c do `tasks.md` (registro em `estudo/` em vez de asserção); a 6.2 já não o testa na tela |
| D7-7 | Onde fica a implantação condicional no Supabase? | **Sai do grupo 4 e vai para o fim do grupo 9:** a antiga 4.6 passa a ser a 9.4, antes da verificação de finalizado (que vira a 9.5). A 4.5 (perguntar se há Supabase) continua no grupo 4 | `tasks.md` (resumo: banco 6 e documentação e finalização 6, total 56), `02-mapa-de-dependencias.md` (tabela, grupos, barreiras e fluxograma) |

Além das 5 decisões, a análise (seção 2) apontou um risco sem tarefa: não se sabe se a API devolve 401 ou redirecionamento na sessão expirada. Ele virou a 1.5, que alimenta a 6.1 e a 7.9b.
