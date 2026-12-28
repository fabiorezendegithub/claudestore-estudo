# Diário de estudo — Trilha SDD com OpenSpec

**Meta semanal:** 8 a 10 horas por semana (conclusão estimada em cerca de 6 semanas).

## Decisões iniciais

- **Repositório de estudo:** cópia pessoal do ClaudeStore (`C:\dev\ClaudeStore-estudo`), branch `estudo-d1`.
- **Mudança escolhida (D2 em diante):** excluir categoria. Hoje a exclusão apaga em cascata todas as transações da categoria, sem aviso. A decisão de produto (bloquear, avisar ou outra) fica para a descoberta do D2.
- **Mudança usada só no D1:** validar a categoria ao criar ou editar uma transação (commit `85d0183`). Ficou de exercício, e a demanda do restante da trilha é a de excluir categoria.
- **Ferramentas:** OpenSpec 2.4.1 (o guia usa a 2.3.0), perfil expandido, Claude Code.
- **Testes:** o projeto `ClaudeStore.Tests` (xUnit e Moq) foi criado antes do D5, com um único teste que só prova que o `dotnet test` funciona. Os testes de verdade ficam para o D8 (caracterização) e o D9.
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

## D4 — Revisão da especificação e Gate 1 (papel de PO)

**Revisão em contexto separado:**
- Revisor crítico (Opus): 1 bloqueador, 13 relevantes, 4 melhorias.
- Revisor de segurança (Sonnet): 0 bloqueadores, 2 relevantes, 2 melhorias.

**Decisões do PO (registradas aqui, não tomadas pelo agente):**
1. "Falha inesperada" e "falha de comunicação" passam a ser termos separados. Falha inesperada: o pedido é processado pela API e falha (HTTP 500, registro de falha, mensagem genérica). Falha de comunicação: o pedido não é processado (servidor indisponível, sem conexão, sessão expirada), só a mensagem genérica, sem registro e sem status exigido. As mensagens ao usuário não mudam.
2. O bloqueio considera só os lançamentos do dono da categoria. Não há dados antigos com lançamento em categoria de outro usuário, e a validação do D1 impede novos. Hipótese aceita (H6).
3. O registro de falha identifica o usuário pelo identificador numérico interno (exemplo: 42), nunca pelo e-mail. Não contém e-mail; nome da categoria e valores de lançamentos não entram nos campos próprios (ver decisão 6). Campos: data e hora (UTC), identificador da categoria, identificador do usuário, erro completo.
4. O registro de falha não é apagado por enquanto, sem prazo. Hipótese aceita (H7).
5. Pedido repetido: vale só para o mesmo ponto de uso. Outra aba ou outro aparelho não é exigido.
6. O erro completo é gravado inteiro no registro de falha, com todo e-mail que aparecer no texto substituído por "***" (exemplo: "ana@exemplo.com" vira "***", e o restante fica intacto). A proibição de nome da categoria e valores vale só para os campos próprios do registro, não para o texto do erro completo.
7. A Regra de "Exclusão de categoria sem lançamentos" ressalva a falha inesperada e o lançamento registrado durante o pedido (ajuste de redação).
8. Aceitos como estão os requisitos cuja frase SHALL tem duas ações ligadas (ex.: recusar e manter a categoria; informar e retirar da lista), por serem lados do mesmo comportamento.

**Achados e resoluções:**
- Separação entre falha inesperada e falha de comunicação: aplicada (decisão 1). Termos novos no vocabulário e dois requisitos de mensagem genérica.
- Requisitos com dois comportamentos: separados. "Somente o dono" ficou à parte de "Resposta idêntica"; "sem confirmação adicional" saiu do SHALL (continua no fora do escopo). Cenário duplicado retirado.
- Status da resposta: requisito próprio (200, 409, 400, 500).
- Anúncio: o requisito usa só os resultados definidos, e a proibição ficou na Regra.
- Corrida: cenário declarativo, com os dois finais aceitos, sem fixar a mensagem da criação de lançamento. "Sem alteração" saiu do requisito de preservação.
- Cenários novos: depósito de 1.500,00 com recebimento futuro bloqueia; bloqueio não mostra a mensagem genérica; mensagem da resposta no bloqueio é exatamente a de bloqueio, sem texto de exceção; pedido sem autenticação é recusado sem alterar dados.
- SBVR: "É proibido que" nas regras operativas, quantificador "cada", termos definidos, regra duplicada retirada, uma regra por linha.
- Registro de falha sem dados pessoais: requisito próprio (decisão 3).
- Segurança, bloqueio por lançamento de qualquer usuário: **recusado pelo PO** (decisão 2).
- **Não aplicado:** resposta para identificador malformado na rota. É melhoria e ficou fora do escopo.
- **Em aberto:** base legal (LGPD) para guardar o identificador do usuário no registro de falha. Fica para o encarregado de dados confirmar (H8).

**Produzido:**
- Revisados `proposal.md`, o delta de especificação (15 requisitos) e `docs/vocabulario.md`.
- Criado `design.md` só com `## Context` e as hipóteses aceitas (H1, H4, H6, H7, H8). Sem decisões de arquitetura (D6).
- `openspec validate impedir-exclusao-categoria-com-lancamentos --strict` passou sem erros nem avisos.

**Checklist do Gate 1:**
- [x] O Why descreve o problema sem a solução.
- [x] O fora do escopo está escrito.
- [x] Cada capacidade tem delta.
- [x] Cada requisito usa SHALL e descreve um comportamento (aceito pelo PO como está).
- [x] Cada regra tem linha "Regra:" em SBVR, com termos do vocabulário.
- [x] Cada requisito de desempenho tem meta numérica (não se aplica: não há requisito de desempenho).
- [x] Cada requisito tem cenário de sucesso e cenário de erro ou de limite.
- [x] Os cenários usam valores concretos.
- [x] Os termos são iguais aos da especificação vigente (não se aplica: ainda não há especificação vigente).
- [x] Permissão e dados pessoais estão explícitos.
- [x] `openspec validate --strict` passa sem erros.

