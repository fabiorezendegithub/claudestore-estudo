# Design

## Context

Motivação e escopo: ver `proposal.md` (Why e What Changes). Requisitos: ver `specs/categorias/exclusao-de-categoria/spec.md`. Termos: ver `docs/vocabulario.md`. Análise que embasa este documento: `estudo/d6/01-mapa-de-impacto-tecnico.md`, `estudo/d6/02-alternativas.md` e `estudo/d6/03-decisoes-do-po.md`.

Estado atual relevante (conferido no código):

- A exclusão de categoria apaga os lançamentos em cascata no banco (`ON DELETE CASCADE` na FK `FK_Transaction_Category_CategoryId` da migração aplicada `20260630061332_InitialPostgres`; `CategoryMapping` e `TransactionMapping` também declaram `DeleteBehavior.Cascade`).
- O endpoint de exclusão (`DeleteCategoryEndpoint.HandleAsync`, `private`) converte qualquer falha em HTTP 400, e o handler (`CategoryHandler.DeleteAsync`, Api) devolve o texto da exceção ("Não foi possível remover a categoria: {ex.Message}").
- A tela de categorias (`ListCategoriesPage.OnDeleteAsync`) anuncia "excluída" sem ler o resultado. No cliente, `IsSuccess` é sempre verdadeiro porque `Response<T>.Code` só tem getter e o construtor `[JsonConstructor]` fixa o código padrão.
- Categorias e lançamentos guardam o e-mail do usuário como dono (`UserId`, preenchido com `user.Identity?.Name`). O registro de falha exige o identificador numérico interno (`User : IdentityUser<long>`).
- A API não usa `ILogger` em nenhum handler hoje.
- Existe o projeto `ClaudeStore.Tests` (xUnit 2.9.3 e Moq 4.21.0), que referencia Core e Api, mas não o Web. Tem um único teste (`DateTimeExtensionsTests`) e nenhum teste de handler, endpoint ou tela. Não há provider de banco para testes (InMemory, Sqlite ou Testcontainers).

Hipóteses aceitas conscientemente:

- **H1, desempenho (não medido):** o tempo de resposta atual basta, segundo o PO. A checagem de lançamentos acrescenta uma consulta por exclusão, apoiada no índice existente `IX_Transaction_CategoryId`. Não há meta numérica.
- **H4, corrida (resolvida pela decisão A):** um lançamento registrado enquanto o pedido de exclusão está em andamento não pode ser excluído. A FK com `Restrict` garante isso no banco (ver Decisions, A).
- **H6, dados existentes obedecem à regra de dono:** os dados atuais obedecem à regra estrutural "o dono de um lançamento é o mesmo dono da categoria a que o lançamento pertence". O PO confirmou que não há lançamento antigo em categoria de outro usuário, e a validação do D1 impede novos casos. Por isso o bloqueio considera só os lançamentos do dono.
- **H7, guarda do registro de falha:** o registro de falha não é apagado por enquanto, sem prazo definido.
- **H8, base legal (em aberto):** a base legal (LGPD) para guardar o identificador do usuário no registro de falha não foi definida. O encarregado de dados deve confirmar.

## Goals / Non-Goals

**Goals**

- Bloquear a exclusão de categoria com lançamentos do dono, no handler e no banco, inclusive na corrida.
- Devolver 200, 409, 400 e 500 na exclusão de categoria, sem detalhe técnico na resposta.
- Mostrar na tela só a mensagem certa para cada resultado e anunciar a exclusão só com 200.
- Registrar a falha inesperada com data e hora em UTC, identificador da categoria, identificador do usuário e erro completo mascarado.
- Evitar o pedido repetido no mesmo ponto de uso.

**Non-Goals**

