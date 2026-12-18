# D7 — Análise do `tasks.md` (impedir-exclusao-categoria-com-lancamentos)

Análise feita sobre `openspec/changes/impedir-exclusao-categoria-com-lancamentos/` (`tasks.md`, `design.md`, `proposal.md`, `specs/categorias/exclusao-de-categoria/spec.md`), `docs/adr/0001` a `0004`, `openspec/config.yaml` e `CLAUDE.md`. Nenhum artefato existente foi alterado. Não foram rodados `openspec` nem `dotnet`.

Conferido no código (leitura, 18/12/2026):

- `CategoryMapping.cs:41` e `TransactionMapping.cs:52` declaram a **mesma** relação com `DeleteBehavior.Cascade` (as duas precisam mudar na 4.2).
- `DeleteCategoryEndpoint.HandleAsync` é `private`; devolve `Ok` ou `BadRequest` por `IsSuccess`; `UserId = user.Identity?.Name`.
- `ClaudeStore.Tests.csproj` referencia só Core e Api; não há `InternalsVisibleTo` em nenhum `.csproj`.
- `Web CategoryHandler.DeleteAsync` (linhas 28 a 33) chama `ReadFromJsonAsync` em qualquer status.
- `ListCategoriesPage.OnDeleteButtonClickedAsync` é `async void`, chama `DialogService.ShowMessageBoxAsync` e `StateHasChanged()`; `OnDeleteAsync` é `public`.

Totais: 44 tarefas, 15 requisitos e 50 cenários na spec.

## 1. Intenção única

| Tarefa | Intenções misturadas | Divisão sugerida (cada uma até meio dia) |
|---|---|---|
| 1.2 | (a) log do EF com o banco parado; (b) log do EF no bloqueio por `23503`. A parte (b) **só pode acontecer depois da 4.3**: com a FK em `CASCADE`, a exclusão nunca gera `23503` | **1.2a** log com banco parado (antes, como hoje); **1.2b** log no `23503`, depois da 4.3 (pode ser feita junto da 8.4) |
| 4.4 | (a) gerar o script SQL de reversão; (b) ensaiar `Down` e reaplicar (comando do usuário); (c) registrar a versão do `dotnet-ef` | **4.4a** gerar e guardar o script + versão do `dotnet-ef`; **4.4b** ensaio do `Down` e reaplicação no Docker (usuário roda) |
| 5.2 | (a) função estática `IsForeignKeyViolation` e seu teste; (b) regra de bloqueio (busca por `Id`+`UserId`, `AnyAsync`, 409, 400, 200); (c) caminho de falha (500 com texto fixo, `IFailureLog` no construtor) | **5.2a** função estática + teste (se a `PostgresException` for construível; não verificado); **5.2b** busca, `AnyAsync`, 409/400/200 e `catch` do `23503` (decisões A e C); **5.2c** `catch` geral, 500 e chamada ao `IFailureLog` (decisão E) |
| 9.1 | Quatro seções do `CLAUDE.md` com origens diferentes: Estrutura/Comandos/Definição de finalizado (E2E, G) e Convenções/Dono dos dados (C, E, 1.1) | **9.1a** Convenções e Dono dos dados (depois de 5.3 e 1.1); **9.1b** Estrutura, Comandos e Definição de finalizado (depois de 7.2). Mesmo arquivo: em sequência, nunca em paralelo |
| 3.2 (opcional) | Interface + implementação + campos/UTC + máscara aplicada + "exceção nunca como objeto" | **3.2a** interface e implementação com campos e UTC; **3.2b** máscara aplicada ao `ToString()` e asserção de que a exceção não vai como objeto ao `ILogger` |
| 7.8 (opcional) | Cenários confirmados (API parada, banco parado) e candidatos não verificados (offline, sessão expirada) | **7.8a** confirmados; **7.8b** candidatos, com registro do que não reproduzir (alimenta 8.6) |

Ordem incoerente com a numeração: **7.9** (sem paralelismo e controle de contêineres) é pré-requisito da 7.8 (que para contêineres) e deveria vir antes dela (sugestão: virar 7.4, empurrando as demais).

## 2. Rastreabilidade