Gate 1 aprovado no papel de PO em 16/12/2026.

## Antes de avançar (D4) — conferir você mesmo

- [x] Houve revisão em contexto separado.
- [x] A validação estrita passa.
- [x] A aprovação está registrada no papel de PO.
- [x] Azure DevOps: não se aplica (não se aplica: sem ligação).

## D5 — Contexto persistente do projeto

**Produzido:**
- Mapa de comandos verificados: `estudo/d5/01-mapa-de-comandos.md`.
- `CLAUDE.md` reescrito.
- `openspec/config.yaml` com `context` e `rules`.
- Proibições e confirmações no `CLAUDE.md`; bloqueios em `.claude/settings.json`.
- Proposta de teste descartável em `estudo/d5/proposta-de-teste/` e conferência das regras em `estudo/d5/02-conferencia-das-regras.md`.

**Verificação em sessão nova:** a sessão nova resumiu as instruções, compilou a solução e passou o teste. A execução da aplicação foi comprovada pelo Docker na sessão principal.

**Extras (fora do roteiro do módulo):**
- Projeto `ClaudeStore.Tests` (xUnit e Moq) e só o `ClaudeStore.slnx`.
- Docker Desktop instalado e aplicação rodando com `docker compose`.
- Corrigida a migration das views dos gráficos (faltavam `[DbContext]` e `[Migration]`).

**Pendências:**
- `dotnet format --verify-no-changes` falha em Api, Core e Web.
- Os handlers devolvem o texto do erro interno ao usuário (material para o D12, apontado por subagente e não conferido).
- A checagem de saúde do container Web falha, embora o site funcione.

## Antes de avançar (D5) — conferir você mesmo

- [x] O `CLAUDE.md` é curto, específico e versionado.
- [x] Uma sessão nova executa e testa. (Ressalva: a sessão nova compilou e testou; a execução foi comprovada pelo Docker na sessão principal.)
- [x] As regras do `config.yaml` aparecem nos artefatos. (Ressalvas: as linhas "Regra:" da mudança de teste usam termos fora do vocabulário; desempenho não se aplica; os artefatos foram gerados por agente que leu as regras.)
- [x] Há proibição explícita de segredos e de operações destrutivas. (Ressalva: os bloqueios não foram testados.)

## D6 — Arquitetura e decisões técnicas (Gate 2)

**Produzido:**
- Mapa de impacto técnico: `estudo/d6/01-mapa-de-impacto-tecnico.md`.
- Alternativas por grupo de decisão (duas por grupo, uma de menor mudança): `estudo/d6/02-alternativas.md`.
- Decisões do PO: `estudo/d6/03-decisoes-do-po.md` (A2, B1, C1, D1, E2, F1 e, como complemento, o Playwright).
- `design.md` com decisões A a G, riscos, plano de migração e reversão e estratégia de testes por nível; `tasks.md` com 44 tarefas; ADRs `docs/adr/0001` a `0004` (propostas).
- Demandas separadas: `estudo/d6/04-demandas-separadas.md`.

**Decisões do PO (17/12/2026):** bloqueio no handler com FK `Restrict` (A2); status HTTP só na exclusão de categoria (B1); `switch` explícito no endpoint (C1); API monta a mensagem de bloqueio e o Web a genérica (D1); interface própria de registro de falha com máscara de e-mail e erro completo com pilha (E2); testes sem pacote novo para a regra do banco, que segue em roteiro manual (F1); testes de interface com Playwright nesta mudança, em projeto fora da solução (G).

**Revisão do Gate 2 (arquiteto em contexto separado, só leitura):** três rodadas. A 1ª e a 2ª deram REPROVADO, cada uma por um bloqueio: decisão do Playwright sem alternativas e sem ADR; ensaio de reversão da migration sem alvo, podendo atingir banco real. Os dois bloqueios e as recomendações foram corrigidos. A 3ª deu **APROVADO COM RESSALVAS**, sem bloqueio, e os ajustes finais foram aplicados.

**Aprovação do Gate 2:** dada pelo PO em 18/12/2026, com as ressalvas abaixo. Não há item no Azure DevOps (não se aplica); o registro é este.

**Ressalvas aceitas:**
- Itens marcados "não verificado" no design e nas tarefas (claim `NameIdentifier` do cookie, exceção com corpo vazio, `dotnet-ef` 11.0.1 contra EF Core 10.0.8, logs do EF, 401 ou redirecionamento, Playwright nesta máquina) viram tarefas de verificação antes do código.
- A migration e o pacote do Playwright (com os navegadores) só serão criados com confirmação do usuário.
- A **spec mudou depois do Gate 1**: os 4 cenários do registro de falha passaram de "é exatamente X" para "contém X, com as exceções internas e a pilha" (decisão E). O PO aceitou a mudança.
- Demandas separadas, fora desta mudança: correção global de `Response`/`PagedResponse` (B2), criar lançamento que falha aparece como sucesso, checagem de saúde do container Web, destino durável do registro de falha (H7: guardado sem prazo) e base legal e prazo na LGPD (H8).

**Pendências:** nenhum bloqueio aberto. A implementação começa no D8, com as tarefas do D7.

## Antes de avançar (D6) — conferir você mesmo

- [x] As decisões mostram alternativas reais.
- [x] Os requisitos de qualidade influenciaram explicitamente a escolha.
- [x] A revisão do Gate 2 foi feita em contexto separado, sem bloqueio aberto.
- [x] Azure DevOps: não se aplica (sem ligação); a aprovação está neste diário.

