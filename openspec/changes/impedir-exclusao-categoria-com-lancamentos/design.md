# Design

## Context

Motivação e escopo: ver `proposal.md` (Why e What Changes). Requisitos: ver `specs/categorias/exclusao-de-categoria/spec.md`. Termos: ver `docs/vocabulario.md`. Análise que embasa este documento: `estudo/d6/01-mapa-de-impacto-tecnico.md`, `estudo/d6/02-alternativas.md` e `estudo/d6/03-decisoes-do-po.md`. ADRs: `docs/adr/0001` a `0004`, todas com status "proposta" até a aprovação do Gate 2.

Estado atual relevante (conferido no código):

- A exclusão de categoria apaga os lançamentos em cascata no banco (`ON DELETE CASCADE` na FK `FK_Transaction_Category_CategoryId` da migração aplicada `20260630061332_InitialPostgres`; `CategoryMapping` e `TransactionMapping` também declaram `DeleteBehavior.Cascade`).
- O endpoint de exclusão (`DeleteCategoryEndpoint.HandleAsync`, `private`) converte qualquer falha em HTTP 400, e o handler (`CategoryHandler.DeleteAsync`, Api, que recebe só o `AppDbContext` no construtor) devolve 404 "Categoria não encontrada" ou 500 com o texto da exceção ("Não foi possível remover a categoria: {ex.Message}").
- A tela de categorias (`ListCategoriesPage.OnDeleteAsync`) descarta o resultado de `Handler.DeleteAsync`, retira a categoria da lista e anuncia "Categoria {nome} excluída" sempre. Só mostra `ex.Message` quando o próprio cliente lança exceção; o texto de exceção devolvido pela API não chega à tela. O `StateHasChanged()` é chamado só no fim de `OnDeleteButtonClickedAsync` (`async void`).
- No cliente, `IsSuccess` é sempre verdadeiro: `Response<T>.Code` só tem getter e o construtor `[JsonConstructor]` fixa `Configuration.DefaultStatusCode` (200).
- `Web CategoryHandler.DeleteAsync` chama `ReadFromJsonAsync` em qualquer status. O `?? new Response(null, 400, ...)` só age quando o corpo é o JSON literal `null`; com corpo vazio, a leitura provavelmente lança exceção (`JsonException`, **não verificado**; a caracterização 2.5 registra o tipo real).
- Categorias e lançamentos guardam o e-mail do usuário como dono (`UserId`, preenchido com `user.Identity?.Name`). O registro de falha exige o identificador numérico interno (`User : IdentityUser<long>`).
- Nenhum handler da API usa `ILogger` hoje. O único uso de log é em `Program.cs`, no laço de nova tentativa da migração: `app.Logger.LogWarning(ex, ...)`, que passa a exceção como objeto (padrão que a ADR 0001 proíbe para o registro de falha; fora do escopo desta mudança).
- Existe o projeto `ClaudeStore.Tests` (xUnit 2.9.3 e Moq 4.21.0), que referencia Core e Api, mas não o Web. Tem um único teste (`DateTimeExtensionsTests`) e nenhum teste de handler, endpoint ou tela. Não há provider de banco para testes (InMemory, Sqlite ou Testcontainers). Não há `InternalsVisibleTo` em nenhum projeto.
- A migração `20260711000001_AddReportsViews` foi escrita à mão, sem `.Designer.cs`, com `[DbContext]` e `[Migration]` na própria classe.

Hipóteses aceitas conscientemente:

- **H1, desempenho (não medido):** o tempo de resposta atual basta, segundo o PO. A checagem de lançamentos acrescenta uma consulta por exclusão, apoiada no índice existente `IX_Transaction_CategoryId`. Não há meta numérica.
- **H4, corrida (resolvida pela decisão A):** um lançamento registrado enquanto o pedido de exclusão está em andamento não pode ser excluído. A FK com `Restrict` garante isso no banco (ver Decisions, A).
- **H6, dados existentes obedecem à regra de dono:** os dados atuais obedecem à regra estrutural "o dono de um lançamento é o mesmo dono da categoria a que o lançamento pertence". O PO confirmou que não há lançamento antigo em categoria de outro usuário, e a validação do D1 (mudança `validar-categoria-transacao`; ver também a ADR 0004) impede novos casos. Por isso o bloqueio considera só os lançamentos do dono.
- **H7, guarda do registro de falha (decidida pelo PO em 17/12/2026):** o registro de falha é guardado **sem prazo** ("para sempre"). Duas ressalvas: (1) o destino atual (console da API) não é durável e se perde quando o contêiner é recriado; o destino durável ainda está por decidir (demanda separada, `estudo/d6/04-demandas-separadas.md`); (2) guardar sem prazo conflita com o princípio da necessidade da LGPD (guardar só pelo tempo necessário à finalidade). Risco aceito pelo PO, a revisar com o encarregado de dados. A spec não muda (Gate 1).
- **H8, base legal (em aberto):** a base legal (LGPD) para guardar o identificador numérico do usuário no registro de falha não foi confirmada. Provável: legítimo interesse (diagnóstico e suporte), a confirmar pelo encarregado de dados, que também deve avaliar o prazo "sem prazo" de H7.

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
- Destino durável do registro de falha (H7; o prazo já foi decidido: sem prazo).
- Corrigir o `LogWarning(ex, ...)` de `Program.cs`.
- Testes automáticos com PostgreSQL real (Testcontainers ou equivalente) nesta mudança (ver decisão F).