| Tarefa | Requisito(s) da spec | Decisão / ADR / risco |
|---|---|---|
| 1.1 | Registro de falha da exclusão; Registro de falha sem dados pessoais | E; risco "Identificador numérico via claim `NameIdentifier`" |
| 1.2 | Registro de falha sem dados pessoais (config.yaml: logs sem dado pessoal) | Risco "Logs do EF Core sem máscara"; risco "`Error` do EF no bloqueio" |
| 1.3 | (apoio a B e D) | F |
| 1.4 | Registro de falha sem dados pessoais | Risco "Logs do EF Core sem máscara" |
| 2.1 | Bloqueio; Preservação; Status | Trechos legados; A; F |
| 2.2 | Status | C (visibilidade) |
| 2.3 | Status; Resposta idêntica | Trechos legados; C |
| 2.4 | Anúncio de exclusão somente quando ela ocorreu | Trechos legados; B; ADR 0002 |
| 2.5 | Status (cliente); Mensagem genérica na falha de comunicação | Trechos legados; B; D |
| 2.6 | Anúncio; Mensagem genérica na falha inesperada | Trechos legados; D |
| 3.1 | Registro de falha sem dados pessoais | E; ADR 0001 |
| 3.2 | Registro de falha da exclusão; Registro de falha sem dados pessoais | E; ADR 0001 |
| 3.3 | Registro de falha da exclusão | E |
| 4.1 a 4.4 | Preservação dos lançamentos (inclusive a corrida) | A; ADR 0004; Migration Plan |
| 5.1 | Registro de falha da exclusão; Registro de falha sem dados pessoais | E |
| 5.2 | Bloqueio; Exclusão sem lançamentos; Somente o dono; Status; Sem detalhe técnico; Registro de falha | A; C; E; F; risco "Captura do `23503`" |
| 5.3 | Status; Resposta idêntica; Sem detalhe técnico | C |
| 5.4 | Status (500); Registro de falha | E; F |
| 6.1 | Status (cliente); Mensagem genérica na falha de comunicação | B; D; riscos "Status futuro" e "Sessão expirada" |
| 6.2 | Anúncio; Mensagem de bloqueio; Mensagem genérica (inesperada e comunicação) | D |
| 6.3 | Pedido repetido de exclusão em andamento | D |
| 7.1 a 7.3, 7.9, 7.10 | (infraestrutura dos testes de interface) | G; ADR 0003; config.yaml (regra Playwright) |
| 7.4 | Bloqueio; Mensagem de bloqueio; Anúncio | G |
| 7.5 | Exclusão sem lançamentos; Bloqueio; Mensagem de bloqueio; Mensagem genérica; Anúncio; Somente o dono; Recusa sem autenticação | G |
| 7.6 | Anúncio; Mensagem genérica na falha de comunicação | G |
| 7.7 | Pedido repetido | G |
| 7.8 | Anúncio; Mensagem genérica (inesperada e comunicação) | G |
| 8.1 | Bloqueio; Preservação; Registro de falha | F |
| 8.2 | Exclusão sem lançamentos; Preservação | F |
| 8.3 | Somente o dono; Resposta idêntica; Recusa sem autenticação | C; F |
| 8.4 | Preservação (corrida); Registro de falha | A; risco "Captura do `23503`" |
| 8.5 | Status (500); Mensagem genérica; Sem detalhe técnico; Registro de falha; Sem dados pessoais | E; F |
| 8.6 | Cenários de interface não reproduzidos | G |
| 9.1 | — | C; G; ADR 0001; ADR 0003 |
| 9.2 | — | Non-Goals; ADR 0002; H7; H8; risco "Lado oposto da corrida" |
| 9.3 | — | Risco "`Error` do EF no bloqueio por `23503`" |
| 9.4 | — | Definição de finalizado (`CLAUDE.md`) |

**Tarefas sem origem: nenhuma.** Origem só implícita: 7.9 (vem do risco de instabilidade da decisão G, não citado na tarefa).

**Requisitos/decisões sem tarefa:**

- Os 15 requisitos e as decisões A a G têm tarefa.
- **Migration Plan, "Implantação em Supabase"** e a Open Question "Supabase": nenhuma tarefa pergunta ao usuário se há base Supabase nem prevê conferir a FK antes e depois lá.
- **Risco "Sessão expirada"** (não se sabe se a API devolve 401 ou redirecionamento): 6.1 trata os dois casos, mas nenhuma tarefa verifica qual ocorre de fato (só a candidata da 7.8).
- **H8** (base legal): só é "conferida como registrada" na 9.2; a resposta depende do encarregado de dados, fora da mudança (aceitável).