## D7 — Planejamento técnico e decomposição

**Produzido:**
- Análise do `tasks.md` (intenção única, rastreabilidade, testes por nível, dependências): `estudo/d7/01-analise-do-tasks.md`.
- `tasks.md` revisado, com 56 tarefas (eram 44). Cada tarefa termina com origem (requisito, decisão ou ADR), dependências e grupo (paralelo ou serial no Docker).
- Mapa de dependências: `estudo/d7/02-mapa-de-dependencias.md` (grupos G1 a G5, barreiras de confirmação, regras de não paralelizar, árvores de trabalho do Git e diagrama).
- Decisões do PO: `estudo/d7/03-decisoes-do-po.md` (D7-1 a D7-7).

**O que a análise achou:** nenhum requisito sem tarefa, nenhuma tarefa sem origem e nenhum cenário sem teste ou roteiro. Os problemas eram de forma: quatro tarefas misturavam intenções (1.2, 4.4, 5.2, 9.1); faltava caracterização do botão de excluir antes da 6.3; duas tarefas de roteiro manual estavam incompletas. A verificação do erro `23503` só pode ocorrer depois da migration, porque com a FK em `CASCADE` esse erro nunca acontece. Teste de carga não se aplica: a spec não tem requisito de desempenho com meta numérica.

**Decisões do PO (18/12/2026):** pedir juntas, no início, as confirmações da migration e do Playwright (a migration só é criada depois da caracterização do `CASCADE`); paralelo só nas trilhas de arquivos distintos (API, Web e escrita dos testes E2E), serial para tudo que usa o Docker, a migration e o mesmo arquivo; dividir as tarefas 1.2, 4.4, 5.2 e 9.1 e mover a 7.9 para antes da 7.8; criar a 2.7 (caracterização do botão); tarefa do Supabase, que agora é a 9.4, condicional e no fim; o cenário "Falha de comunicação não exige registro de falha" fica satisfeito por construção.

**Verificação:** `openspec validate impedir-exclusao-categoria-com-lancamentos --strict` e `openspec status` (4 de 4 artefatos) rodados pelo desenvolvedor antes dos dois últimos ajustes; a validação final fica no commit do módulo. Não usei `/openspec-continue-change`, porque todos os artefatos já existiam.

**Pendências:** os itens "não verificados" do `tasks.md` (claim `NameIdentifier`, corpo vazio, `IDialogService` simulável, 401 ou redirecionamento, `dotnet-ef` e Playwright nesta máquina) são tarefas de verificação do D8. O Docker numa árvore de trabalho conflita com os contêineres da pasta principal, porque o `docker-compose.yml` fixa `container_name`.

## Antes de avançar (D7) — conferir você mesmo

- [x] Cada tarefa tem uma única intenção.
- [x] Cada cenário tem tarefa de teste, e o código legado tocado tem tarefa de caracterização antes da alteração.
- [x] Ordem e dependências são explícitas.

## D8 — Implementação incremental e reversível

**Produzido:**
- 14 commits pequenos na branch `estudo-d8` (do `7252595` ao `3eb929a`, mais o do fechamento), cada um com build sem erros e testes passando. Os testes foram de 1 para 80, todos passando.
- `tasks.md`: 33 das 56 tarefas marcadas (grupos 1 a 6 e a 9.1a). Restam 23: 1.2b e 1.4 (na 8.4), grupo 7 (Playwright), grupo 8 (roteiros manuais) e 9.1b, 9.2, 9.3 e 9.5.
- Lista de descobertas: `estudo/d8/02-descobertas.md` (19 linhas; nenhuma contradiz a especificação). Evidências em `estudo/d8/` (arquivos 01 a 09, com o script de reversão da migration).

**Como foi:**
- **Linha de base e caracterização:** o `CASCADE` foi confirmado contra o Docker (a exclusão apagava os lançamentos sem avisar), e os testes de caracterização fixaram o comportamento antigo do endpoint, do handler do Web e do botão antes de qualquer alteração.
- **Registro de falha:** `EmailMask`, `IFailureLog` e `FailureLog` (data em UTC, e-mail trocado por `***`, id numérico do usuário).
- **Banco:** os dois mapeamentos passaram de `Cascade` para `Restrict` e a migration `ChangeTransactionCategoryFkToRestrict` foi gerada pela ferramenta. A reversão foi ensaiada só no PostgreSQL do Docker, pelo script SQL dentro do contêiner (FK `c`, depois `r`, com o lançamento preservado). Não há base Supabase em uso.
- **API:** `DeleteCategoryRequest` ganhou `UserNumericId`; `ForeignKeyViolation` detecta o `23503`; o handler bloqueia com 409, devolve 400 em "não encontrada" e 500 com registro de falha; o endpoint traduz por `switch` (200, 409, 400, 500). O 500 foi testado sem Docker, com um host inexistente.
- **Web:** o handler lê o status HTTP e lança exceção nos casos inesperados; a tela mostra a mensagem de bloqueio, "Categoria não encontrada" ou a genérica (sem `ex.Message`); o pedido repetido é ignorado e o botão fica desabilitado durante a exclusão.

**Erros e ajustes:** o teste do botão (2.7) falhou duas vezes porque a página chama `GetAllAsync` ao iniciar (corrigido no simulado); o `migrations add` também atualizou o snapshot, que já estava defasado (descoberta 15, mantido).

**Forma de trabalho:** orquestrador com subagentes (um Opus para o handler da API) e o resto por mim, em lotes pequenos. Os comandos de terminal, de commit e de teste foram rodados pelo desenvolvedor.