## Decisions

### A. Bloqueio no handler e FK `Restrict` no banco (A2)

- **Decisão:** `CategoryHandler.DeleteAsync` (Api) busca a categoria por `Id` e `UserId`, verifica se existe lançamento do dono e, se existir, devolve bloqueio. A FK `FK_Transaction_Category_CategoryId` passa de `Cascade` para `Restrict` numa migration nova, com `CategoryMapping`, `TransactionMapping` e o snapshot alterados juntos.
- **Captura da violação de FK (corrida):** o `SaveChangesAsync` lança `DbUpdateException`; a violação de FK do PostgreSQL vem em `InnerException` como `PostgresException` com `SqlState == "23503"` (`PostgresErrorCodes.ForeignKeyViolation`, do Npgsql). O handler captura nessa ordem: primeiro `catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23503" })`, que devolve **bloqueio** (409, mensagem de bloqueio), **sem** registro de falha e sem repassar o texto do PostgreSQL; depois o `catch (Exception)` geral (500 com registro de falha). A condição fica numa função estática (por exemplo, `IsForeignKeyViolation(Exception)`), testável por unidade sem banco; se o construtor de `PostgresException` não for acessível no teste (**não verificado**), a cobertura fica só no roteiro manual da corrida (tarefa 8.4).
- **Alternativa descartada:** A1 (checar só no handler e manter o `CASCADE`). Não cumpre o cenário da corrida: um lançamento criado entre a checagem e o `Remove` seria apagado; e qualquer outro caminho de exclusão futuro também apagaria lançamentos.
- **Requisitos atendidos:** "Bloqueio da exclusão de categoria com lançamentos", "Exclusão de categoria sem lançamentos", "Preservação dos lançamentos na exclusão de categoria" (inclusive "Lançamento registrado durante a exclusão não é excluído"), "Registro de falha da exclusão" (cenário "Bloqueio não gera registro de falha").
- **Atributo de qualidade que pesou:** confiabilidade dos dados do usuário (o banco garante a preservação em qualquer caminho).
- **Condição de revisão:** se o PO pedir uma exclusão que leve os lançamentos junto (por exemplo, "excluir tudo"), ou se outro tipo de exclusão de categoria for criado. Política geral de FK sem cascata em dados financeiros: `docs/adr/0004-fk-sem-cascata-em-dados-financeiros.md`.

### B. Status HTTP no handler do Web, só na exclusão (B1)

- **Decisão:** `Web CategoryHandler.DeleteAsync` monta o `Response` com `(int)result.StatusCode` e a `Message` do corpo; não usa o `Code` do corpo. `Response<T>` e `PagedResponse<T>` não mudam.
- **Alternativa descartada:** B2 (corrigir `Response<T>` e `PagedResponse<T>` para todos). Muda o comportamento de todas as telas que leem `IsSuccess` e pede revisão e teste de cada uma; fica para mudança própria (ADR 0002).
- **Requisitos atendidos:** "Anúncio de exclusão somente quando ela ocorreu", "Status da resposta da exclusão" (lado do cliente), "Mensagem de bloqueio com motivo e orientação", "Mensagem genérica na falha inesperada".
- **Atributo de qualidade que pesou:** manutenibilidade (escopo pequeno) e testabilidade (um método).
- **Condição de revisão:** quando a correção global (B2) for aprovada; então B1 vira um caso dela.

### C. Códigos no `Response` e `switch` explícito no endpoint (C1)

- **Decisão:** `CategoryHandler.DeleteAsync` (Api) devolve no `Code` 200 (exclusão concluída), 409 (bloqueio), 400 (categoria não encontrada; o 404 atual vira 400 só neste método) ou 500 (falha inesperada, com texto fixo, sem `ex.Message` e com `Errors` nulo). A busca da categoria por `Id` e `UserId` vem **antes** da checagem de lançamentos. O endpoint traduz o `Code` por um `switch` explícito em 200, 409, 400 e 500; qualquer outro código vira 500. O `.Produces` passa a declarar 409, 400 e 500. `ICategoryHandler` não muda.
- **Visibilidade:** `HandleAsync` passa de `private` a `internal`, com `<InternalsVisibleTo Include="ClaudeStore.Tests" />` no `ClaudeStore.Api.csproj` (não existe hoje). Não se usa `public`, para não expor o método a outros projetos.
- A frase do `CLAUDE.md` "qualquer falha do handler vira HTTP 400" passa a registrar a exceção da exclusão de categoria (edição na implementação, tarefa 9.1).
- **Alternativa descartada:** C2 (enum de resultado novo no Core). Muda `ICategoryHandler`, implementado pela Api e pelo Web; contrato maior para manter nesta mudança.
- **Requisitos atendidos:** "Status da resposta da exclusão", "Somente o dono exclui a categoria", "Resposta idêntica para categoria inexistente e de outro usuário", "Resposta da exclusão sem detalhe técnico", "Recusa de pedido sem autenticação" (já atendido pelo `RequireAuthorization()` do grupo `v1/categories`, sem mudança).
- **Atributo de qualidade que pesou:** manutenibilidade (não mexe na interface compartilhada) e segurança (sem detalhe técnico e sem revelar categoria de outro usuário).
- **Condição de revisão:** se outros endpoints passarem a precisar de 409 ou 500, ou se for adotado um padrão de resultado para todos os handlers (ADR 0002).