- Corrigir `Response<T>` e `PagedResponse<T>` para todas as telas (B2): mudança própria, ver `docs/adr/0002-resultado-e-status-http-dos-handlers.md`.
- Mudar o status HTTP ou o texto de exceção dos outros endpoints e handlers.
- Tratar o erro técnico ao criar lançamento na corrida (ver Risks).
- Tratar sessão expirada com redirecionamento ao login.
- Destino durável do registro de falha (H7).
- Testes automáticos com PostgreSQL real (Testcontainers ou equivalente) nesta mudança (ver decisão F).

## Decisions

### A. Bloqueio no handler e FK `Restrict` no banco (A2)

- **Decisão:** `CategoryHandler.DeleteAsync` (Api) busca a categoria por `Id` e `UserId`, verifica se existe lançamento do dono e, se existir, devolve bloqueio. A FK `FK_Transaction_Category_CategoryId` passa de `Cascade` para `Restrict` numa migration nova, com `CategoryMapping`, `TransactionMapping` e o snapshot alterados juntos. Se o `SaveChangesAsync` falhar com violação de FK do PostgreSQL (`PostgresException` com `SqlState` `23503`), o handler devolve **bloqueio** (409, mensagem de bloqueio), **sem** registro de falha e sem repassar o texto do PostgreSQL.
- **Alternativa descartada:** A1 (checar só no handler e manter o `CASCADE`). Não cumpre o cenário da corrida: um lançamento criado entre a checagem e o `Remove` seria apagado; e qualquer outro caminho de exclusão futuro também apagaria lançamentos.
- **Requisitos atendidos:** "Bloqueio da exclusão de categoria com lançamentos", "Exclusão de categoria sem lançamentos", "Preservação dos lançamentos na exclusão de categoria" (inclusive "Lançamento registrado durante a exclusão não é excluído"), "Registro de falha da exclusão" (cenário "Bloqueio não gera registro de falha").
- **Atributo de qualidade que pesou:** confiabilidade dos dados do usuário (o banco garante a preservação em qualquer caminho).
- **Condição de revisão:** se o PO pedir uma exclusão que leve os lançamentos junto (por exemplo, "excluir tudo"), ou se outro tipo de exclusão de categoria for criado.

### B. Status HTTP no handler do Web, só na exclusão (B1)

- **Decisão:** `Web CategoryHandler.DeleteAsync` monta o `Response` com `(int)result.StatusCode` e a `Message` do corpo; não usa o `Code` do corpo. `Response<T>` e `PagedResponse<T>` não mudam.
- **Alternativa descartada:** B2 (corrigir `Response<T>` e `PagedResponse<T>` para todos). Muda o comportamento de todas as telas que leem `IsSuccess` e pede revisão e teste de cada uma; fica para mudança própria (ADR 0002).
- **Requisitos atendidos:** "Anúncio de exclusão somente quando ela ocorreu", "Status da resposta da exclusão" (lado do cliente), "Mensagem de bloqueio com motivo e orientação", "Mensagem genérica na falha inesperada".
- **Atributo de qualidade que pesou:** manutenibilidade (escopo pequeno) e testabilidade (um método).
- **Condição de revisão:** quando a correção global (B2) for aprovada; então B1 vira um caso dela.

### C. Códigos no `Response` e `switch` explícito no endpoint (C1)