## 3. Testes por nível

Legenda: U = unidade (`dotnet test`), PW = Playwright, M = roteiro manual. "Contrato" aqui é o teste de unidade do endpoint com `ICategoryHandler` simulado (5.3) e do cliente com `HttpMessageHandler` simulado (6.1); não há teste de contrato com servidor real.

| # | Requisito / cenário | U / contrato | PW | M |
|---|---|---|---|---|
| R1 | **Bloqueio da exclusão de categoria com lançamentos** | | | |
| 1 | Categoria com exatamente um lançamento antigo recebe bloqueio | — | 7.4 | 8.1 |
| 2 | Lançamento sem data de pagamento também bloqueia | — | 7.4 | 8.1 |
| 3 | Depósito com recebimento futuro também bloqueia | — | 7.4 | 8.1 |
| 4 | Categoria que perdeu o único lançamento não recebe bloqueio | — | 7.5 | 8.1 |
| R2 | **Exclusão de categoria sem lançamentos** | | | |
| 5 | Categoria vazia é excluída | — | 7.5 | 8.2 |
| 6 | Categoria esvaziada passa a poder ser excluída | — | 7.5 | 8.2 |
| R3 | **Mensagem de bloqueio com motivo e orientação** | | | |
| 7 | Bloqueio informa a mensagem de bloqueio | 6.2 | 7.4 | — |
| 8 | Bloqueio não mostra a mensagem genérica de falha | 6.2 | 7.4 | — |
| 9 | Exclusão concluída não mostra a mensagem de bloqueio | 6.2 (implícito) | 7.5 | — |
| R4 | **Preservação dos lançamentos** | | | |
| 10 | Exclusão concluída não afeta lançamentos de outra categoria | — | — | 8.2 |
| 11 | Bloqueio preserva os lançamentos | — | — | 8.1 |
| 12 | Lançamento registrado durante a exclusão não é excluído | 5.2 (função estática, condicional) | — | 8.4 |
| R5 | **Somente o dono exclui a categoria** | | | |
| 13 | Dono exclui a própria categoria vazia | — | 7.5 | 8.3 |
| 14 | Outro usuário tenta excluir categoria com lançamentos | — | — | 8.3 |
| 15 | Outro usuário tenta excluir categoria vazia | — | — | 8.3 |
| R6 | **Resposta idêntica** | | | |
| 16 | Respostas idênticas para inexistente e de outro usuário | 5.3 | — | 8.3 |
| 17 | Lançamentos da categoria de outro usuário não mudam a resposta | 5.3 | — | 8.3 |
| R7 | **Recusa de pedido sem autenticação** | | | |
| 18 | Pedido sem autenticação é recusado | — | — | 8.3 (não enumerado) |
| 19 | Pedido sem autenticação de categoria vazia é recusado | — | — | 8.3 (não enumerado) |
| 20 | Pedido sem autenticação de categoria inexistente é recusado | — | — | 8.3 (não enumerado) |
| 21 | Pedido do dono autenticado não é recusado | — | 7.5 | — |
| R8 | **Status da resposta da exclusão** | | | |
| 22 | Exclusão concluída devolve 200 | 5.3, 6.1 | — | 8.2 |
| 23 | Bloqueio devolve 409 | 5.3, 6.1 | — | 8.1, 8.4 |
| 24 | Categoria não encontrada devolve 400 | 5.3, 6.1 | — | 8.3 |
| 25 | Falha inesperada devolve 500 | 5.3, 6.1, 5.4 (condicional) | — | 8.5 |
| R9 | **Anúncio de exclusão somente quando ela ocorreu** | | | |
| 26 | Exclusão concluída é anunciada | 6.2 | 7.5 | — |
| 27 | Bloqueio não é anunciado como exclusão | 6.2 | 7.4 | — |
| 28 | Categoria não encontrada não é anunciada como exclusão | 6.2 | 7.6 | — |
| 29 | Falha inesperada não é anunciada como exclusão | 6.2 | 7.8 | — |
| 30 | Falha de comunicação não é anunciada como exclusão | 6.1, 6.2 | 7.8 (candidata) | 8.6 (se PW falhar) |
| R10 | **Mensagem genérica na falha inesperada** | | | |
| 31 | Falha inesperada mostra somente a mensagem genérica | 6.2 | 7.8 | 8.5 |
| 32 | Exclusão concluída não mostra a mensagem genérica | 6.2 (implícito) | 7.5 | — |
| R11 | **Mensagem genérica na falha de comunicação** | | | |
| 33 | Servidor indisponível mostra a mensagem genérica | 6.1, 6.2 | 7.8 | — |
| 34 | Sem conexão mostra a mensagem genérica | 6.1, 6.2 | 7.8 (candidata) | 8.6 (se PW falhar) |
| 35 | Sessão expirada mostra a mensagem genérica | 6.1, 6.2 | 7.8 (candidata) | 8.6 (se PW falhar) |
| 36 | Pedido processado pelo servidor não é tratado como falha de comunicação | 6.1, 6.2 | 7.6 | — |
| R12 | **Resposta da exclusão sem detalhe técnico** | | | |
| 37 | Falha inesperada sem detalhe técnico na resposta | 5.3 (só repasse), 5.4 (condicional) | — | 8.5 |
| 38 | Bloqueio traz somente a mensagem de bloqueio | 5.3 (só repasse) | — | 8.1 (não pede conferir o corpo) |
| R13 | **Registro de falha da exclusão** | | | |
| 39 | Falha inesperada é registrada | 3.2, 5.4 (condicional) | — | 8.5 |
| 40 | Horário local diferente de UTC é registrado em UTC | 3.2 | — | — |
| 41 | Bloqueio não gera registro de falha | 5.2 (função estática, condicional) | — | 8.1, 8.4 |
| 42 | Falha de comunicação não exige registro de falha | 6.2 (ver observação) | — | — |
| R14 | **Registro de falha sem dados pessoais** | | | |
| 43 | Registro de falha identifica o usuário pelo número interno | 3.2, 5.1 | — | 8.5 |
| 44 | Registro de falha não contém valores de lançamentos | 3.2 | — | — |
| 45 | Texto do erro com nome e valor é mantido | 3.1 | — | — |
| 46 | E-mail no erro completo é substituído por "***" | 3.1 | — | 8.5 |
| 47 | Cada e-mail do erro completo é substituído | 3.1 | — | — |
| 48 | Erro sem e-mail é registrado sem alteração | 3.1 | — | — |
| R15 | **Pedido repetido de exclusão em andamento** | | | |
| 49 | Confirmação repetida durante a exclusão | 6.3 | 7.7 | — |
| 50 | Novo pedido depois que o anterior terminou | 6.3 | 7.7 | — |