**Pendências:**
- A 1.2b (o log do EF num bloqueio por `23503`) só pode ser feita na corrida da 8.4, porque a checagem prévia do handler novo impede que a exclusão chegue à FK (descoberta 18).
- Os grupos 7 e 8 (testes E2E com Playwright e roteiros manuais) e a 9.1b, 9.2, 9.3 e 9.5 seguem para o D9 em diante; a mudança ainda não está finalizada.
- Os avisos NU1902 e NU1903 do build (demanda 6) serão tratados logo depois do D8, com a sua confirmação.
- Confirmação em execução do claim `NameIdentifier` e dos dois DELETEs por clique (descobertas 14 e 19): fica para a 8.4 e o Playwright.

## Antes de avançar (D8) — conferir você mesmo

- [x] Cada commit passa nas verificações aplicáveis.
- [x] Não há alterações fora do escopo.
- [x] As descobertas foram registradas na mudança, e nenhuma ficou escondida no código.

## D9 — Testes automatizados por nível

**Produzido:**
- Branch `estudo-d9` (do `3c6b801` ao `4e8aa1e`, mais o do fechamento), cada commit com build sem erros e testes passando.
- **Unidade e contrato:** 104 testes no `ClaudeStore.Tests` (80 de unidade do D8 e 24 de contrato, com a API em memória, conta real do Identity e falhas simuladas por interceptadores do EF). Pacotes novos, confirmados por você: `Microsoft.AspNetCore.Mvc.Testing` e `Microsoft.EntityFrameworkCore.InMemory` (10.0.16). Uma linha de produção mudou, com a sua aprovação: `IsRelational()` antes de `MigrateAsync()` no `Program.cs`.
- **Interface:** projeto `ClaudeStore.E2E` (xUnit e Playwright 1.66.1), fora da `ClaudeStore.slnx`, com **24 testes** passando contra o Docker (18 da etapa A, 6 da etapa B). Trace e screenshot só na falha; modo visível por `E2E_HEADED` e `E2E_SLOWMO`.
- **Matriz cenário → teste:** `openspec/changes/impedir-exclusao-categoria-com-lancamentos/testes.md` (50 cenários: 44 cobertos, 5 parciais e 1 lacuna justificada, o cenário 42).
- **Cobertura:** 98,7% das linhas novas ou alteradas (76 de 77), medida localmente; a única linha descoberta é o `MigrateAsync()` da inicialização (`estudo/d9/02-cobertura.md`).
- Evidências em `estudo/d9/` (01 a 05 e o print do bloqueio na tela). `tasks.md`: 43 das 56 tarefas marcadas.

**Como foi:**
- **Contrato:** o `WebApplicationFactory` usa o tipo `ApiConfiguration` da API como marcador (evita ambiguidade com o `Program` do Web) e o ambiente `Testing`. Os cenários de falha inesperada (500 com registro) e de violação de chave estrangeira (23503, vira 409 sem registro de falha) são simulados por interceptadores do EF.
- **Interface:** a conta de teste é gerada em cada teste, o login passa pela tela e os dados são semeados pela API. O service worker da Web é bloqueado no contexto do teste, porque ele repete toda chamada e esconderia o DELETE da interceptação.
- **Falhas reais:** os 3 testes da etapa B param a API ou o banco com `docker compose stop` (nunca `down -v`), religam no `finally` e esperam a aplicação voltar. Com o banco parado, o teste exige que o DELETE receba 500, e a tela mostra só a mensagem genérica.
- **Prova de mutação:** a tela foi estragada de propósito (409 tratado como 200, o defeito original). Os 6 testes de bloqueio falharam; depois de restaurar e reconstruir a Web, as 24 passaram, também no modo escondido.
- **Tela que parecia mentir:** você viu, na tela, a exclusão anunciada sem acontecer. Depois de reconstruir o Docker e recarregar a Web (Ctrl+F5), o bloqueio funcionou (descoberta 21, com o print). Causa provável, não confirmada: versão antiga da tela.
- **Dois DELETEs por clique:** o segundo HAR mostrou que cada par é a chamada da página e a do service worker; há um só pedido real por clique (descoberta 20, reforçada).

**Erros e ajustes:** nenhuma falha de teste nesta etapa; os testes passaram de primeira, o que é a razão da prova de mutação. O texto da matriz foi corrigido duas vezes (contagem de lacunas e uma afirmação indevida sobre `DateTimeExtensionsTests`). Você apontou que eu estava fazendo o trabalho sem subagentes; passei a delegar (Opus para contrato e Playwright, Sonnet para a cobertura e o teste do 23503).

**Forma de trabalho:** orquestrador com subagentes; eu revisei tudo o que voltou. Os comandos de `dotnet`, Docker, commit e push foram rodados pelo desenvolvedor (o último push a pedido, por mim).

**Pendências:**
- A medição de cobertura "na esteira" não existe: o repositório não tem pipeline. Fica registrada a medição local.
- Desempenho (k6): sem requisito de desempenho na especificação, nada a testar.
- A prova de mutação cobriu só os testes de bloqueio; os 18 outros de interface e os de contrato não foram estragados de propósito. O TEST-3 (testes antes do código, falhando) não foi refeito no D9, porque o código já existia desde o D8.
- A 7.10 (E2E como verificação final), os roteiros do grupo 8 (8.1 a 8.6, com a 1.2b e a 1.4), a 9.1b, 9.2, 9.3 e 9.5 ficam para o D10; a mudança ainda não está finalizada.
- O status exato de uma chamada sem login (302 ou 401) não foi registrado; os testes de contrato aceitam os dois.

## Antes de avançar (D9) — conferir você mesmo