- **Decisão:** `CategoryHandler.DeleteAsync` (Api) devolve no `Code` 200 (exclusão concluída), 409 (bloqueio), 400 (categoria não encontrada; o 404 atual vira 400 só neste método) ou 500 (falha inesperada, com texto fixo, sem `ex.Message` e com `Errors` nulo). A busca da categoria por `Id` e `UserId` vem **antes** da checagem de lançamentos. O endpoint traduz o `Code` por um `switch` explícito em 200, 409, 400 e 500; qualquer outro código vira 500. O `.Produces` passa a declarar 409, 400 e 500. `ICategoryHandler` não muda. `HandleAsync` deixa de ser `private` (passa a `internal`, com `InternalsVisibleTo` para `ClaudeStore.Tests`, ou `public`) para ser testável. A frase do `CLAUDE.md` "qualquer falha do handler vira HTTP 400" passa a registrar a exceção da exclusão de categoria.
- **Alternativa descartada:** C2 (enum de resultado novo no Core). Muda `ICategoryHandler`, implementado pela Api e pelo Web; contrato maior para manter nesta mudança.
- **Requisitos atendidos:** "Status da resposta da exclusão", "Somente o dono exclui a categoria", "Resposta idêntica para categoria inexistente e de outro usuário", "Resposta da exclusão sem detalhe técnico", "Recusa de pedido sem autenticação" (já atendido pelo `RequireAuthorization()` do grupo `v1/categories`, sem mudança).
- **Atributo de qualidade que pesou:** manutenibilidade (não mexe na interface compartilhada) e segurança (sem detalhe técnico e sem revelar categoria de outro usuário).
- **Condição de revisão:** se outros endpoints passarem a precisar de 409 ou 500, ou se for adotado um padrão de resultado para todos os handlers (ADR 0002).

### D. O Web separa "respondeu" de "não respondeu" (D1)

- **Decisão:**
  - A API monta a mensagem de bloqueio (com o nome da categoria já buscada); o Web monta a mensagem genérica de falha com o `title` da tela.
  - `Web CategoryHandler.DeleteAsync` devolve `Response` só para 200, 409, 400 e 500; lança exceção nos demais casos (`HttpRequestException`, `TaskCanceledException`, 401, status inesperado, corpo ilegível).
  - `ListCategoriesPage.OnDeleteAsync`: 200 retira da lista e anuncia; 409 e 400 mostram a `Message` da API; 500 mostra a mensagem genérica; o `catch` mostra a mensagem genérica no lugar de `ex.Message`.
  - Pedido repetido: um conjunto de ids em andamento dentro de `OnDeleteAsync` ignora um segundo pedido da mesma categoria; o id sai no `finally`; o botão fica desabilitado enquanto o pedido está em andamento.
- **Alternativa descartada:** D2 (a tela monta todas as mensagens e o handler nunca lança exceção). Duplica o texto de bloqueio na API e na tela, cria a convenção "código 0" e deixa o controle de pedido repetido no `async void`, difícil de testar.
- **Requisitos atendidos:** "Anúncio de exclusão somente quando ela ocorreu", "Mensagem de bloqueio com motivo e orientação", "Mensagem genérica na falha inesperada", "Mensagem genérica na falha de comunicação" (inclusive "Pedido processado pelo servidor não é tratado como falha de comunicação"), "Resposta da exclusão sem detalhe técnico" (na tela), "Pedido repetido de exclusão em andamento".
- **Atributo de qualidade que pesou:** confiabilidade (só anuncia com 200), segurança (`ex.Message` sai da tela) e testabilidade (`OnDeleteAsync` é público).
- **Condição de revisão:** se a API passar a devolver outros status na exclusão, ou se a sessão expirada passar a exigir redirecionamento ao login.

### E. Interface própria de registro de falha (E2)

- **Decisão:** criar uma interface de registro de falha (nome sugerido `IFailureLog`, com `Write(categoryId, userId, exception)`), registrada com `AddTransient` em `BuilderExtension`. A implementação:
  - monta o erro completo como o detalhe técnico inteiro da exceção (mensagem, exceções internas e rastreamento de pilha, isto é, `exception.ToString()`);
  - troca cada endereço de e-mail por `***` por uma função de máscara estática (expressão regular), aplicada **dentro** da implementação;
  - grava pelo `ILogger`, com data e hora em UTC (`DateTime.UtcNow`), identificador da categoria, identificador do usuário e o erro completo já mascarado como campos; **nunca** passa a exceção como objeto ao `ILogger` (isso gravaria o texto sem máscara);
  - não grava em tabela do banco (falharia com o banco fora).
  - O identificador do usuário é lido do cookie no endpoint (claim `NameIdentifier`, **não verificado**, ver Risks) e passado ao handler por uma propriedade nova de `DeleteCategoryRequest`.