**Cenários sem nenhuma tarefa de teste: 0.**

Pontos fracos:

- **Só roteiro manual (8 cenários):** 10, 11, 14, 15, 18, 19, 20 e, na prática, 12 (a unidade da 5.2 é condicional). Decorre da decisão F (sem banco nos testes); está declarado no design.
- **8.3 não enumera** os três cenários de "Recusa de pedido sem autenticação" (com lançamentos, vazia, inexistente); sugerir listá-los.
- **8.1 não pede conferir o corpo** da resposta (cenário 38: mensagem exata e nenhum texto de exceção).
- **Cenários 37 e 38 na unidade:** a 5.3 testa só que o endpoint repassa o `Response`; quem garante "sem `ex.Message`" é o handler (5.2), sem teste automático, salvo a 5.4.
- **Cenário 42 na 6.2:** a tarefa pede "assertar que o `IFailureLog` não é chamado" num teste da tela do Web, mas o `IFailureLog` é registrado em `BuilderExtension` da Api (decisão E) e o Web não o enxerga. Onde a interface vai morar ainda não existe no código (**não verificado**). Sugestão: tratar o cenário como satisfeito por construção (o Web não registra falha) e tirar a asserção da 6.2.
- **Cenários 30, 34 e 35:** dependem de candidatas não verificadas da 7.8; a regra do `config.yaml` (um Playwright por cenário observável) fica em risco se não reproduzirem.

**Caracterização antes da alteração:**

