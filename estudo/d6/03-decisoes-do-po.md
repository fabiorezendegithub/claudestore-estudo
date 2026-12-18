# D6 — Decisões do PO sobre o design

Registro das escolhas feitas por grupo, a partir de `estudo/d6/02-alternativas.md`. Vão para o `design.md` no passo 3.

| Grupo | Decisão | Data |
|---|---|---|
| A. Bloqueio, cascata e corrida | **A2:** checar no handler e trocar a FK para `Restrict` com migration nova; a violação de FK (`23503`) vira bloqueio. A migration só será escrita na implementação (D8), com a confirmação do usuário. | 17/12/2026 |
| B. Como o resultado chega à tela | **B1:** só na exclusão de categoria, o Web usa o status HTTP e a mensagem do corpo; `Response<T>` não muda. A correção global (B2) fica para outra mudança, candidata a ADR. | 17/12/2026 |
| C. Status na API | **C1:** o handler devolve o código no `Response` e o endpoint traduz com um `switch` explícito (200, 409, 400, 500), só na exclusão de categoria; 404 vira 400 neste método; o 500 leva texto fixo. `ICategoryHandler` não muda. Atualizar a frase do `CLAUDE.md` sobre HTTP 400 na implementação. | 17/12/2026 |
| D. Mensagens, falha de comunicação e pedido repetido | **D1:** a API monta a mensagem de bloqueio e o Web monta a genérica; o handler do Web devolve resposta só para 200, 409, 400 e 500 e lança exceção nos demais casos (falha de comunicação, 401, status inesperado, corpo ilegível); a tela guarda os ids em andamento em `OnDeleteAsync` (saem no `finally`) e desabilita o botão. Sessão expirada segue fora do escopo (decisão do D3). | 17/12/2026 |
| E. Registro de falha | **E2:** interface própria de registro de falha (`AddTransient`), que aplica a máscara de e-mail por `***` e grava data e hora UTC, id da categoria e id numérico do usuário (lido do cookie, no endpoint) pelo `ILogger`; não grava em tabela do banco. **Erro completo = detalhe técnico inteiro, com pilha e exceções internas, sempre mascarado.** | 17/12/2026 |
| F. Migração, testes e consulta | **F1:** consulta `AnyAsync` por `CategoryId` e `UserId` do dono; sem pacote novo; testes automáticos de máscara, `Response`, `switch` de status, `IFailureLog` e, com referência de projeto ao Web, do handler e de `OnDeleteAsync`; bloqueio e preservação (banco) por roteiro manual contra o PostgreSQL do Docker, com evidência em `estudo/`. Reavaliar testes com PostgreSQL real (F2) no D9. `Down` da migration volta a FK para `Cascade`. | 17/12/2026 |
| F (complemento). Playwright | Os testes de interface entram nesta mudança (não ficam para o D9), conforme a regra do `config.yaml`: Playwright para .NET (pacote `Microsoft.Playwright` e download dos navegadores) em projeto separado `ClaudeStore.E2E` (xUnit), rodando contra a aplicação no Docker e fora do `dotnet test` padrão (a definição de finalizado passa a exigir rodar o E2E antes de finalizar a mudança, mas ele não entra no `dotnet test`; as seções "Comandos" e "Definição de finalizado" do `CLAUDE.md` são atualizadas na implementação). Registrado como decisão G no `design.md` e em `docs/adr/0003-testes-de-interface-com-playwright-fora-do-dotnet-test.md`. Um teste por cenário observável na interface; status HTTP, log e FK ficam em unidade ou roteiro manual. Pacote novo e instalação dos navegadores exigem confirmação do usuário. Riscos: navegadores de centenas de MB, conta e dados de teste no banco local, dependência do Docker, testes mais lentos. Não verificado nesta máquina. | 17/12/2026 |
| H7. Guarda do registro de falha | O registro de falha é guardado **sem prazo** ("para sempre"). Avisos: (1) o destino atual, o console da API, não é durável e se perde quando o contêiner é recriado; o destino durável ainda está por decidir (demanda separada); (2) "sem prazo" conflita com o princípio da necessidade da LGPD (guardar só pelo tempo necessário à finalidade); risco aceito pelo PO, a revisar com o encarregado de dados. H8 (base legal) segue em aberto: provável legítimo interesse, a confirmar. A spec não muda (Gate 1). Registrado no `design.md` (H7, decisão E e Risks). | 17/12/2026 |

## Fora do escopo, a registrar como demanda separada

- Criar lançamento com falha aparece na tela como sucesso (defeito do `Response`, ver grupo B), com possível texto técnico exibido.
- Corrigir `Response<T>` e `PagedResponse<T>` para todas as telas (B2): mudança própria, com ADR.

## Ajustes pendentes nos artefatos aprovados

- Spec: os cenários do registro de falha diziam que o erro completo é "exatamente `Connection refused`"; **feito:** ajustados para o detalhe técnico inteiro, mascarado (decisão E). Por ser alteração posterior ao Gate 1, ela será registrada no `study-log.md` (a fazer pelo usuário).
- `design.md`: a frase "não há projeto de testes" **foi retirada** (o `ClaudeStore.Tests` existe); **feito**.