- **Alternativa descartada:** E1 (`ILogger<CategoryHandler>` direto no handler). A máscara ficaria em cada `catch`, fácil de esquecer, e o teste do `ILogger` com Moq é trabalhoso. Também descartado: buscar o id no banco (`UserManager`), que falharia justamente quando o banco recusa a conexão.
- **Requisitos atendidos:** "Registro de falha da exclusão", "Registro de falha sem dados pessoais".
- **Atributo de qualidade que pesou:** segurança e LGPD (todo texto passa pela máscara) e testabilidade (handler testado com Moq da interface; máscara com xUnit puro).
- **Condição de revisão:** se H7 exigir destino durável (arquivo ou serviço externo; basta trocar a implementação), se H8 for respondida de forma que impeça guardar o identificador, ou se outro handler precisar registrar falha (ADR 0001).

### F. Consulta `AnyAsync`, testes de unidade sem pacote novo, banco por roteiro manual e interface com Playwright (F1 e complemento)

- **Decisão:** a checagem é `AnyAsync` em `Transaction` com `CategoryId == id && UserId == request.UserId` (existência, não contagem). Em `ClaudeStore.Tests`, nenhum pacote novo: testes automáticos com xUnit e Moq para o que não depende de banco (ver Estratégia de testes), com `ProjectReference` para `ClaudeStore.Web` (referência de projeto, não pacote). Bloqueio, preservação e corrida contra o banco ficam num roteiro manual contra o PostgreSQL do Docker, com evidência em `estudo/`.
- **Complemento, Playwright (decisão do PO, 17/12/2026):** os testes de interface **entram nesta mudança** (regra do `config.yaml`: um teste Playwright por cenário observável na interface). Usa-se Playwright para .NET (pacote `Microsoft.Playwright`, mais o download dos navegadores) em um projeto separado `ClaudeStore.E2E` (xUnit), que roda contra a aplicação no Docker (`docker compose`) e **não** entra no `dotnet test` padrão (a definição de finalizado não muda, mas esses testes são executados antes de finalizar a mudança).
  - **Confirmação obrigatória do usuário:** o pacote novo (`Microsoft.Playwright`) e a instalação dos navegadores exigem confirmação (`CLAUDE.md`, "Instalar programas ou pacotes novos"). Nada disso foi instalado nem verificado até aqui; o funcionamento do Playwright nesta máquina é **não verificado**.
  - **Cenários observáveis na interface (um teste cada, com o nome do cenário no título):** "Bloqueio informa a mensagem de bloqueio", "Bloqueio não mostra a mensagem genérica de falha", "Bloqueio não é anunciado como exclusão", "Exclusão concluída é anunciada", "Exclusão concluída não mostra a mensagem de bloqueio", "Categoria esvaziada passa a poder ser excluída" (via tela), "Categoria vazia é excluída" (via tela), "Servidor indisponível mostra a mensagem genérica" (API parada), "Falha inesperada mostra somente a mensagem genérica" (se reproduzível com o banco parado), "Falha de comunicação não é anunciada como exclusão", "Confirmação repetida durante a exclusão" e "Novo pedido depois que o anterior terminou". Cenários de sessão expirada e de "sem conexão" só entram se forem reproduzíveis no navegador; senão ficam em unidade ou roteiro manual.
  - **Cenários NÃO observáveis na interface (ficam em unidade ou roteiro manual):** status HTTP (200, 409, 400, 500), recusa de pedido sem autenticação, resposta idêntica, ausência de detalhe técnico na resposta, registro de falha e máscara de e-mail (log), preservação dos lançamentos e FK `Restrict` (banco), e a corrida.
  - **Dados de teste:** a conta de teste e os dados (categorias e lançamentos) são criados pelo próprio teste no banco local do Docker, com valores gerados em tempo de execução; nenhum segredo vai para o repositório.
  - **Riscos:** os navegadores baixam centenas de MB; os testes criam conta e dados de teste no banco local; dependem do Docker no ar; são mais lentos que os de unidade e, por isso, ficam fora do `dotnet test` padrão.
  - **Condição de revisão do complemento:** se os testes E2E se mostrarem instáveis ou lentos demais para rodar antes de cada finalização, ou se a decisão sobre pacote ou instalação de navegadores for negada; reavaliar no D9 (inclusive incluir o E2E no CI).