| Trecho alterado | Tarefa que altera | Caracterização antes | Situação |
|---|---|---|---|
| `CategoryHandler.DeleteAsync` (Api) | 5.2 | 2.1 (manual) | OK |
| FK `CASCADE` (`CategoryMapping`, `TransactionMapping`, snapshot) | 4.2 | 2.1 (confere a FK no banco) | OK, se 2.1 rodar antes da 4.3 |
| `DeleteCategoryEndpoint.HandleAsync` | 5.1, 5.3 | 2.3 (depois só da visibilidade, 2.2) | OK |
| `Response<T>` | não é alterado | 2.4 | OK (documenta o defeito) |
| `Web CategoryHandler.DeleteAsync` | 6.1 | 2.5 | OK |
| `ListCategoriesPage.OnDeleteAsync` | 6.2, 6.3 | 2.6 | OK |
| `ListCategoriesPage.OnDeleteButtonClickedAsync` (`async void`) | 6.3 | **nenhuma** | **Lacuna** |
| `ListCategories.razor` (botão) | 6.3 | **nenhuma** (marcação; coberto depois por 7.7) | Lacuna menor |
| Níveis de log em `appsettings*.json` | 1.4 | 1.2 (a própria verificação) | OK |
| `DeleteCategoryRequest`, `BuilderExtension`, `.csproj` | 5.1, 3.3, 2.2, 1.3 | não se aplica (DTO, registro, configuração) | OK |

Para a lacuna de `OnDeleteButtonClickedAsync`: um teste de unidade exigiria simular `IDialogService.ShowMessageBoxAsync`; **não verificado** se é método da interface (simulável com Moq) ou método de extensão do MudBlazor. Alternativa: passo curto de roteiro manual na 2.1 ou numa 2.7.

**Teste de carga: não se aplica.** O `config.yaml` exige teste de carga só para "requisito de desempenho", que precisa de meta numérica (regra de specs). A spec tem 15 requisitos e nenhum é de desempenho; o design (H1 e "Estratégia de testes") aceita o tempo atual sem meta.

## 4. Dependências

Considera a divisão da seção 1 (1.2a/1.2b, 4.4a/4.4b, 5.2a/b/c, 9.1a/b). Tarefas que usam o PostgreSQL do Docker (2.1, 1.2a, 1.2b, 4.3, 4.4b, 7.10, 8.x) **não correm em paralelo entre si**: várias param contêineres ou mudam a FK.

| Tarefa | Depende de | Pode correr em paralelo com |
|---|---|---|
| 1.1 | — | 1.3, 2.2, 2.4, 3.1 |
| 1.2a | 2.1 (mesmo banco; 1.2a para o banco) | 1.3, 2.2 a 2.6, 3.x |
| 1.2b | 4.3 | 5.x, 6.x (código); junto da 8.4 |
| 1.3 | — | 1.1, 2.1, 2.2, 2.4, 3.1 |
| 1.4 | 1.2a, 1.2b, confirmação do PO | 6.x, 3.x |
| 2.1 | — | 1.1, 1.3, 2.2 a 2.6, 3.x |
| 2.2 | — | 1.1, 1.3, 2.1, 2.4, 3.1 |
| 2.3 | 2.2 | 2.4, 2.5, 2.6, 3.x |
| 2.4 | — | todas do grupo 1 e 2 |
| 2.5 | 1.3 | 2.3, 2.4, 2.6, 3.x |
| 2.6 | 1.3 | 2.3, 2.4, 2.5, 3.x |
| 3.1 | — | 1.x, 2.x |
| 3.2 | 3.1 | 2.x |
| 3.3 | 3.2 | 2.x, 6.x |
| **4.1 (barreira)** | 2.1 (caracterizar o `CASCADE` antes) | — |
| 4.2 | 4.1 | 3.x, 5.1, 5.2a, 6.x |
| 4.3 | 4.2 | 5.x, 6.x (código) |
| 4.4a / 4.4b | 4.3 | 5.x, 6.x (código) |
| 5.1 | 1.1, 2.3 | 4.2, 6.x |
| 5.2a | — | 2.x, 3.x, 6.x |
| 5.2b | 2.1, 5.1, 5.2a | 4.2, 6.x |
| 5.2c | 3.3, 5.2b | 5.3, 6.x |
| 5.3 | 2.3, 5.1 | 5.2b, 5.2c, 6.x |
| 5.4 | 5.2c | 6.x, 7.x (escrita) |
| 6.1 | 2.5 | 5.x, 4.x, 6.2 |
| 6.2 | 2.6 | 5.x, 4.x, 6.1 |
| 6.3 | 6.2 | 5.x, 6.1 |
| **7.1 (barreira)** | — | — |
| 7.2 | 7.1 | 5.x, 6.x |
| 7.3 | 7.2 | 5.x, 6.x |
| 7.9 | 7.2 | 7.3 |
| 7.4 a 7.8 (escrita) | 7.3; 7.8 também 7.9 | entre si (arquivos separados), 5.x, 6.x |
| 7.10 (execução) | 7.4 a 7.9, 4.3, 5.3, 5.2c, 6.1 a 6.3 | nenhuma tarefa de Docker |
| 8.1, 8.2 | 4.3, 5.2b, 5.3 | 9.2 (só leitura) |
| 8.3 | 5.1, 5.3 (e 4.3, se rodar depois da migration) | 9.2 |
| 8.4 | 4.3, 5.2b | 9.2 |
| 8.5 | 5.2c, 3.3 | 9.2 |
| 8.6 | 7.10 | 9.1, 9.3 |
| 9.1a | 1.1, 5.3 | 9.2, 9.3 (não com 9.1b) |
| 9.1b | 7.2 | 9.2, 9.3 (não com 9.1a) |
| 9.2 | — | qualquer |
| 9.3 | 8.4, 1.2b | 9.1, 9.2 |
| 9.4 | todas | — |