### D. O Web separa "respondeu" de "não respondeu" (D1)

- **Decisão:**
  - A API monta a mensagem de bloqueio (com o nome da categoria já buscada); o Web monta a mensagem genérica de falha com o `title` da tela.
  - `Web CategoryHandler.DeleteAsync` devolve `Response` só para 200, 409, 400 e 500; lança exceção nos demais casos (`HttpRequestException`, `TaskCanceledException`, 401, status inesperado, corpo ilegível).
  - `ListCategoriesPage.OnDeleteAsync`: 200 retira da lista e anuncia; 409 e 400 mostram a `Message` da API; 500 mostra a mensagem genérica; o `catch` mostra a mensagem genérica no lugar de `ex.Message`.
  - **Pedido repetido e re-render:** o estado "em andamento" é um conjunto de ids mantido **dentro de `OnDeleteAsync`**: o id entra no conjunto antes do primeiro `await` e sai no `finally`; um segundo pedido da mesma categoria, com o id no conjunto, é ignorado. `OnDeleteAsync` **nunca** chama `StateHasChanged()`, para ser testável sem renderer. Quem chama `StateHasChanged()` é só o handler do botão (`OnDeleteButtonClickedAsync`), nesta ordem: depois da confirmação, inicia `OnDeleteAsync` sem aguardar (o id já está no conjunto, porque entra antes do primeiro `await`), chama `StateHasChanged()` (o botão aparece desabilitado), aguarda a tarefa e chama `StateHasChanged()` de novo. O botão em `ListCategories.razor` fica desabilitado enquanto o id está no conjunto (consulta por um método ou propriedade pública da página).
- **Alternativa descartada:** D2 (a tela monta todas as mensagens e o handler nunca lança exceção). Duplica o texto de bloqueio na API e na tela, cria a convenção "código 0" e deixa o controle de pedido repetido no `async void`, difícil de testar.
- **Requisitos atendidos:** "Anúncio de exclusão somente quando ela ocorreu", "Mensagem de bloqueio com motivo e orientação", "Mensagem genérica na falha inesperada", "Mensagem genérica na falha de comunicação" (inclusive "Pedido processado pelo servidor não é tratado como falha de comunicação"), "Resposta da exclusão sem detalhe técnico" (na tela), "Pedido repetido de exclusão em andamento".
- **Atributo de qualidade que pesou:** confiabilidade (só anuncia com 200), segurança (`ex.Message` sai da tela) e testabilidade (`OnDeleteAsync` é público e não depende do renderer).
- **Condição de revisão:** se a API passar a devolver outros status na exclusão, ou se a sessão expirada passar a exigir redirecionamento ao login.

### E. Interface própria de registro de falha (E2)

- **Decisão:** criar uma interface de registro de falha (nome sugerido `IFailureLog`, com `Write(categoryId, userId, exception)`), registrada com `AddTransient` em `BuilderExtension`. A implementação:
  - monta o erro completo como o detalhe técnico inteiro da exceção (mensagem, exceções internas e rastreamento de pilha, isto é, `exception.ToString()`);
  - troca cada endereço de e-mail por `***` por uma função de máscara estática (expressão regular), aplicada **dentro** da implementação;
  - grava pelo `ILogger`, com data e hora em UTC, identificador da categoria, identificador do usuário e o erro completo já mascarado como campos; **nunca** passa a exceção como objeto ao `ILogger` (isso gravaria o texto sem máscara);
  - lê a data e hora de um `TimeProvider` recebido no construtor (`GetUtcNow()`), nativo do .NET, sem pacote novo; `TimeProvider.System` é registrado como singleton em `BuilderExtension`. No teste, uma subclasse simples de `TimeProvider` que sobrescreve `GetUtcNow()` fixa o horário (não se usa `FakeTimeProvider`, que é de outro pacote);
  - não grava em tabela do banco (falharia com o banco fora).
  - O identificador do usuário é lido do cookie no endpoint (claim `NameIdentifier`, **não verificado**, ver Risks) e passado ao handler por uma propriedade nova de `DeleteCategoryRequest`.