- **Alternativa descartada:** F2 (testes de integração com PostgreSQL real via Testcontainers ou equivalente). Exige pacote novo, Docker obrigatório para `dotnet test` e mudança na definição de finalizado. Reavaliar no D9. InMemory também descartado: não aplica FK nem reproduz a corrida.
- **Requisitos atendidos:** "Bloqueio da exclusão de categoria com lançamentos" (filtro pelo dono, H6), "Exclusão de categoria sem lançamentos"; e, como verificação, todos os requisitos (automática ou manual, ver tabela abaixo).
- **Atributo de qualidade que pesou:** manutenibilidade (sem pacote novo e sem mudar a definição de finalizado), aceitando menor testabilidade do núcleo da regra.
- **Condição de revisão:** no D9; ou antes, se a regra de bloqueio ou de preservação quebrar sem que um teste automático perceba.

### Estratégia de testes por nível

| Nível | O que cobre | Requisitos | Como |
|---|---|---|---|
| Unidade (xUnit e Moq, roda em `dotnet test`) | Função de máscara de e-mail | "Registro de falha sem dados pessoais" | 4 cenários de e-mail da spec, mais o texto com nome e valor mantido |
| Unidade | Implementação de `IFailureLog` (campos, UTC, máscara, exceção nunca passada como objeto) | "Registro de falha da exclusão", "Registro de falha sem dados pessoais" | `ILogger` simulado, exceção com exceção interna |
| Unidade | `switch` de status do endpoint e leitura do identificador do usuário | "Status da resposta da exclusão", "Resposta idêntica para categoria inexistente e de outro usuário", "Resposta da exclusão sem detalhe técnico" | `ICategoryHandler` simulado, `ClaimsPrincipal` montado no teste |
| Unidade | `Response<T>` no JSON (caracterização do `Code` perdido) | apoio a "Anúncio de exclusão somente quando ela ocorreu" | `System.Text.Json`, ida e volta |
| Unidade (com referência ao Web) | `Web CategoryHandler.DeleteAsync` | "Status da resposta da exclusão" (cliente), "Mensagem genérica na falha de comunicação" | `HttpMessageHandler` simulado: 200, 409, 400, 500, 401, sem conexão, corpo ilegível |
| Unidade (com referência ao Web) | `ListCategoriesPage.OnDeleteAsync` | "Anúncio de exclusão somente quando ela ocorreu", "Mensagem de bloqueio com motivo e orientação", "Mensagem genérica na falha inesperada", "Mensagem genérica na falha de comunicação", "Pedido repetido de exclusão em andamento" | Moq de `ICategoryHandler`, `ISnackbar` e `IDialogService` |
| Integração (roteiro manual contra o PostgreSQL do Docker, evidência em `estudo/`) | Handler da Api com banco real: bloqueio, exclusão sem lançamentos, dono, resposta idêntica, FK `Restrict`, corrida (duas sessões), falha inesperada com registro real, pedido sem autenticação | "Bloqueio da exclusão de categoria com lançamentos", "Exclusão de categoria sem lançamentos", "Preservação dos lançamentos na exclusão de categoria", "Somente o dono exclui a categoria", "Resposta idêntica para categoria inexistente e de outro usuário", "Recusa de pedido sem autenticação", "Registro de falha da exclusão" | Swagger ou `curl` e consulta SQL antes e depois |
| Interface (Playwright para .NET, projeto `ClaudeStore.E2E`, fora do `dotnet test` padrão; evidência e trace em `estudo/`) | Mensagem de bloqueio, anúncio só quando a exclusão ocorreu, mensagem genérica com a API parada, pedido repetido, exclusão sem lançamentos | os cenários observáveis na interface listados na decisão F | Web em `http://localhost:5000` e API em `http://localhost:5500` pelo `docker compose` |

