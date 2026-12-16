# Diário de estudo — Trilha SDD com OpenSpec

**Meta semanal:** 8 a 10 horas por semana (conclusão estimada em cerca de 6 semanas).

## Decisões iniciais

- **Repositório de estudo:** cópia pessoal do ClaudeStore (`C:\dev\ClaudeStore-estudo`), branch `estudo-d1`.
- **Mudança escolhida (D2 em diante):** excluir categoria. Hoje a exclusão apaga em cascata todas as transações da categoria, sem aviso. A decisão de produto (bloquear, avisar ou outra) fica para a descoberta do D2.
- **Mudança usada só no D1:** validar a categoria ao criar ou editar uma transação (commit `85d0183`). Ficou de exercício, e a demanda do restante da trilha é a de excluir categoria.
- **Ferramentas:** OpenSpec 2.4.1 (o guia usa a 2.3.0), perfil expandido, Claude Code.
- **Pendência conhecida:** não há projeto de testes no repositório. Será criado ao longo da trilha (D9).
- **Pendência conhecida:** dois pacotes com vulnerabilidade apontada no build (`Microsoft.Extensions.Validation`, alta; `Microsoft.AspNetCore.Identity.EntityFrameworkCore`, moderada). Material para o D12.

## D1 — Rodada 1 (pedido informal)

**Pedido (uma frase, sem contexto):** "Valide a categoria ao criar uma transação."

**Ressalva:** a rodada foi feita na mesma sessão em que o repositório já tinha sido lido, então o agente não partiu de contexto zero. Ele também carregou o `CLAUDE.md` do projeto.

**Alteração:** `TransactionHandler.CreateAsync` passou a consultar a categoria antes de gravar. Build com 0 erros. Nenhum teste existe, então nada foi executado além do build.

**Suposições feitas pelo agente, sem ninguém aprovar:**
1. Categoria inexistente devolve código 404 no corpo da resposta, mas o endpoint converte qualquer falha em HTTP 400 (`BadRequest`). O status HTTP real não foi decidido por ninguém.
2. "Validar" foi lido como "existe e pertence ao mesmo usuário". Categoria de outro usuário também recebe "Categoria não encontrada" (não revela que ela existe).
3. A mensagem "Categoria não encontrada" foi copiada do `CategoryHandler`, sem decisão de texto.
4. Só a criação foi alterada. `UpdateAsync` continua aceitando `CategoryId` inválido, e o pedido dizia apenas "criar".
5. A validação roda antes da inversão de sinal do valor, e não foi considerada nenhuma outra regra de transação.
6. Nenhum teste foi criado, e o projeto não tem como rodá-los.

**Alteração não solicitada:** a linha em branco com espaços que existia antes de `var transaction` foi substituída por linha vazia.

## D1 — Rodada 2 (fluxo `/openspec-propose` → revisão → `/openspec-apply-change`)

**Pedido:** a mesma mudança, agora com escopo e validação explícitos: criar e editar transação; fora do escopo categorias, relatórios e demais regras; validação por `dotnet build` e `openspec validate --strict`.

**Resultado:** mudança `validar-categoria-transacao` com proposta, 1 especificação (3 requisitos, 7 cenários), design (4 decisões, 4 riscos) e 5 tarefas. Implementação em `TransactionHandler.cs`: 15 linhas inseridas, 0 removidas. Build com 0 erros e validação estrita sem erros.

## D1 — Comparação das rodadas (RASCUNHO, ajustar com a sua leitura)

**Ressalvas que limitam a comparação:**
- As duas rodadas foram feitas na mesma sessão, por quem já conhecia o repositório. Nenhuma partiu de contexto zero.
- A rodada 1 pediu só "criar". A rodada 2 já recebeu "criar e editar" e o escopo explícito. Parte da diferença vem do pedido mais completo, e não só do fluxo.
- Nenhuma das duas rodou a API nem teve teste automatizado. "Sem defeitos" significa só "compila".

| Critério | Rodada 1 (pedido informal) | Rodada 2 (OpenSpec) |
|---|---|---|
| Retrabalho | Houve: a alteração foi desfeita no passo 3. A edição ficou de fora e teria exigido outra rodada. | Pequeno: uma correção de espaço em branco no diff. Nenhuma troca de decisão depois de revisar. |
| Alterações não solicitadas | 1: linha em branco com espaços trocada por linha vazia. | 0 no resultado final (a mesma troca ocorreu e foi corrigida antes de fechar). |
| Defeitos | Nenhum encontrado, mas sem teste e sem execução. | Nenhum encontrado, com a mesma limitação. |
| Clareza da justificativa | Suposições só descobertas depois, ao reler o código gerado. | Decisões escritas antes do código, com alternativas e riscos, e revisáveis. |
| Esforço | Um arquivo alterado, poucos minutos. | Quatro documentos e mais interações antes de qualquer código. Custo bem maior para 15 linhas. |