- [x] Cada cenário tem ao menos um teste, e os cenários de interface têm teste Playwright. (44 cobertos; 5 parciais e a lacuna do cenário 42 estão justificados em `testes.md`.)
- [x] A cobertura do código novo é de 80% ou mais e está medida na esteira. (98,7%, medida localmente: não há esteira. Marcado por decisão do desenvolvedor em 22/12/2026, aceitando a medição local.)
- [x] Os requisitos de desempenho têm resultado de teste comparado à meta. (Não há requisito de desempenho; não se aplica.)
- [x] Os testes falham quando o comportamento é violado. (Provado por mutação nos testes de bloqueio; os demais não foram mutados. Marcado por decisão do desenvolvedor em 22/12/2026.)

## D10 — Verificação, revisão e arquivamento (Gate 3)

**Produzido:**
- Branch `estudo-d10`. Roteiros 8.1 a 8.5 no Docker (sem falhas), execução final do Playwright, documentação do projeto E2E e as 56 tarefas marcadas.
- **Verificação OpenSpec:** 0 CRITICAL, 2 WARNING e 6 SUGGESTION. Os dois WARNING foram tratados: documentos atualizados e máscara de e-mail ampliada.
- **Revisão independente com SEG-1:** aprovada com ressalvas (0 bloqueadores, 3 relevantes e 10 melhorias), em `estudo/d10/revisao-independente.md`. Corrigidos agora: exclusão simultânea (400 sem registro de falha), SQLSTATE `23001` do PostgreSQL 18, teste da FK `Restrict` e lentidão da máscara. A especificação ganhou uma ressalva e um cenário, por decisão do PO.
- **Números ao fim:** 138 testes de unidade e contrato, 24 testes Playwright, 98,8% das linhas alteradas cobertas e nenhum pacote vulnerável.
- **Matriz cenário → teste:** 51 cenários (49 cobertos, 1 parcial e 1 sem teste).
- **Arquivamento:** mudança em `openspec/changes/archive/2026-12-22-impedir-exclusao-categoria-com-lancamentos/` e especificação vigente em `openspec/specs/categorias/exclusao-de-categoria/spec.md` (15 requisitos).
- **Demandas separadas:** `estudo/d6/04-demandas-separadas.md`.

**Como foi:**
- O primeiro 8.5 acusou uma falha que era do próprio script: um tipo de exceção do .NET não grava o marcador de fim. A verificação foi corrigida e o roteiro, executado de novo.
- A verificação e a revisão foram feitas por subagentes separados. A revisão achou o que a verificação não apontou como relevante, como a falta de teste automático da FK `Restrict`.
- A suspeita sobre o PostgreSQL 18 foi confirmada nas notas oficiais da versão antes de virar correção.

**Aceite do PO (22/12/2026):** mudança `impedir-exclusao-categoria-com-lancamentos` **aceita com ressalvas**, com base no relatório e na matriz (`estudo/d10/relatorio-aceite.md`). Ressalvas: cenário 12 parcial, cenário 42 sem teste, falha antes do handler fora do padrão (demanda 9), roteiros manuais anteriores às últimas correções, sem SAST, DAST e pipeline, e base legal e prazo do registro de falha pendentes (demanda 5).

## Antes de avançar (D10) — conferir você mesmo

- [x] A revisão foi feita em contexto separado do implementador. (Subagente sem contexto da implementação: `estudo/d10/revisao-independente.md`.)
- [x] SAST, SCA e DAST, quando já configurados, estão sem achado crítico ou alto em aberto. (Nenhum dos três está configurado; a configuração é do D12. A consulta simples de pacotes vulneráveis não achou nenhum.)
- [x] O aceite, registrado no papel de PO, se baseia no relatório e na matriz. (Aceito com ressalvas em 22/12/2026: `estudo/d10/relatorio-aceite.md`.)
- [x] Com ligação ao Azure DevOps, todas as Tasks e histórias da mudança estão fechadas. (Não há ligação; não se aplica.)
- [x] A especificação vigente descreve o comportamento entregue. (Com a exceção aceita da demanda 9: falha antes do handler.)

Itens marcados com a confirmação do desenvolvedor em 22/12/2026.

## D11 — Evolução da especificação e mudança de requisito

**Leitura:** Anexo B, etapa 5, confirmada pelo desenvolvedor em 22/12/2026.

**Decisão do PO (22/12/2026):** a mensagem de bloqueio da exclusão de categoria passa a informar **quantos lançamentos** a categoria possui. Como a mudança do D10 já foi arquivada, a alteração será uma mudança nova, com o requisito em `MODIFIED`.

**Aprovação da proposta (22/12/2026, PO):** mudança `informar-quantidade-no-bloqueio-de-categoria` aprovada, com o requisito novo e os quatro pontos: sem número quando a contagem der 0 ou falhar (mantendo o 409, sem registro de falha), a mensagem já exibida não se atualiza, e o número vai sem separador de milhar. Base legal para mostrar a quantidade ao dono: ponto em aberto.

**Implementação (22/12/2026):** código e testes escritos por subagente e rodados pelo desenvolvedor.

- `dotnet build` com 0 erros e `dotnet test` com 150 aprovados (eram 138).
- Testes novos conferidos retirando o código protegido: os três falharam, como esperado (`estudo/d11/testes-falham-resultado.txt`).
- E2E (Playwright): 29 de 29 aprovados (eram 24), em `estudo/d11/e2e-resultado.txt`.
- Corrida no PostgreSQL do Docker: 59 verificações, 0 falhas; na forçada, 409 com "1 lançamento" (`estudo/d11/roteiro-corrida-resultado.md`).
- `dotnet format --verify-no-changes` nos arquivos alterados: só um erro antigo (`CategoryHandler.cs`, linha 46, fora do trecho mudado), sem erro novo (`estudo/d11/format.txt`). `openspec validate --strict` passou.
- A primeira execução da corrida teve 18 falhas porque os contêineres ainda eram os do D10, sem `--build`; o arquivo de evidência foi sobrescrito pela execução seguinte.