- **Guarda (H7):** sem prazo, por decisão do PO (17/12/2026). O destino atual (console) não é durável; trocar a implementação quando o destino durável for decidido.
- **Alternativa descartada:** E1 (`ILogger<CategoryHandler>` direto no handler). A máscara ficaria em cada `catch`, fácil de esquecer, e o teste do `ILogger` com Moq é trabalhoso. Também descartado: buscar o id no banco (`UserManager`), que falharia justamente quando o banco recusa a conexão.
- **Requisitos atendidos:** "Registro de falha da exclusão", "Registro de falha sem dados pessoais".
- **Atributo de qualidade que pesou:** segurança e LGPD (todo texto passa pela máscara) e testabilidade da máscara e da implementação de `IFailureLog` por unidade (xUnit puro e `ILogger` simulado). O `CategoryHandler` da Api **não** tem teste automático com Moq: depende do `AppDbContext` concreto, sem provider de banco nos testes (F1). A chamada ao `IFailureLog` no handler é verificada por roteiro manual (tarefa 8.5); a tarefa 5.4 verifica se um `AppDbContext` com `UseNpgsql` apontando para host inexistente cobre o 500 e a chamada ao `IFailureLog` sem Docker (**não verificado**; se funcionar, vira teste automático).
- **Condição de revisão:** quando o destino durável for decidido (arquivo ou serviço externo; basta trocar a implementação), se H8 for respondida de forma que impeça guardar o identificador ou exija prazo, ou se outro handler precisar registrar falha (ADR 0001).

### F. Consulta `AnyAsync`, testes de unidade sem pacote novo e banco por roteiro manual (F1)

- **Decisão:** a checagem é `AnyAsync` em `Transaction` com `CategoryId == id && UserId == request.UserId` (existência, não contagem). Em `ClaudeStore.Tests`, nenhum pacote novo: testes automáticos com xUnit e Moq para o que não depende de banco (ver Estratégia de testes), com `ProjectReference` para `ClaudeStore.Web` (referência de projeto, não pacote). Bloqueio, preservação e corrida contra o banco ficam num roteiro manual contra o PostgreSQL do Docker, com evidência em `estudo/`. Testes de interface: ver decisão G.
- **Alternativa descartada:** F2 (testes de integração com PostgreSQL real via Testcontainers ou equivalente). Exige pacote novo e Docker obrigatório para `dotnet test`. Reavaliar no D9. InMemory também descartado: não aplica FK nem reproduz a corrida.
- **Requisitos atendidos:** "Bloqueio da exclusão de categoria com lançamentos" (filtro pelo dono, H6), "Exclusão de categoria sem lançamentos"; e, como verificação, todos os requisitos (automática ou manual, ver tabela abaixo).
- **Atributo de qualidade que pesou:** manutenibilidade (sem pacote novo em `ClaudeStore.Tests` e `dotnet test` sem Docker), aceitando menor testabilidade do núcleo da regra.
- **Condição de revisão:** no D9; ou antes, se a regra de bloqueio ou de preservação quebrar sem que um teste automático perceba.

### G. Testes de interface com Playwright, fora do `dotnet test` (decisão do PO, 17/12/2026)

- **Decisão:** os testes de interface **entram nesta mudança** (regra do `openspec/config.yaml`: um teste Playwright por cenário observável na interface). Usa-se Playwright para .NET (pacote `Microsoft.Playwright`, mais o download dos navegadores) num projeto separado `ClaudeStore.E2E` (xUnit), que roda contra a aplicação no Docker (`docker compose up --build`). O projeto fica **fora da `ClaudeStore.slnx`**: assim o `dotnet build` e o `dotnet test` da definição de finalizado não o compilam nem o rodam, e ele é construído e rodado por comando próprio (tarefa 7.2). Alternativa descartada: mantê-lo na solução e filtrar por `Trait` ou `Category`, o que faria o `dotnet build` baixar e compilar o pacote do Playwright e dependeria de lembrar o filtro em cada `dotnet test`.
- **Definição de finalizado:** passa a exigir, como **regra geral do projeto** (ADR 0003), rodar os testes E2E (com resultado guardado em `estudo/`) antes de finalizar toda mudança com cenários observáveis na interface; eles continuam fora do `dotnet test`. As seções "Estrutura" (projeto fora da solução), "Comandos" e "Definição de finalizado" do `CLAUDE.md` são atualizadas na implementação (tarefas 9.1a e 9.1b).
- **Confirmação obrigatória do usuário:** o pacote novo (`Microsoft.Playwright`), a instalação dos navegadores e a criação do projeto exigem confirmação (`CLAUDE.md`, "Instalar programas ou pacotes novos"). Nada disso foi instalado nem verificado até aqui; o funcionamento do Playwright nesta máquina é **não verificado**.
- **Cenários observáveis na interface (um teste cada, com o nome do cenário no título):**
  - Bloqueio: "Bloqueio informa a mensagem de bloqueio", "Bloqueio não mostra a mensagem genérica de falha", "Bloqueio não é anunciado como exclusão" e as variantes de dados "Categoria com exatamente um lançamento antigo recebe bloqueio", "Lançamento sem data de pagamento também bloqueia" e "Depósito com recebimento futuro também bloqueia" (um `[Theory]` com um caso por cenário: na tela, só muda o lançamento criado antes).
  - Exclusão concluída: "Exclusão concluída é anunciada", "Exclusão concluída não mostra a mensagem de bloqueio", "Exclusão concluída não mostra a mensagem genérica", "Categoria vazia é excluída", "Categoria esvaziada passa a poder ser excluída", "Categoria que perdeu o único lançamento não recebe bloqueio" (mover o lançamento pela tela de edição; ver o defeito conhecido da pré-seleção de categoria na `proposal.md`); e, da regra de dono e autenticação, os cenários de interface "Dono exclui a própria categoria vazia" e "Pedido do dono autenticado não é recusado" (o dono autenticado exclui pela tela a própria categoria vazia e ela some da lista).
  - Categoria não encontrada, com duas abas (páginas) da mesma conta, excluindo primeiro na aba B e depois na aba A: "Categoria não encontrada não é anunciada como exclusão" e "Pedido processado pelo servidor não é tratado como falha de comunicação".
  - Falha inesperada (banco parado com a API no ar): "Falha inesperada mostra somente a mensagem genérica" e "Falha inesperada não é anunciada como exclusão".
  - Falha de comunicação: "Servidor indisponível mostra a mensagem genérica" (API parada); candidatas, **não verificadas**: "Sem conexão mostra a mensagem genérica" (contexto do navegador em modo offline), "Sessão expirada mostra a mensagem genérica" e "Falha de comunicação não é anunciada como exclusão" (cujo WHEN é a sessão expirada; cookies do contexto apagados antes de confirmar). O que não reproduzir fica no roteiro manual 8.6, com o motivo registrado.
  - Pedido repetido: "Confirmação repetida durante a exclusão" (resposta do DELETE atrasada por interceptação de rota do Playwright, para o segundo clique cair durante o pedido) e "Novo pedido depois que o anterior terminou".