**Suposições incorretas ou arriscadas evitadas na rodada 2:**
1. Na rodada 1 o agente "assumiu" 404 como se fosse o resultado HTTP, mas o endpoint converte tudo em HTTP 400. Na rodada 2 isso virou decisão explícita (código no corpo, HTTP inalterado) com o motivo.
2. Na rodada 1 a edição ficou de fora por leitura literal de "criar". Na rodada 2 a decisão de incluir a edição foi tomada antes do código.
3. A ordem de validação na edição (transação primeiro, categoria depois) foi decidida e registrada no design, e não deixada ao acaso.

**Falhas do fluxo da rodada 2 a lembrar:**
- Uma decisão (ordem de validação na edição) foi tomada pelo agente sem perguntar. Só foi pega porque ficou escrita no design.
- Sem projeto de testes, as tarefas se verificam por leitura do código, o que é mais fraco que um teste.

## D1 — Critério pessoal de rigor

**Exigir o fluxo completo** quando a alteração:
- muda comportamento visível para o usuário ou para quem chama a API (mensagens, códigos, regras);
- envolve regra de negócio, permissão entre usuários ou dados que podem ser perdidos;
- tem mais de uma leitura razoável do pedido (como "criar" contra "criar e editar");
- vai receber teste automatizado ou revisão de outra pessoa.

**Alteração direta basta** quando:
- é um ajuste sem mudança de comportamento (renomear, formatar, corrigir texto);
- o resultado é óbvio e reversível com um `git restore`;
- não há decisão de produto a tomar.

**Regra prática:** se o pedido tem uma decisão que outra pessoa pode discordar, escreva-a antes do código.

## Antes de avançar (D1) — conferir você mesmo

- [x] Consigo explicar a diferença entre pedido, proposta, especificação, plano e evidência.
- [x] A segunda rodada teve escopo e validação explícitos. (Sim: ver a rodada 2.)
- [x] Registrei pelo menos uma suposição incorreta evitada. (Sim: ver a lista acima.)

## D2 — Descoberta e enquadramento do problema (papel de PO)

**Demanda:** impedir a exclusão de categoria que tem transações. Hoje a exclusão apaga em cascata as transações, sem aviso.

**Evidências:** `estudo/d2/01-resumo-entrevista.md`, `02-mapa-de-impacto.md`, `03-hipoteses.md` e `04-mapa-de-exemplos.md`.

**Decisões de produto tomadas no papel de PO:**
1. Categoria com qualquer transação não pode ser excluída, de qualquer data e tipo.
2. Para excluir, o usuário apaga ou move as transações antes. Mover tudo de uma vez fica fora do escopo.
3. A mensagem de bloqueio traz o motivo e a orientação, e aparece na tela do site.
4. Categoria sem transações é excluída direto. O diálogo atual de confirmação **fica**, sem segundo diálogo.
5. Categoria inexistente ou de outro usuário continua com "Categoria não encontrada", sem revelar que a categoria existe.
6. Tempo de resposta: o de hoje basta.
7. Critério de aceite: três situações (categoria com transações, categoria vazia, categoria esvaziada depois).

**Restrições técnicas que afetam o escopo (descobertas no código):**
- **A tela mente hoje.** `ListCategories.razor.cs` ignora o resultado da exclusão e mostra "excluída" sempre. A correção da tela entra no escopo, senão o bloqueio da API não aparece.
- **`ON DELETE CASCADE` no banco.** É o que apaga as transações. Manter o cascade deixa uma corrida possível (transação criada durante a exclusão). Trocar por `Restrict` exige migração. Decisão de arquitetura no D6.
- **Endpoint converte qualquer falha em HTTP 400.** O código real vai no corpo da resposta. Não muda nesta demanda.
- **Sem projeto de testes.** A verificação depende do D9.
- A orientação "apague ou mova" é viável: a edição de transação tem seletor de categoria e a lista tem exclusão.

**Perguntas abertas para o PO (resolver no D3):** texto exato da mensagem de bloqueio, textos de falha de conexão e de erro do servidor, bloqueio do segundo clique, sessão expirada fora do escopo.

**Observação sobre o papel de PO:** a primeira resposta da entrevista já veio como solução ("bloquear"). O problema foi registrado à parte, no resumo.

## Antes de avançar (D2) — conferir você mesmo

- [x] O problema está descrito sem antecipar a solução.
- [x] As restrições técnicas relevantes estão registradas junto do escopo.
- [x] Nenhuma pergunta respondível pelo código ficou aberta.
- [x] As decisões de produto estão marcadas no diário com o papel de PO.