**Verificação (22/12/2026):** `/openspec-verify-change` sem problema crítico nem aviso: 22 de 22 tarefas, 3 requisitos e 13 cenários com teste. Limites: a revisão foi feita por quem coordenou o subagente que escreveu o código, e a contagem que falha ou dá 0 só foi testada com simulação. Duas sugestões: o `CLAUDE.md` ainda cita 24 testes E2E (hoje são 29); o cenário do lançamento que sai da categoria é simulado pela contagem 0.

**Aceite do PO (22/12/2026):** mudança `informar-quantidade-no-bloqueio-de-categoria` **aceita**.

**Arquivamento (22/12/2026):** mudança sincronizada e arquivada em `openspec/changes/archive/2026-12-22-informar-quantidade-no-bloqueio-de-categoria/`. A especificação vigente passou de 15 requisitos e 51 cenários para 16 e 59, sem perder nenhum. As duas mudanças (D10 e D11) ficam preservadas no arquivo.

## Antes de avançar (D11) — conferir você mesmo

- [x] Nenhuma mudança foi feita diretamente no código. (A proposta aprovada, commit `2080a82`, veio antes da implementação.)
- [x] O histórico das duas mudanças está preservado em `openspec/changes/archive/`.
- [x] Especificação, testes e comportamento final estão coerentes. (16 requisitos; 150 testes e 29 E2E aprovados; corrida no banco real com "1 lançamento".)

Itens marcados com a confirmação do desenvolvedor em 22/12/2026.

## D12 — Segurança da aplicação e do agente

**Leitura:** Anexo C (segurança), OWASP Top 10 e ASVS, ZAP e Dependency-Check, segurança no Claude Code e gatilhos: confirmada pelo desenvolvedor em 28/12/2026.

**Agente (23/12/2026):** permissões classificadas em permitir, perguntar e negar (`estudo/d12/politica-permissoes.md`): as negativas passaram de 27 para 117 e as perguntas de 14 para 87, sem nenhuma liberação nova. Gatilho no fim da sessão roda `openspec validate --all --strict` quando `openspec/` mudou, bloqueia uma vez se falhar e grava registro; 14 de 14 casos simulados e um disparo real. Avaliação de MCP: nenhum novo (`estudo/d12/avaliacao-mcp.md`).

**Esteira (23/12/2026):** `.github/workflows/seguranca.yml`, com CodeQL (SAST), vulnerabilidades e licenças (SCA) e ZAP (DAST), em PR e na `main`; só o SCA roda também diariamente. Guia em `estudo/d12/esteira.md`.

**Primeiro achado real:** o DAST bloqueou o PR 3 (nginx com vulnerabilidades conhecidas), abriu a issue 5 (P1) ligada à Feature (issue 4). Corrigido com `nginx:1.30.9-alpine`; PR mesclado (`975e3c9`) e issue fechada.

**Triagem:** nenhum achado alto ou crítico em aberto; itens reais no backlog, por decisão do desenvolvedor (`estudo/d12/triagem.md`).

**Proteção da `main`:** regra `proteger-main` ativa, sem exceções: exige PR, os três checks e o CodeQL sem alerta alto.

**Prova do bloqueio:** PR 6, com quatro falhas plantadas (leitura de arquivo pela URL, pacote vulnerável, licença fora da lista e número de cartão de teste). Merge bloqueado, quatro issues P1 (7 a 10) e, na segunda execução, `4 achado(s), 0 issue(s) nova(s)`. PR fechado sem mesclar e issues fechadas; a branch `prova-bloqueio-d12` foi mantida. Execução: https://github.com/fabiorezendegithub/claudestore-estudo/actions/runs/51443204909

**Diferenças em relação ao curso:** o Bug P1 é uma issue do GitHub (não há ligação com Azure DevOps); a homologação é o Compose temporário dentro da própria esteira; o SCA usa `dotnet list` e Dependency Review no lugar do Dependency-Check.

**Limites:** o ZAP não faz login; a análise C# rodou com erros de compilação; as 5 fraquezas já conhecidas não foram detectadas; as regras de permissão comparam texto e há sandbox indisponível no Windows nativo; `.claude/settings.local.json` local ainda tem liberações amplas; depois da troca do nginx, os testes E2E foram rodados em 28/12/2026, com 29 de 29 aprovados (`estudo/d12/e2e-resultado.txt`).

## Antes de avançar (D12) — conferir você mesmo

- [x] As três análises rodam na esteira e bloqueiam achados críticos ou altos.
- [x] Um achado de teste gerou Bug P1 ligado à Feature.
- [x] O agente opera com o menor privilégio possível e segredos têm proibição explícita.
- [x] A automação falha de forma segura e deixa registro.

Itens marcados com a confirmação do desenvolvedor em 28/12/2026. Módulo finalizado.

## Retrospectiva do percurso

Escrita em 28/12/2026 a partir do diário, com a avaliação do desenvolvedor, e confirmada por ele na mesma data.

**O que foi percorrido:** os 12 módulos, de 15/12 a 28/12/2026. O D1 comparou um pedido informal com o fluxo do OpenSpec em uma mudança pequena. Do D2 ao D10, a demanda de impedir a exclusão de categoria com lançamentos foi da descoberta ao arquivamento; o D11 mudou um requisito dela e o D12 tratou da segurança.

**O que funcionou:**
- **Decidir antes do código.** No D1, o pedido informal deixou suposições que só apareceram ao reler o código, como o 404 que na prática virava HTTP 400. Com o fluxo, elas viraram decisões escritas.
- **Olhar o código já na descoberta.** No D2 apareceu que a tela anunciava "excluída" mesmo quando a exclusão falhava. Sem corrigir isso, o bloqueio da API não seria visto.
- **Revisão em contexto separado.** Achou um bloqueador na especificação (D4), reprovou o design duas vezes antes do código (D6) e apontou a falta de teste automático da FK `Restrict` (D10).
- **Provar que os testes falham.** No D9, a tela foi estragada de propósito e os 6 testes de bloqueio falharam. No D11, os três testes conferidos também falharam sem o código que protegem.
- **Esteira de segurança.** Achou um problema real (nginx vulnerável) e bloqueou o PR de prova.