- **Playwright:** entra nesta mudança, por decisão do PO (ver decisão F, complemento). Os testes de unidade de `OnDeleteAsync` seguem valendo (rápidos, em `dotnet test`); os E2E cobrem a mesma regra pela tela real. O roteiro manual de interface deixa de ser a cobertura principal e fica só para o que o Playwright não reproduzir. Criar o projeto, instalar o pacote e baixar os navegadores exige confirmação do usuário.
- **Teste de carga:** não se aplica. Não há requisito de desempenho com meta numérica (H1 aceita o tempo atual sem meta).

### Trechos legados sem testes

Precisam de teste de caracterização (que descreve o comportamento atual) **antes** de serem alterados:

| Trecho | Comportamento atual a caracterizar | Forma |
|---|---|---|
| `CategoryHandler.DeleteAsync` (Api) | 404 "Categoria não encontrada"; 200 com exclusão; 500 com `ex.Message`; `CASCADE` apaga os lançamentos | Roteiro manual contra o Docker (sem provider de banco nos testes, F1), com evidência em `estudo/`, antes da migration |
| `DeleteCategoryEndpoint.HandleAsync` | `IsSuccess` → 200; qualquer falha → 400 com o `Response` do handler; `UserId` = `user.Identity?.Name` | Unidade, depois de só mudar a visibilidade de `private` |
| `Response<T>` | `Code` não sobrevive ao JSON; `IsSuccess` sempre verdadeiro no cliente | Unidade (`System.Text.Json`); `Response<T>` não muda (B1), o teste documenta o defeito |
| `Web CategoryHandler.DeleteAsync` | Lê o corpo em qualquer status; sem corpo → `Response(null, 400, ...)` | Unidade com `HttpMessageHandler` simulado, depois da referência ao Web |
| `ListCategoriesPage.OnDeleteAsync` | Ignora o resultado, remove da lista e anuncia "excluída"; no `catch` mostra `ex.Message` | Unidade com Moq, depois da referência ao Web |

## Risks / Trade-offs

