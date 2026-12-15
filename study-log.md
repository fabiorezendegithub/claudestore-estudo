# Diário de estudo — Trilha SDD com OpenSpec

**Meta semanal:** 8 a 10 horas por semana (conclusão estimada em cerca de 6 semanas).

## Decisões iniciais

- **Repositório de estudo:** cópia pessoal do ClaudeStore (`C:\dev\ClaudeStore-estudo`), branch `estudo-d1`.
- **Mudança escolhida:** validar a categoria ao criar ou editar uma transação (hoje um `CategoryId` inválido volta como erro 500 com a mensagem da exceção).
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

## Módulos

| Data e módulo | Papel exercido | Leitura concluída | Exercício e evidência | Erros, decisões e próxima ação |
|---|---|---|---|---|
| 15/12/2026 · D1 | Desenvolvedor | Concluída: Fundamentos do guia, OpenSpec README e Concepts, visão geral e boas práticas do Claude Code. | Rodada 1 (pedido informal) e rodada 2 (`/openspec-propose` + `/openspec-apply-change`) da mudança "validar categoria da transação". Evidência: mudança `openspec/changes/validar-categoria-transacao/`, commit `85d0183`, seções "D1" deste diário. | Rodadas feitas na mesma sessão, com contexto prévio do repositório. Suposição incorreta evitada: 404 no corpo contra HTTP 400 real, e edição fora do escopo. Módulo concluído pelo desenvolvedor em 15/12/2026, com o checklist marcado. Sem testes no projeto (D9). Próxima ação: D2. |