- **Cenários fora do Playwright, com motivo:**
  - Status HTTP (200, 409, 400, 500), "Resposta da exclusão sem detalhe técnico" e "Respostas idênticas…": a tela não mostra status nem corpo; ficam em unidade (endpoint) e roteiro manual.
  - "Recusa de pedido sem autenticação" (três cenários): pedidos direto à API, sem tela; roteiro manual.
  - "Outro usuário tenta excluir…" e "Lançamentos da categoria de outro usuário não mudam a resposta": a categoria de outro usuário não aparece na lista, então não há como pedir a exclusão pela tela; roteiro manual.
  - "Preservação dos lançamentos…" ("Bloqueio preserva os lançamentos", "Exclusão concluída não afeta lançamentos de outra categoria") e "Lançamento registrado durante a exclusão não é excluído": verificação de dados (consulta SQL) e corrida sem controle de tempo pela tela; roteiro manual.
  - Registro de falha e máscara de e-mail: só no log; unidade e roteiro manual.
- **Dados de teste:** uma conta de teste e os dados (categorias e lançamentos) criados pelo próprio teste no banco local do Docker, com valores gerados em tempo de execução; nenhum segredo vai para o repositório; a limpeza só apaga o que o teste criou.
- **Alternativas descartadas:**
  - **bUnit na tela** (renderizar `ListCategories.razor` em teste de unidade): exige pacote novo do mesmo jeito, não passa pelo navegador, pela API nem pelo banco reais e não atende à regra do `config.yaml`, que pede Playwright. Os testes de unidade de `OnDeleteAsync` (sem bUnit) já cobrem a lógica da tela.
  - **Só roteiro manual da interface:** não é repetível, depende de quem executa e contraria a regra do `config.yaml`.
  - **E2E num ciclo seguinte (D9):** era a proposta inicial; deixaria a mudança sem os testes de interface exigidos pelo `config.yaml`. O PO decidiu incluí-los agora.
- **Requisitos atendidos (como verificação pela tela):** "Mensagem de bloqueio com motivo e orientação", "Anúncio de exclusão somente quando ela ocorreu", "Mensagem genérica na falha inesperada", "Mensagem genérica na falha de comunicação", "Pedido repetido de exclusão em andamento", "Exclusão de categoria sem lançamentos" e "Bloqueio da exclusão de categoria com lançamentos" (o que aparece na tela).
- **Atributo de qualidade que pesou:** testabilidade de ponta a ponta (a regra é conferida na tela real, com API e banco reais), aceitando custo de execução e de instalação; manutenibilidade do `dotnet test` (continua rápido e sem Docker).
- **Riscos:** os navegadores baixam centenas de MB; os testes criam conta e dados de teste no banco local; dependem do Docker no ar; são mais lentos e potencialmente instáveis que os de unidade.
- **Condição de revisão:** se os testes E2E se mostrarem instáveis ou lentos demais para rodar antes de cada finalização, ou se o pacote ou a instalação dos navegadores for negada; reavaliar no D9 (inclusive incluir o E2E no CI). Ver `docs/adr/0003-testes-de-interface-com-playwright-fora-do-dotnet-test.md`.

### Estratégia de testes por nível