**Grupos paralelos** (dentro de cada grupo, tarefas em arquivos diferentes):

| Grupo | Tarefas | Arquivos tocados |
|---|---|---|
| G1 — início | 1.1 (`estudo/`); 1.3 (`ClaudeStore.Tests.csproj`); 2.2 (`ClaudeStore.Api.csproj`, `DeleteCategoryEndpoint.cs`); 2.4 (teste novo em `ClaudeStore.Tests`); 3.1 (arquivo novo de máscara na Api + teste novo); 5.2a (função estática nova + teste); 9.2 (só leitura de `estudo/d6/04-demandas-separadas.md`) | todos diferentes |
| G1-Docker (serial, em paralelo com G1) | 2.1 → 1.2a | banco do Docker, `estudo/` |
| G2 | 2.3 (teste do endpoint); 2.5 (teste do handler do Web); 2.6 (teste da tela); 3.2 (arquivos novos de `IFailureLog` + teste) | arquivos de teste separados; nenhum `.csproj` |
| G3 — trilhas em paralelo | **API:** 3.3 (`BuilderExtension.cs`) → 5.1 (`DeleteCategoryRequest.cs`, `DeleteCategoryEndpoint.cs`) → 5.2b/5.2c (`Api/Handlers/CategoryHandler.cs`) ∥ 5.3 (`DeleteCategoryEndpoint.cs`) → 5.4. **Web:** 6.1 (`Web/Handlers/CategoryHandler.cs`) ∥ 6.2 (`ListCategories.razor.cs`) → 6.3 (`ListCategories.razor.cs`, `ListCategories.razor`). **Banco (após 4.1):** 4.2 (`CategoryMapping.cs`, `TransactionMapping.cs`, `Migrations/*`, snapshot) → 4.3 → 4.4a/4.4b. **E2E (após 7.1):** 7.2 → 7.3 → 7.9 → 7.4 a 7.8 (projeto `ClaudeStore.E2E`, fora da solução) | trilhas sem arquivo em comum |
| G4 — integração (serial no Docker) | 8.1, 8.2, 8.3, 8.4 + 1.2b, 8.5, depois 7.10 | banco e contêineres do Docker, `estudo/` |
| G5 — fechamento | 8.6; 9.1a → 9.1b (`CLAUDE.md`); 9.3; 1.4 se aplicável (`appsettings*.json`); depois 9.4 | — |

**Não paralelizar:** 5.1 com 5.3 (mesmo `DeleteCategoryEndpoint.cs`); 6.2 com 6.3 (mesmo `ListCategories.razor.cs`); 9.1a com 9.1b (mesmo `CLAUDE.md`); a trilha do banco (4.2 a 4.4) com qualquer tarefa que use o Docker; 7.10 com os roteiros 8.x (estado compartilhado dos contêineres); 1.4 com execuções no Docker em andamento.