**O que deu errado ou custou caro:**
- **Custo do fluxo em mudança pequena.** No D1, foram quatro documentos para 15 linhas de código.
- **Ambiente desatualizado.** No D11, a primeira execução da corrida teve 18 falhas porque os contêineres ainda eram os do D10, e a evidência dela foi sobrescrita. No D9, a tela pareceu anunciar uma exclusão que não aconteceu; a causa provável, não confirmada, é uma versão antiga da tela.
- **Falha no próprio roteiro.** No D10, a primeira execução do 8.5 acusou um erro que era do script, e foi preciso repetir.
- **Especificação alterada depois do Gate 1.** Os cenários do registro de falha mudaram no D6, com aceite do PO.

**O que ficou em aberto:**
- **Desempenho não medido.** Nenhum requisito tem meta numérica. A rubrica do curso cita "desempenho medido" no nível esperado; não se criou uma meta depois só para cumprir o item.
- **Ciclo completo sozinho.** Pelo guia, a trilha só está finalizada quando o desenvolvedor repete sozinho o ciclo completo em uma mudança nova. Isso ainda não aconteceu.
- **Registro de falha.** Faltam a base legal, o prazo de guarda e um destino durável.
- **Segurança.** O ZAP não faz login, a análise do C# foi parcial e há itens no backlog, como o texto de erro interno devolvido ao usuário (`estudo/d12/triagem.md`).
- **Limites dos testes.** A prova de mutação do D9 cobriu só os testes de bloqueio, e a revisão do código do D11 não teve contexto independente.

**Na minha avaliação:**
- **SDD e OpenSpec ao mesmo tempo ficou confuso.** Eu separaria: primeiro o ciclo sem o OpenSpec, para entender o SDD, e em seguida com o OpenSpec, para entender melhor cada passo.
- **A ordem das etapas ficou nebulosa.**
- **Azure DevOps complicou.** O percurso deveria focar no GitHub, cujo funcionamento tivemos de buscar à parte.
- **Coisas demais ao mesmo tempo.** Eu focaria em uma de cada vez: a exclusão de categoria e, em algo totalmente separado, as mensagens de erro. Este foi um erro meu, de primeira vez.

**O que eu faria diferente (além do que está acima; sugestões do agente):**
- Perguntar no D3 se há meta de desempenho e registrar o número ou o motivo de não haver.
- Reconstruir os contêineres antes de cada roteiro e guardar cada execução em um arquivo próprio.
- Escrever os testes antes do código e vê-los falhar, em vez de provar isso depois.
- Montar a esteira de segurança antes da implementação, e não no último módulo.
- Usar o critério de rigor do D1 para escolher entre o fluxo completo e a alteração direta.

## Módulos