## D3 — Proposta e especificação funcional (papel de desenvolvedor, com decisões do PO)

**Decisões do PO (registradas aqui, não tomadas pelo agente):**
1. Termo oficial: "lançamento". "Transação" é sinônimo proibido nas regras.
2. Mensagem de bloqueio: "Não é possível excluir a categoria {nome}: ela possui lançamentos. Exclua ou mova os lançamentos antes."
3. Falha genérica: "Não foi possível excluir a categoria {nome}. Tente novamente em instantes."
4. A API não devolve texto de exceção. O erro completo vai para o log.
5. Sem código de referência na mensagem.
6. Pedido repetido com exclusão em andamento não gera segundo pedido.
7. Sessão expirada fica fora do escopo, sem anunciar exclusão.
8. Na exclusão de categoria, a API responde HTTP 409 no bloqueio por lançamentos (com a mensagem de bloqueio) e HTTP 500 na falha inesperada (sem detalhe técnico). Vale só para a exclusão de categoria e é uma exceção ao item "Mudar o status HTTP dos endpoints", fora do escopo no D2. "Categoria não encontrada" continua em HTTP 400.
9. No cenário de lançamento registrado durante a exclusão, os dois finais são aceitos (bloqueio da exclusão, ou exclusão concluída e lançamento recusado com "Categoria não encontrada"); em nenhum deles um lançamento é excluído.
10. Aprovados os sinônimos proibidos de docs/vocabulario.md.

**Produzido:**
- `openspec/changes/impedir-exclusao-categoria-com-lancamentos/`: `proposal.md` e delta de especificação com 10 requisitos. `openspec validate --strict` passou. `design.md` e `tasks.md` estão pendentes.
- `docs/vocabulario.md`.

**Desvio do guia:** usei `openspec new change` e `openspec instructions` em vez de `/openspec-propose`. O propose geraria também `design.md` e `tasks.md`, que pertencem ao D6 e ao D7.

**Forma de trabalho:** orquestrador com subagentes. O Sonnet levantou as regras atuais e o Opus escreveu os artefatos.

**Demanda separada ("Manter a categoria ao editar lançamento"):** a tela de edição trocava a categoria do lançamento. Corrigida à parte, na branch `fix-categoria-edicao`. Build OK. Não testada no navegador.

**Pendências:**
- Não há decisões do PO em aberto. `design.md` e `tasks.md` continuam pendentes para D6/D7.

## Antes de avançar (D3) — conferir você mesmo

- [x] Cada requisito é verificável por teste ou inspeção objetiva.
- [x] Os requisitos de qualidade têm medida.
- [x] Há casos negativos e de limite.

## Módulos

| Data e módulo | Papel exercido | Leitura finalizada | Exercício e evidência | Erros, decisões e próxima ação |
|---|---|---|---|---|
| 15/12/2026 · D1 | Desenvolvedor | Finalizada: Fundamentos do guia, OpenSpec README e Concepts, visão geral e boas práticas do Claude Code. | Rodada 1 (pedido informal) e rodada 2 (`/openspec-propose` + `/openspec-apply-change`) da mudança "validar categoria da transação". Evidência: mudança `openspec/changes/validar-categoria-transacao/`, commit `85d0183`, seções "D1" deste diário. | Rodadas feitas na mesma sessão, com contexto prévio do repositório. Suposição incorreta evitada: 404 no corpo contra HTTP 400 real, e edição fora do escopo. Módulo finalizado pelo desenvolvedor em 15/12/2026, com o checklist marcado. Sem testes no projeto (D9). Próxima ação: D2. |
| 15/12/2026 · D2 | PO | Finalizada: Mapeamento por exemplos e Fluxos comuns do Claude Code. | Entrevista socrática, `/openspec-explore`, mapa de impacto, hipóteses e mapa de exemplos em `estudo/d2/`. | Entrevista conduzida na mesma sessão do agente, com o desenvolvedor respondendo como PO. Principal achado: a tela diz "excluída" mesmo se a exclusão falhar. 5 perguntas abertas para o D3. Módulo finalizado pelo desenvolvedor em 15/12/2026, com o checklist marcado. Próxima ação: D3. |
| 16/12/2026 · D3 | Desenvolvedor e PO | Finalizada: requisitos e cenários, Anexo A, Anexo B (etapa 2), OpenSpec Commands e referência Gherkin. | Mudança `openspec/changes/impedir-exclusao-categoria-com-lancamentos/` (proposal e delta com 10 requisitos, validada) e `docs/vocabulario.md`. Evidência: pasta da mudança e seção "D3" deste diário. | Pendentes: `design.md` e `tasks.md` (D6 e D7). Não há decisões do PO em aberto. Módulo finalizado pelo desenvolvedor em 16/12/2026, com o checklist marcado. Próxima ação: D4. |