- **Captura do `23503`:** se a violação de FK não for capturada como bloqueio, cai no `catch` geral e vira 500 com registro de falha, o que contraria "Bloqueio não gera registro de falha" e não é nenhum dos dois finais aceitos na corrida. Mitigação: teste do caminho do `23503` (unidade, se a exceção puder ser simulada; senão, roteiro manual da corrida).
- **Lado oposto da corrida (fora do escopo):** se a categoria for excluída antes, `TransactionHandler.CreateAsync` (Api, linha 41) recebe a violação de FK e devolve 500 com "Não foi possível criar a transação: {ex.Message}". A spec aceita o final ("o lançamento não é registrado"), mas o texto técnico chega à tela e, pelo defeito do `Response` (B), a tela de criar lançamento o mostra como sucesso. Demanda separada, junto com B2.
- **Fora do escopo, registrado:** B2 (correção global de `Response<T>` e `PagedResponse<T>`); o erro de criar lançamento mostrado como sucesso; o texto de exceção nos outros handlers.
- **Logs do EF Core sem máscara:** o EF registra falhas de comando no nível `Error`, e o nível mínimo `Information` do `appsettings.json` deixa passar. Esse texto sai fora de `IFailureLog`, sem máscara, e pode conter endereço de e-mail (**não verificado**). Isso conflita com o `config.yaml` ("registros de log não expõem dado pessoal"). Tarefa de verificação e, se confirmado, mitigação (por exemplo, subir o nível da categoria `Microsoft.EntityFrameworkCore.Database.Command`).
- **H7 em aberto:** o destino é o console da API; ele se perde quando o contêiner é recriado, o que conflita com "o registro não é apagado". Trocar a implementação de `IFailureLog` quando o destino durável for definido.
- **H8 em aberto:** a base legal para guardar o identificador do usuário no registro de falha não foi definida.
- **Identificador numérico via claim `NameIdentifier` (NÃO VERIFICADO):** nenhum código da Api lê o id do cookie hoje. O Identity costuma gravá-lo no claim `NameIdentifier`, mas isso não foi conferido neste projeto (`AddIdentityCore<User>`, `AddIdentityCookies`, `MapIdentityApi<User>`). Tarefa de verificação antes de alterar o endpoint; se o claim não existir, a decisão E precisa ser revista com o PO.
- **Migração na subida:** a migration roda na inicialização da API. `Restrict` só recusa e nunca apaga dados.
- **Status futuro:** um status novo que a API passe a usar cai, no Web, como falha de comunicação (nunca anuncia exclusão falsa).
- **Sessão expirada:** com 401 ou redirecionamento, o Web mostra só a mensagem genérica (**não verificado** qual dos dois a API devolve).
- **Trade-off de F1:** o núcleo da regra (bloqueio e preservação no banco) não tem teste automático; depende do roteiro manual.
- **Playwright (E2E):** navegadores com centenas de MB; conta e dados de teste criados no banco local; dependência do Docker no ar; testes mais lentos e potencialmente instáveis. Nada disso foi verificado nesta máquina.

## Migration Plan

- **Confirmação obrigatória:** criar ou alterar migration exige confirmação do usuário (`CLAUDE.md`). A migration só é escrita na implementação (D8), depois dessa confirmação.
- **Migration nova:** troca a FK `FK_Transaction_Category_CategoryId` de `Cascade` para `Restrict` (drop e recriação da FK). Precisa de `[DbContext(typeof(AppDbContext))]` e `[Migration("<timestamp>_<Nome>")]` (no `.Designer.cs` ou, se escrita à mão sem ele, na própria classe); sem os atributos o EF não a aplica. Junto: `CategoryMapping`, `TransactionMapping` e `AppDbContextModelSnapshot` com `DeleteBehavior.Restrict`.
- **`Down`:** volta a FK para `Cascade`.
- **Implantação:**
  1. Conferir no banco do Docker, antes, que a FK está com `ON DELETE CASCADE` (evidência em `estudo/`).
  2. Subir a nova versão da API; a migration é aplicada na inicialização.
  3. Conferir no banco que a FK passou a `RESTRICT` e rodar o roteiro manual.
  4. Ordem das versões: API nova com Web antigo não perde dados (o Web antigo segue anunciando "excluída" de forma errada até ser atualizado); API antiga sobre banco já migrado também não perde dados (o `Restrict` recusa, e a API antiga devolveria 400 com detalhe técnico). Subir API e Web juntos (`docker compose up --build`).
- **Reversão:**
  1. Voltar o banco à migration anterior: `dotnet ef database update AddReportsViews --project ClaudeStore.Api` (**não verificado**: nem o comando nesta máquina nem se a ferramenta `dotnet-ef` está instalada; instalá-la exige confirmação).
  2. Voltar a API e o Web à versão anterior.
  3. Atenção: depois da reversão, a exclusão volta a apagar lançamentos em cascata.

## Open Questions

- **H8:** base legal (LGPD) para guardar o identificador do usuário no registro de falha. Responsável: encarregado de dados.
- **H7:** destino durável e prazo de guarda do registro de falha.
- **Playwright:** o usuário confirma o pacote `Microsoft.Playwright`, a instalação dos navegadores e a criação do projeto `ClaudeStore.E2E`? (exigido pelo `CLAUDE.md` antes de executar)