| Nível | O que cobre | Requisitos | Como |
|---|---|---|---|
| Unidade (xUnit e Moq, roda em `dotnet test`) | Função de máscara de e-mail | "Registro de falha sem dados pessoais" | 4 cenários de e-mail da spec, mais o texto com nome e valor mantido |
| Unidade | Implementação de `IFailureLog` (campos, UTC, máscara, exceção nunca passada como objeto) | "Registro de falha da exclusão", "Registro de falha sem dados pessoais" | `ILogger` simulado, subclasse de `TimeProvider` com horário fixo, exceção com exceção interna |
| Unidade | Condição de violação de FK (`DbUpdateException` com `PostgresException` `23503` em `InnerException`) | "Registro de falha da exclusão" ("Bloqueio não gera registro de falha"), "Lançamento registrado durante a exclusão não é excluído" | Função estática; **não verificado** se a `PostgresException` pode ser construída no teste (senão, só roteiro 8.4) |
| Unidade | `switch` de status do endpoint e leitura do identificador do usuário | "Status da resposta da exclusão", "Resposta idêntica para categoria inexistente e de outro usuário", "Resposta da exclusão sem detalhe técnico" | `ICategoryHandler` simulado, `ClaimsPrincipal` montado no teste |
| Unidade | `Response<T>` no JSON (caracterização do `Code` perdido) | apoio a "Anúncio de exclusão somente quando ela ocorreu" | `System.Text.Json`, ida e volta |
| Unidade (com referência ao Web) | `Web CategoryHandler.DeleteAsync` | "Status da resposta da exclusão" (cliente), "Mensagem genérica na falha de comunicação" | `HttpMessageHandler` simulado: 200, 409, 400, 500, 401, status inesperado, 200 com corpo HTML (sessão expirada), sem conexão, corpo ilegível, corpo vazio |
| Unidade (com referência ao Web) | `ListCategoriesPage.OnDeleteAsync` (sem renderer) | "Anúncio de exclusão somente quando ela ocorreu", "Mensagem de bloqueio com motivo e orientação", "Mensagem genérica na falha inesperada", "Mensagem genérica na falha de comunicação", "Pedido repetido de exclusão em andamento" | Moq de `ICategoryHandler`, `ISnackbar` e `IDialogService`; pedido repetido com `TaskCompletionSource` (duas chamadas, `DeleteAsync` chamado uma vez) |
| Verificação (não verificado; vira unidade se funcionar) | `CategoryHandler.DeleteAsync` (Api) na falha de conexão: 500 com texto fixo e chamada ao `IFailureLog` | "Falha inesperada devolve 500", "Falha inesperada é registrada" | `AppDbContext` real com `UseNpgsql` apontando para host inexistente e `IFailureLog` simulado (ideia já levantada em `estudo/d6/02-alternativas.md`); tarefa 5.4 |
| Integração (roteiro manual contra o PostgreSQL do Docker, evidência em `estudo/`) | Handler da Api com banco real: bloqueio, exclusão sem lançamentos, dono, resposta idêntica, FK `Restrict`, corrida (duas sessões), falha inesperada com registro real, ausência de registro de falha no bloqueio, pedido sem autenticação | "Bloqueio da exclusão de categoria com lançamentos", "Exclusão de categoria sem lançamentos", "Preservação dos lançamentos na exclusão de categoria", "Somente o dono exclui a categoria", "Resposta idêntica para categoria inexistente e de outro usuário", "Recusa de pedido sem autenticação", "Registro de falha da exclusão" | Swagger ou `curl` e consulta SQL antes e depois; leitura do log da API |
| Interface (Playwright para .NET, projeto `ClaudeStore.E2E`, fora da `ClaudeStore.slnx`; evidência e trace em `estudo/`) | Cenários observáveis na interface listados na decisão G | ver decisão G | Web em `http://localhost:5000` e API em `http://localhost:5500` pelo `docker compose` |

- **Playwright:** entra nesta mudança (decisão G). Os testes de unidade de `OnDeleteAsync` seguem valendo (rápidos, em `dotnet test`); os E2E cobrem a mesma regra pela tela real. O roteiro manual de interface fica só para o que o Playwright não reproduzir.
- **`CategoryHandler` da Api:** sem teste automático nesta mudança (depende do `AppDbContext`); coberto por roteiro manual, salvo se a verificação 5.4 funcionar.
- **Teste de carga:** não se aplica. Não há requisito de desempenho com meta numérica (H1 aceita o tempo atual sem meta).

### Trechos legados sem testes

Precisam de teste de caracterização (que descreve o comportamento atual) **antes** de serem alterados:

| Trecho | Comportamento atual a caracterizar | Forma |
|---|---|---|
| `CategoryHandler.DeleteAsync` (Api) | 404 "Categoria não encontrada"; 200 com exclusão; 500 com "Não foi possível remover a categoria: {ex.Message}" (banco parado); `CASCADE` apaga os lançamentos | Roteiro manual contra o Docker (sem provider de banco nos testes, F1), com dados de uma só conta e evidência em `estudo/`, antes da migration |
| `DeleteCategoryEndpoint.HandleAsync` | `IsSuccess` → 200; qualquer falha → 400 com o `Response` do handler; `UserId` = `user.Identity?.Name` | Unidade, depois de só mudar a visibilidade de `private` para `internal` |
| `Response<T>` | `Code` não sobrevive ao JSON (volta como 200); `IsSuccess` sempre verdadeiro no cliente | Unidade (`System.Text.Json`); `Response<T>` não muda (B1), o teste documenta o defeito |
| `Web CategoryHandler.DeleteAsync` | Lê o corpo em qualquer status; com corpo JSON, devolve o `Response` com `Code` 200 qualquer que seja o status HTTP; com corpo JSON `null`, devolve `Response(null, 400, "Falha ao remover categoria")`; com corpo vazio, o comportamento real (provavelmente `JsonException`, **não verificado**) é registrado pelo teste | Unidade com `HttpMessageHandler` simulado, depois da referência ao Web |
| `ListCategoriesPage.OnDeleteAsync` | Descarta o resultado, remove da lista e anuncia "excluída"; no `catch` mostra `ex.Message` | Unidade com Moq, depois da referência ao Web |