| Data e módulo | Papel exercido | Leitura finalizada | Exercício e evidência | Erros, decisões e próxima ação |
|---|---|---|---|---|
| 15/12/2026 · D1 | Desenvolvedor | Finalizada: Fundamentos do guia, OpenSpec README e Concepts, visão geral e boas práticas do Claude Code. | Rodada 1 (pedido informal) e rodada 2 (`/openspec-propose` + `/openspec-apply-change`) da mudança "validar categoria da transação". Evidência: mudança `openspec/changes/validar-categoria-transacao/`, commit `85d0183`, seções "D1" deste diário. | Rodadas feitas na mesma sessão, com contexto prévio do repositório. Suposição incorreta evitada: 404 no corpo contra HTTP 400 real, e edição fora do escopo. Módulo finalizado pelo desenvolvedor em 15/12/2026, com o checklist marcado. Sem testes no projeto (D9). Próxima ação: D2. |
| 15/12/2026 · D2 | PO | Finalizada: Mapeamento por exemplos e Fluxos comuns do Claude Code. | Entrevista socrática, `/openspec-explore`, mapa de impacto, hipóteses e mapa de exemplos em `estudo/d2/`. | Entrevista conduzida na mesma sessão do agente, com o desenvolvedor respondendo como PO. Principal achado: a tela diz "excluída" mesmo se a exclusão falhar. 5 perguntas abertas para o D3. Módulo finalizado pelo desenvolvedor em 15/12/2026, com o checklist marcado. Próxima ação: D3. |
| 16/12/2026 · D3 | Desenvolvedor e PO | Finalizada: requisitos e cenários, Anexo A, Anexo B (etapa 2), OpenSpec Commands e referência Gherkin. | Mudança `openspec/changes/impedir-exclusao-categoria-com-lancamentos/` (proposal e delta com 10 requisitos, validada) e `docs/vocabulario.md`. Evidência: pasta da mudança e seção "D3" deste diário. | Pendentes: `design.md` e `tasks.md` (D6 e D7). Não há decisões do PO em aberto. Módulo finalizado pelo desenvolvedor em 16/12/2026, com o checklist marcado. Próxima ação: D4. |
| 16/12/2026 · D4 | PO | Finalizada: checklist do Gate 1, prompts SBVR-4 e SEG-1, subagentes no Claude Code e como escrever Gherkin melhor. | Revisão da mudança `impedir-exclusao-categoria-com-lancamentos` em contexto separado (revisor crítico e de segurança), decisões do PO aplicadas, `design.md` só com Context. Evidência: pasta da mudança, `docs/vocabulario.md` e seção "D4" deste diário. | Gate 1 aprovado no papel de PO em 16/12/2026. Base legal do registro de falha (H8) segue em aberto para o encarregado de dados. Módulo finalizado pelo desenvolvedor em 16/12/2026, com o checklist marcado. Próxima ação: D5. |
| 16/12/2026 · D5 | Desenvolvedor | Confirmado pelo desenvolvedor em 21/12/2026: Memória e CLAUDE.md e Configurações do Claude Code. | Mapa de comandos verificados (`estudo/d5/01-mapa-de-comandos.md`), `CLAUDE.md` reescrito, `openspec/config.yaml` com `context` e `rules`, bloqueios em `.claude/settings.json`, proposta de teste e conferência das regras em `estudo/d5/`. Evidência: seção "D5" deste diário. | Sessão nova compilou e testou; execução comprovada pelo Docker na sessão principal. Pendências: `dotnet format` falha em Api, Core e Web; handlers devolvem erro interno ao usuário (D12); checagem de saúde do Web falha. Módulo finalizado pelo desenvolvedor em 16/12/2026, com o checklist marcado. Próxima ação: D6. |
| 18/12/2026 · D6 | PO e arquiteto | Confirmado pelo desenvolvedor em 21/12/2026: leituras do D6 (ver o guia do curso). | Mapa de impacto, alternativas e decisões em `estudo/d6/`; `design.md`, `tasks.md` (44 tarefas) e ADRs 0001 a 0004; três revisões do Gate 2 em contexto separado. Evidência: pasta da mudança, `docs/adr/` e seção "D6" deste diário. | Gate 2 aprovado com ressalvas pelo PO em 18/12/2026. Spec alterada depois do Gate 1 (erro completo), aceita. Demandas separadas em `estudo/d6/04-demandas-separadas.md`. Próxima ação: D7. |
| 18/12/2026 · D7 | Desenvolvedor e PO | Confirmado pelo desenvolvedor em 21/12/2026: Árvores de trabalho do Git e Anexo B, etapa 3. | `tasks.md` revisado (56 tarefas), análise e mapa de dependências em `estudo/d7/`. Evidência: pasta da mudança, `estudo/d7/` e seção "D7" deste diário. | Sete decisões do PO (D7-1 a D7-7). Sem teste de carga (sem requisito de desempenho). Próxima ação: D8. |
| 21/12/2026 · D8 | Desenvolvedor | Confirmado pelo desenvolvedor em 21/12/2026: Anexo C (testes de caracterização), Anexo B etapa 4, Fluxos comuns do Claude Code e Pro Git. | Implementação dos grupos 1 a 6 da mudança em 14 commits; 80 testes passando; migration reversível ensaiada no Docker. Evidência: `estudo/d8/` (01 a 09), `tasks.md` (33 de 56 marcadas) e seção "D8" deste diário. | 19 descobertas, nenhuma contradiz a spec. Pendentes: grupo 7 (Playwright), grupo 8 (roteiros), 1.2b, 9.1b, 9.2, 9.3 e 9.5. Avisos NuGet logo depois. Próxima ação: D9. |
| 21/12/2026 · D9 | Desenvolvedor | Confirmado pelo desenvolvedor em 22/12/2026: Anexo C (critérios de passagem até a matriz), boas práticas do Playwright, visualizador de traces, documentação do k6 e teste de caracterização. | 104 testes de unidade e contrato, 24 testes Playwright, matriz cenário → teste e cobertura de 98,7% (local). Evidência: `estudo/d9/` (01 a 05), `testes.md`, `tasks.md` (43 de 56 marcadas) e seção "D9" deste diário. | Prova de mutação nos testes de bloqueio. Sem esteira e sem requisito de desempenho. "Antes de avançar" marcado pelo desenvolvedor em 22/12/2026, com as ressalvas anotadas nos itens. Pendentes: 7.10, grupo 8, 1.2b, 9.1b, 9.2, 9.3 e 9.5. Próxima ação: D10. |
| 22/12/2026 · D10 | PO (aceite) e desenvolvedor | Confirmado pelo desenvolvedor em 22/12/2026: revisão com agente independente, `verify` e `archive`, Anexo B etapa 4 e matriz no Anexo C. | Roteiros no Docker, verificação OpenSpec, revisão independente, relatório de aceite e arquivamento. 138 testes e 24 Playwright. Evidência: `estudo/d10/`, `openspec/specs/` e seção "D10" deste diário. | Aceito com ressalvas pelo PO em 22/12/2026. PR aberto em `estudo-d10` (claudestore-estudo, número 1). Próximas ações: merge e D11. |
| 22/12/2026 · D11 | PO (decisão e aceite) e desenvolvedor | Confirmado pelo desenvolvedor em 22/12/2026: Anexo B, etapa 5. | Mudança de requisito: o bloqueio informa a quantidade de lançamentos. Proposta, implementação, verificação e arquivamento; 150 testes e 29 Playwright. Evidência: `estudo/d11/`, `openspec/changes/archive/` e seção "D11" deste diário. | Aceito pelo PO em 22/12/2026. Revisão do código sem contexto independente. PR aberto em `estudo-d11` (claudestore-estudo, número 2). Próximas ações: merge e D12. |
| 23/12/2026 · D12 | Desenvolvedor | Confirmado pelo desenvolvedor em 28/12/2026: leituras do D12. | Permissões do agente, gatilho do OpenSpec, esteira SAST, SCA e DAST, triagem, proteção da `main` e prova do bloqueio. Evidência: `estudo/d12/`, `.github/`, PR 3 e PR 6 e seção "D12" deste diário. | nginx vulnerável achado e corrigido. Backlog em `estudo/d12/triagem.md`. Sem Azure DevOps (issues do GitHub). Módulo finalizado pelo desenvolvedor em 28/12/2026, com o checklist marcado. Próxima ação: conferir o projeto final. |