**Barreiras (confirmação do usuário):** 4.1 bloqueia 4.2 a 4.4 e, por consequência, 1.2b, 8.1, 8.2, 8.4 e 7.10; 7.1 bloqueia 7.2 a 7.10, 8.6 e 9.1b.

Diagrama sugerido:

```mermaid
flowchart LR
  subgraph G1[Início]
    T11[1.1 claim] ; T13[1.3 ref Web] ; T22[2.2 internal] ; T24[2.4 Response] ; T31[3.1 máscara] ; T52a[5.2a FK estática]
  end
  T21[2.1 caract. Api manual] --> T12a[1.2a log banco parado]
  T22 --> T23[2.3 caract. endpoint]
  T13 --> T25[2.5 caract. Web handler]
  T13 --> T26[2.6 caract. tela]
  T31 --> T32[3.2 IFailureLog] --> T33[3.3 registro DI]
  B41{{4.1 confirmação migration}}:::barreira
  T21 --> B41 --> T42[4.2 migration] --> T43[4.3 subir e conferir] --> T44[4.4a/b reversão]
  T11 --> T51[5.1 id numérico]
  T23 --> T51 --> T52b[5.2b bloqueio] --> T52c[5.2c falha 500]
  T52a --> T52b
  T33 --> T52c --> T54[5.4 verificação]
  T51 --> T53[5.3 switch endpoint]
  T25 --> T61[6.1 Web handler]
  T26 --> T62[6.2 tela] --> T63[6.3 pedido repetido]
  B71{{7.1 confirmação Playwright}}:::barreira --> T72[7.2 projeto E2E] --> T73[7.3 dados] --> T79[7.9 sem paralelismo] --> T748[7.4–7.8 testes]
  T43 --> T8x[8.1–8.5 roteiros + 1.2b]
  T53 --> T8x
  T52c --> T8x
  T8x --> T710[7.10 rodar E2E]
  T748 --> T710
  T61 --> T710
  T63 --> T710
  T710 --> T86[8.6] --> T9[9.1a/9.1b, 9.3] --> T94[9.4 finalizado]
  classDef barreira fill:#fdd,stroke:#c00
```

## 5. Decisões para o PO

| # | Decisão | Recomendação |
|---|---|---|
| 1 | Pedir as duas confirmações (4.1 migration e 7.1 Playwright) juntas, logo no início? | **Sim.** Destrava cedo as trilhas do banco e do E2E; a migration, porém, só é criada depois da 2.1 (caracterização do `CASCADE`). |
| 2 | O que fica em paralelo e o que **não** fica? | Paralelo: trilhas API, Web e escrita dos testes E2E (arquivos distintos). **Não paralelo:** a trilha da migration e qualquer tarefa que use o Docker (2.1, 1.2, 4.3, 4.4b, 7.10, 8.x), e tarefas no mesmo arquivo (5.1/5.3, 6.2/6.3, 9.1a/9.1b). |
| 3 | Dividir 1.2, 4.4, 5.2 e 9.1 e mover 7.9 para antes da 7.8? | **Sim.** A parte `23503` da 1.2 é impossível antes da 4.3; a 5.2 mistura três intenções e passa de meio dia. |
| 4 | Criar caracterização de `OnDeleteButtonClickedAsync` (nova 2.7) antes da 6.3? | **Sim**, por roteiro manual curto se `IDialogService` não for simulável (não verificado). Ajustar também: 8.3 enumerar os 3 cenários sem autenticação, 8.1 conferir o corpo da resposta e tirar da 6.2 a asserção sobre `IFailureLog` (o Web não o enxerga). |
| 5 | Criar tarefa para a implantação em Supabase (Open Question sem tarefa)? | **Sim**: tarefa curta perguntando ao usuário se há base Supabase; se houver, conferir a FK antes e depois e ter o script da 4.4a revisado; se não houver, registrar como fora do escopo. |

## Não verificado nesta análise

- Se `IDialogService.ShowMessageBoxAsync` é simulável com Moq.
- Onde o `IFailureLog` vai morar (Core ou Api); ainda não existe no código.
- Tudo o que o próprio `tasks.md` já marca como não verificado (1.1, 1.2, 1.3, 2.5, 4.4, 5.2, 5.4, 7.8, 7.9).