## Risks / Trade-offs

- **Captura do `23503`:** se a violação de FK não for capturada como bloqueio (por exemplo, se a `PostgresException` não vier em `InnerException` de `DbUpdateException`), cai no `catch` geral e vira 500 com registro de falha, o que contraria "Bloqueio não gera registro de falha" e não é nenhum dos dois finais aceitos na corrida. Mitigação: teste de unidade da condição (se a exceção puder ser construída) e roteiro manual da corrida (tarefa 8.4), conferindo 409 e a ausência de registro do `IFailureLog`.
- **Lado oposto da corrida (fora do escopo):** se a categoria for excluída antes, `TransactionHandler.CreateAsync` (Api, linha 41) recebe a violação de FK e devolve 500 com "Não foi possível criar a transação: {ex.Message}". A spec aceita o final ("o lançamento não é registrado"), mas o texto técnico chega à tela e, pelo defeito do `Response` (B), a tela de criar lançamento o mostra como sucesso. Demanda separada, junto com B2.
- **Fora do escopo, registrado:** B2 (correção global de `Response<T>` e `PagedResponse<T>`); o erro de criar lançamento mostrado como sucesso; o texto de exceção nos outros handlers (`estudo/d6/04-demandas-separadas.md`).
- **Logs do EF Core sem máscara:** o EF registra falhas no nível `Error`, e o nível mínimo `Information` do `appsettings.json` (`Default`) deixa passar. Esse texto sai fora de `IFailureLog`, sem máscara, e pode conter endereço de e-mail (por exemplo, parâmetros ou valores do comando; **não verificado**). Isso conflita com o `config.yaml` ("registros de log não expõem dado pessoal"). As categorias a verificar e, se confirmado, mitigar (subindo o nível mínimo) são `Microsoft.EntityFrameworkCore.Database.Command`, `Microsoft.EntityFrameworkCore.Update` e `Microsoft.EntityFrameworkCore.Query`; `Microsoft.EntityFrameworkCore.Database.Connection` também entra na verificação, porque o banco parado é falha de conexão (**não verificado**). Verificação nas tarefas 1.2a e 1.2b; a mitigação (tarefa 1.4, condicional) altera o nível dessas categorias em `appsettings.json` **e** em `appsettings.Development.json`, porque o Docker roda em Development, cujo arquivo tem prioridade.
- **`Error` do EF no bloqueio por `23503`:** na corrida, o `SaveChangesAsync` falha e o próprio EF grava um `Error` (categoria `Microsoft.EntityFrameworkCore.Update`, provavelmente; confirmar na 1.2), embora o resultado para o usuário seja bloqueio (409) e o `IFailureLog` não registre nada. Explicar ao suporte que esse `Error` do EF é esperado nesse caso e não é falha inesperada; a verificação de "Bloqueio não gera registro de falha" procura o registro do `IFailureLog` (categoria e modelo de mensagem próprios), não a ausência de qualquer `Error`. Se a mitigação da 1.4 subir o nível dessas categorias, esse `Error` deixa de aparecer.
- **H7, guarda sem prazo e destino não durável:** o PO decidiu guardar sem prazo, mas o destino é o console da API, que se perde quando o contêiner é recriado. Trocar a implementação de `IFailureLog` quando o destino durável for decidido. "Sem prazo" conflita com o princípio da necessidade da LGPD; risco aceito pelo PO, a revisar com o encarregado de dados.
- **H8 em aberto:** a base legal para guardar o identificador do usuário no registro de falha não foi confirmada (provável: legítimo interesse).
- **Identificador numérico via claim `NameIdentifier` (NÃO VERIFICADO):** nenhum código da Api lê o id do cookie hoje. O Identity costuma gravá-lo no claim `NameIdentifier`, mas isso não foi conferido neste projeto (`AddIdentityCore<User>`, `AddIdentityCookies`, `MapIdentityApi<User>`). Tarefa de verificação antes de alterar o endpoint; se o claim não existir, a decisão E precisa ser revista com o PO.
- **Migração na subida:** a migration roda na inicialização da API. `Restrict` só recusa e nunca apaga dados.
- **Status futuro:** um status novo que a API passe a usar cai, no Web, como falha de comunicação (nunca anuncia exclusão falsa).
- **Sessão expirada:** com 401 ou redirecionamento, o Web mostra só a mensagem genérica (**não verificado** qual dos dois a API devolve).
- **Trade-off de F1:** o núcleo da regra (bloqueio e preservação no banco) e o `CategoryHandler` da Api não têm teste automático; dependem do roteiro manual.
- **Playwright (E2E):** navegadores com centenas de MB; conta e dados de teste criados no banco local; dependência do Docker no ar; testes mais lentos e potencialmente instáveis. Nada disso foi verificado nesta máquina.

## Migration Plan

- **Confirmação obrigatória:** criar ou alterar migration exige confirmação do usuário (`CLAUDE.md`). A migration só é escrita na implementação (D8), depois dessa confirmação.
- **Migration nova:** troca a FK `FK_Transaction_Category_CategoryId` de `Cascade` para `Restrict` (drop e recriação da FK). Gerada pela ferramenta (`dotnet ef migrations add`, que cria o `.Designer.cs` com `[DbContext]` e `[Migration]`) se o `dotnet-ef` estiver disponível; senão, escrita à mão como a `20260711000001_AddReportsViews`, com `[DbContext(typeof(AppDbContext))]` e `[Migration("<timestamp>_<Nome>")]` na própria classe. Sem os atributos o EF não a aplica. Junto: `CategoryMapping`, `TransactionMapping` e `AppDbContextModelSnapshot` com `DeleteBehavior.Restrict`.
- **Versão da ferramenta (não verificado):** não há `.config/dotnet-tools.json` no repositório; a versão do `dotnet-ef` instalada nesta máquina (relatada como 11.0.1) não foi conferida e difere do EF Core do projeto (10.0.8, `Microsoft.EntityFrameworkCore.Design`). Registrar a versão usada e, se a geração divergir do esperado, escrever a migration à mão. Instalar ou trocar a ferramenta exige confirmação.
- **`Down`:** volta a FK para `Cascade`.
- **Implantação (Docker local):**
  1. Conferir no banco do Docker, antes, que a FK está com `ON DELETE CASCADE` (evidência em `estudo/`).
  2. Subir a nova versão da API; a migration é aplicada na inicialização.
  3. Conferir no banco que a FK passou a `RESTRICT` e rodar o roteiro manual.
  4. Ordem das versões: API nova com Web antigo não perde dados (o Web antigo segue anunciando "excluída" de forma errada até ser atualizado); API antiga sobre banco já migrado também não perde dados (o `Restrict` recusa, e a API antiga devolveria 400 com detalhe técnico). Subir API e Web juntos (`docker compose up --build`).
- **Implantação em Supabase (se houver):** a API aplica as migrations na inicialização também com `dotnet run` apontando para o Supabase (connection string em `user-secrets`). Pelo pooler na porta `6543`, a connection string precisa de `Multiplexing=false;Pooling=false` (`CLAUDE.md`). Não se sabe se há uma base Supabase em uso com dados reais nem se a migration de troca de FK funciona pelo pooler (**não verificado**). Antes de subir a API nova contra o Supabase, confirmar com o usuário, conferir a FK antes e depois e ter o script de reversão (tarefas 4.4a e 4.4b) em mãos.
- **Reversão:**
  1. Voltar o banco à migration anterior. Sem `IDesignTimeDbContextFactory`, o `dotnet ef` lê a `DefaultConnection` da configuração (`appsettings.Development.json`, `user-secrets` com prioridade) e pode atingir um banco real (Supabase). Preferir gerar o script SQL (`dotnet ef migrations script <Nova> AddReportsViews --project ClaudeStore.Api`) para o usuário revisar. **O ensaio e o `dotnet ef database update AddReportsViews --project ClaudeStore.Api` só valem no PostgreSQL do Docker**, com o alvo explícito (`--connection` ou `ConnectionStrings__DefaultConnection` definida só na sessão do terminal, sem gravar segredo em arquivo, commit, log ou resposta) e conferido antes de aplicar: host `localhost`, porta `5432` e banco `ClaudeStore` (o Compose cria `ClaudeStore`; o `appsettings.Development.json` usa `claudestore`, outro nome). Ao montar a conexão, trocar `Host=postgres` (nome válido só na rede do Compose) por `localhost`. **O usuário roda o comando.** Em qualquer outro banco (Supabase), só o script revisado e somente com confirmação do usuário; nunca o ensaio nem o `database update`. **Não verificado**: nem os comandos nesta máquina nem a versão do `dotnet-ef`; o ensaio fica na tarefas 4.4a e 4.4b.
  2. Voltar a API e o Web à versão anterior.
  3. Atenção: depois da reversão, a exclusão volta a apagar lançamentos em cascata.

## Open Questions

- **H8:** base legal (LGPD) para guardar o identificador do usuário no registro de falha (provável: legítimo interesse) e avaliação do prazo "sem prazo" de H7. Responsável: encarregado de dados.
- **H7:** destino durável do registro de falha (o prazo já foi decidido: sem prazo). Demanda separada.
- **Playwright:** o usuário confirma o pacote `Microsoft.Playwright`, a instalação dos navegadores e a criação do projeto `ClaudeStore.E2E`? (exigido pelo `CLAUDE.md` antes de executar)
- **Supabase:** há base Supabase em uso que receberá esta migration? (confirmar com o usuário antes de implantar)
