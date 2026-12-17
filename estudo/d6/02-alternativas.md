# D6 — Alternativas por grupo de decisão (passo 2)

**Mudança:** `openspec/changes/impedir-exclusao-categoria-com-lancamentos`.
**Base:** `estudo/d6/01-mapa-de-impacto-tecnico.md` (15 pontos de decisão), a spec, `docs/vocabulario.md` e o código, relido neste passo. O que não foi conferido está marcado como **não verificado**.
**Quem decide:** o PO/desenvolvedor. Este documento só compara as alternativas e traz uma recomendação; não decide nada.

**Termos técnicos:**
- **FK:** a ligação, no banco, entre o lançamento e a sua categoria.
- **`23503`:** o código de erro do PostgreSQL quando essa ligação é violada.
- **ADR:** um registro de decisão de arquitetura que vale para o projeto inteiro.
- **Claim:** um dado gravado no cookie de login.
- **Snapshot:** o arquivo em que o EF guarda o modelo atual do banco.

Os requisitos aparecem pelo nome curto: *Bloqueio*, *Exclusão sem lançamentos*, *Mensagem de bloqueio*, *Preservação*, *Somente o dono*, *Resposta idêntica*, *Sem autenticação*, *Status da resposta*, *Anúncio*, *Genérica na falha inesperada*, *Genérica na falha de comunicação*, *Sem detalhe técnico*, *Registro de falha*, *Registro sem dados pessoais* e *Pedido repetido*.

Fatos novos, conferidos agora no código:

- O `ClaudeStore.Tests` referencia só o Core e a Api, **não o Web** (veja o `.csproj`). Por isso o passo 1 errou ao supor que dava para testar o handler e a tela do Web sem mudar nada.
- O `design.md` diz que "o projeto não tem projeto de teste". Isso está desatualizado: o `ClaudeStore.Tests` existe, com 1 teste. O `design.md` não foi alterado neste passo.
- `PagedResponse<T>` também tem `[JsonConstructor]`, que chama `base(data)`. O `Code` se perde nele também.
- Nenhum código da Api lê o identificador numérico do usuário no cookie. O Identity costuma gravá-lo no claim `NameIdentifier`, mas isso **não foi verificado** neste projeto.
- `DeleteCategoryEndpoint.HandleAsync` é `private`, e `ListCategoriesPage.OnDeleteAsync` é `public`.

---

## A. Regra de bloqueio, cascata e corrida (pontos 1, 2 e 3)

**A1 — Menor mudança: checar só no handler e manter o CASCADE**
- **Descrição:** antes do `Remove`, `DeleteAsync` verifica se existe lançamento do dono e, se existir, devolve bloqueio. O banco não muda e não há migração.
- **Atende:** *Bloqueio*, *Exclusão sem lançamentos* e *Preservação* nos casos comuns.
- **Não atende:** o cenário "Lançamento registrado durante a exclusão não é excluído", do requisito *Preservação*. Se um lançamento entra entre a checagem e o `Remove`, o CASCADE o apaga.
- **Custo:** baixo. É só o handler.
- **Risco:** alto para os dados do usuário. Hoje só `DeleteAsync` exclui categoria, mas uma exclusão feita por outro caminho no futuro continuaria apagando lançamentos.
- **Revisão:** só seria aceitável se o PO retirasse da spec o cenário da corrida.

**A2 — Checar no handler e proteger no banco (FK `Restrict`, com migração nova)**
- **Descrição:**
  - O handler faz a mesma checagem de A1.
  - A FK `FK_Transaction_Category_CategoryId` passa de `Cascade` para `Restrict`, numa migração nova, e `CategoryMapping` e `TransactionMapping` mudam juntos.
  - O handler captura a violação de FK do PostgreSQL (código `23503`) no `SaveChangesAsync` e a transforma em **bloqueio**, com a mensagem de bloqueio e sem repassar o texto do PostgreSQL.
- **Atende:** todos os cenários de *Bloqueio* e *Preservação*, inclusive o da corrida, desde que o `23503` seja capturado. Sem essa captura, a violação cai no `catch` geral e vira 500 com registro de falha. Esse resultado não é nenhum dos dois finais aceitos pelo cenário e contraria "Bloqueio não gera registro de falha".
- **Custo:**
  - uma migração;
  - o snapshot;
  - os dois mappings;
  - a confirmação do usuário (CLAUDE.md: "Criar ou alterar migrations").
- **Risco:**
  - **Médio:** a migração roda na subida da API.
  - **Baixo:** `Restrict` só recusa e nunca apaga dados.
  - **Lado oposto da corrida:** se a categoria sai antes, o `TransactionHandler.CreateAsync` (Api) recebe a violação de FK e devolve 500 com `ex.Message`. A spec aceita esse final ("o lançamento não é registrado"), mas ele expõe detalhe técnico. Por causa do erro do `Response` (grupo B), a tela de criar lançamento mostra esse texto **como sucesso** e sai da página (código lido em `CreateTransaction.razor.cs`, não executado). Fica **fora do escopo**; registre para outra mudança.
- **Revisão:** se surgir a necessidade de excluir uma categoria levando os lançamentos junto, por exemplo um "excluir tudo" pedido pelo PO.

**Recomendação:** A2.
- **Confiabilidade dos dados do usuário:** o banco passa a garantir a *Preservação* em qualquer caminho, e não só neste handler.
- **Testabilidade:** a regra fica num lugar observável, a FK.
- **Manutenibilidade:** um desenvolvedor futuro não consegue apagar lançamentos por engano.

A1 não cumpre a spec. **Depende de você (PO/dev):** autorizar a migração.

---

## B. Como o resultado sobrevive ao JSON e a correção do `Response` (pontos 4 e 5)

**B1 — Menor mudança: usar o status HTTP só na exclusão**
- **Descrição:** `Web/Handlers/CategoryHandler.DeleteAsync` monta o `Response` com `(int)result.StatusCode` e a `Message` do corpo, sem usar o `Code` do corpo. `Response<T>` não muda.
- **Atende:** a parte do Web de *Anúncio*, *Status da resposta*, *Mensagem de bloqueio* e das duas mensagens genéricas.
- **Custo:** um método.
- **Risco:** o erro do `Response` continua nos outros handlers do Web. Hoje as telas que usam `ReadFromJsonAsync` tratam um 400 como sucesso, porque `IsSuccess` é sempre verdadeiro. Exemplo conferido no código: ao criar um lançamento que falha, a tela mostra o texto da falha como sucesso e sai da página. Os `GetFromJsonAsync` não sofrem com isso, porque já lançam exceção quando o status não é 2xx.
- **Revisão:** se a correção global (B2) for aprovada, B1 vira só um caso dela.

**B2 — Corrigir `Response<T>` e `PagedResponse<T>` para todo mundo**
- **Descrição:** fazer o `Code` ir e voltar no JSON, com um setter privado e `[JsonInclude]`, ou com um parâmetro no `[JsonConstructor]`. A forma exata **não foi verificada**. A correção precisa incluir `PagedResponse<T>`.
- **Atende:** o mesmo que B1, e ainda corrige as outras telas.
- **Custo:** pequeno no Core, mas muda o comportamento de todas as telas que leem `IsSuccess`. Erros que hoje aparecem como sucesso passam a aparecer como erro. Cada tela precisa de revisão e teste.
- **Outro risco:** o `Code` do corpo (por exemplo, 404 vindo do handler) pode ser diferente do status HTTP (400) nos outros endpoints, e passa a confundir.
- **Revisão:** se outra mudança precisar de `IsSuccess` correto em mais telas.

**Recomendação:** B1 nesta mudança.
- **Manutenibilidade:** mantém o escopo pequeno.
- **Testabilidade:** o teste fica num só método.

B2 é **candidata a ADR** e a uma mudança OpenSpec própria. **Depende do PO:** aceitar que as outras telas sigam erradas até lá.

---

## C. Mapeamento de status só na exclusão de categoria (pontos 4 e 6)

Nas duas alternativas:

- a busca da categoria por Id+UserId vem **antes** da checagem de lançamentos, para garantir *Resposta idêntica* e *Somente o dono*;
- a resposta 500 da Api leva um texto fixo, sem `ex.Message` e com `Errors` nulo (*Sem detalhe técnico*). Hoje o `catch` de `DeleteAsync` devolve `ex.Message`;
- o `.Produces` do endpoint passa a declarar 409, 400 e 500.

**C1 — Menor mudança: códigos no próprio `Response`, traduzidos no endpoint**
- **Descrição:**
  - `DeleteAsync` (Api) devolve 200, 409, 400 ou 500 no `Code`, trocando o 404 atual por 400 só neste método.
  - O endpoint devolve `TypedResults.Json(result, statusCode: result.Code)` ou faz um `switch` explícito.
  - `ICategoryHandler` não muda.
- **Atende:** *Status da resposta*, *Resposta idêntica* e *Somente o dono*. *Sem autenticação* já está atendido pelo `RequireAuthorization()` do grupo.
- **Custo:** baixo. O `HandleAsync` é `private` e precisa virar uma função testável (`internal` ou estática pública).
- **Risco:** o significado de cada número fica espalhado entre o handler e o endpoint, e um 404 esquecido vira um status errado.
- **Revisão:** se outros endpoints passarem a precisar de 409 ou 500.

**C2 — Resultado explícito, com enum novo no Core**
- **Descrição:** criar um enum, por exemplo `EDeleteCategoryResult` em `Core/Enums` (Concluida, Bloqueio, NaoEncontrada, Falha), que o endpoint traduz por `switch` para 200, 409, 400 ou 500.
- **Atende:** o mesmo que C1.
- **Custo:** maior, porque `ICategoryHandler` é implementado pela Api **e pelo Web**, e os dois mudam. É um contrato novo para manter.
- **Risco:** baixo de erro de status. O custo está no tamanho da mudança.
- **Revisão:** se surgir um padrão de resultado para todos os handlers (ADR).

**Recomendação:** C1, com um `switch` explícito e testado.
- **Manutenibilidade:** não mexe na interface compartilhada.
- **Testabilidade:** um teste por status.

Fazer o mesmo em todos os endpoints contraria a convenção do CLAUDE.md ("qualquer falha do handler vira HTTP 400"). Isso seria **ADR** e pediria atualizar o CLAUDE.md. Nesta mudança, só a exclusão de categoria muda, e a exceção à convenção precisa ser registrada na documentação.

---

## D. Mensagens, falha de comunicação/401 e pedido repetido (pontos 7, 8 e 12)

Fatos que valem para as duas alternativas:

- O cenário "Bloqueio traz somente a mensagem de bloqueio" exige que a **mensagem da resposta** da API seja exatamente o texto de bloqueio. Então a API monta esse texto em qualquer alternativa. O nome vem da categoria já buscada.
- A mensagem genérica com `{nome}` **só pode ser montada no Web**. Na falha de comunicação não existe resposta, e na falha inesperada a API pode nem ter o nome, por exemplo quando o banco recusa já a primeira consulta.
- **Não verificado:** com sessão expirada, a API pode devolver 401 ou um redirecionamento seguido de HTML. O `CookieHandler` envia `X-Requested-With`, o que costuma produzir 401, mas isso não foi testado.

**D1 — Menor mudança: o handler do Web separa "respondeu" de "não respondeu"**
- **Descrição:**
  - `Web CategoryHandler.DeleteAsync` devolve um `Response` com o status real quando ele é 200, 409, 400 ou 500.
  - Em qualquer outro caso, ele lança exceção: `HttpRequestException`, `TaskCanceledException`, 401, status inesperado ou corpo ilegível (`JsonException`).
  - Na tela, `OnDeleteAsync` decide pelo status:
    - 200: retira a categoria da lista e anuncia a exclusão;
    - 409 ou 400: mostra a `Message` da API;
    - 500: mostra a mensagem genérica montada com `title`.
  - O `catch` troca `ex.Message` pela mensagem genérica.
  - Pedido repetido: um conjunto de ids "em andamento" dentro de `OnDeleteAsync`, que ignora um segundo pedido da mesma categoria, e o botão desabilitado enquanto o pedido está em andamento. O id sai do conjunto no `finally`; sem isso, o cenário "Novo pedido depois que o anterior terminou" falha.
- **Atende:** *Anúncio*, *Mensagem de bloqueio*, as duas mensagens genéricas, inclusive o cenário "Pedido processado pelo servidor não é tratado como falha de comunicação" (o 400 não cai no `catch`), *Sem detalhe técnico* (na tela) e *Pedido repetido*.
- **Custo:** baixo. Dois métodos e o `.razor`.
- **Risco:** um status que a API passe a usar no futuro cai como falha de comunicação. Nunca anuncia uma exclusão falsa.
- **Revisão:** se a API passar a devolver outros status na exclusão.

**D2 — A tela monta todas as mensagens e o handler nunca lança exceção**
- **Descrição:**
  - O handler do Web converte tudo em `Response`, inclusive a falha de comunicação, que recebe um código reservado, por exemplo 0.
  - A tela tem os textos fixos das mensagens, inclusive o de bloqueio, e escolhe pelo código. A API continua mandando o texto de bloqueio, por causa da spec.
  - Pedido repetido: só o botão desabilitado, pelo `IsBusy`, que trava a lista inteira.
- **Atende:** o mesmo que D1.
- **Custo e risco:**
  - o texto de bloqueio fica duplicado na API e na tela, e uma alteração futura pode deixar as duas cópias diferentes;
  - o "código 0" é uma convenção nova;
  - o controle só pelo botão fica no `async void` e é difícil de testar.
- **Revisão:** se o PO quiser textos traduzíveis, mantidos só no cliente.

**Recomendação:** D1.
- **Segurança:** o `ex.Message` some da tela.
- **Confiabilidade:** só anuncia a exclusão com 200.
- **Testabilidade:** a proteção contra o pedido repetido fica em `OnDeleteAsync`, que é público, e não no `async void`.
- **Manutenibilidade:** cada texto fica num lugar só.

**Depende do PO:** confirmar que uma sessão expirada, mesmo sem tratamento de 401 hoje, pode só mostrar a mensagem genérica, sem levar o usuário ao login.

---

## E. Registro de falha: mecanismo, formato, máscara e id numérico (pontos 9, 10 e 11)

Fatos que valem para as duas alternativas:

- **Id numérico:**
  - ele precisa vir do cookie (claim `NameIdentifier`, **não verificado**, ver o topo do documento), lido no endpoint e passado ao handler por uma propriedade nova do `DeleteCategoryRequest`;
  - buscar o id no banco (`UserManager`) falharia justamente no cenário "o banco de dados recusa a conexão";
  - por isso o id do banco foi descartado.
- **Não passar a exceção ao `ILogger` como objeto:** `LogError(ex, ...)` grava `ex.ToString()` sem a máscara. O texto já mascarado vai como campo.
- **Data e hora UTC:** o console padrão não garante UTC, então `DateTime.UtcNow` vai como campo próprio.
- **Logs do EF Core:** o EF registra falhas de comando no nível `Error`, e o nível mínimo `Information` do `appsettings.json` deixa esses registros passarem. O texto da exceção pode sair ali sem máscara. É **não verificado** se algum desses textos contém endereço de e-mail.

**E1 — Menor mudança: `ILogger<CategoryHandler>` direto no handler**
- **Descrição:**
  - o handler recebe um `ILogger`;
  - no `catch`, chama `LogError("... {OccurredAtUtc} {CategoryId} {UserId} {Error}", ...)`, com `Error` já passado pela função de máscara;
  - a máscara é uma função estática que usa uma expressão regular e troca cada endereço de e-mail por `***`;
  - o destino é o console da API (logs do Docker).
- **Atende:** *Registro de falha* e *Registro sem dados pessoais*, dentro do próprio registro.
- **Custo:** baixo. Não precisa de pacote novo.
- **Risco:**
  - Testar o `ILogger` com Moq é trabalhoso, porque `LogError` é um método de extensão.
  - O console se perde quando o contêiner é recriado, o que conflita com H7 ("o registro não é apagado").
  - Um desenvolvedor futuro pode esquecer a máscara em outro `catch`.
- **Revisão:** se o suporte precisar consultar registros antigos (H7).

**E2 — Interface própria de registro de falha**
- **Descrição:**
  - criar uma interface, por exemplo `IFailureLog.Write(categoryId, userId, exception)`, registrada com `AddTransient`;
  - a implementação aplica a máscara **dentro** dela, monta o texto e o horário UTC e grava pelo `ILogger`;
  - gravar numa tabela do banco foi **descartado**, porque falharia quando o banco estiver fora.
- **Atende:** o mesmo que E1.
- **Custo:** uma interface, uma classe e o registro de serviço.
- **Risco:** baixo. A máscara fica num ponto só.
- **Revisão:** se H7 exigir um destino durável (arquivo ou serviço externo). Basta trocar a implementação.

**Recomendação:** E2.
- **Segurança e LGPD:** todo texto passa obrigatoriamente pela máscara.
- **Testabilidade:** o handler é testado com Moq da interface, e a máscara com xUnit puro, usando os 4 cenários de e-mail da spec.
- **Manutenibilidade:** E2 pode virar o **padrão de log** do projeto (candidata a ADR).

**Depende do PO / encarregado de dados:**
1. **H8:** a base legal para guardar o identificador do usuário continua em aberto.
2. **H7:** o destino durável (por quanto tempo e onde).
3. **Conflito na spec:** os cenários dizem que o erro completo é "exatamente `Connection refused`", mas o vocabulário define erro completo como "todo o detalhe técnico, sem cortes" (com pilha e exceções internas). Numa falha real, "Connection refused" provavelmente vem numa exceção interna (**não verificado**). Falta decidir se o erro completo é a mensagem ou o `ToString()` inteiro.

---

## F. Migração e reversão, testes e consulta de contagem (pontos 13, 14 e 15)

Nas duas alternativas, a consulta é `AnyAsync` (existência, não contagem) em `Transaction` com `CategoryId == id && UserId == request.UserId`. O filtro segue a letra do requisito *Bloqueio* ("lançamento do dono") e a H6. O índice `IX_Transaction_CategoryId` já atende (H1: desempenho não medido). Contar com `CountAsync` não traz ganho, porque a spec só pergunta se existe ao menos um lançamento.

**F1 — Menor mudança: sem pacote novo, banco verificado à mão**
- **Migração:**
  - uma migração nova, só se A2 for escolhida, com `[DbContext]` e `[Migration]`, o snapshot e os dois mappings;
  - `Down` volta a FK para `Cascade`;
  - reversão: `dotnet ef database update AddReportsViews` (**não verificado**).
  - Subir a API nova sobre um banco antigo ou o contrário não perde dados: o `Restrict` só recusa. O código antigo com `Restrict` devolveria 400 com detalhe técnico ao excluir uma categoria com lançamentos.
- **Testes que rodam de fato** (xUnit e Moq):
  - a função de máscara;
  - a ida e volta do `Response` no JSON;
  - o `switch` de status do endpoint, com `ICategoryHandler` simulado;
  - o formato do registro, em `IFailureLog`.
- **Web:** com uma `ProjectReference` ao `ClaudeStore.Web` (uma referência de projeto, não um pacote), também dá para testar:
  - o handler do Web, com `HttpMessageHandler` simulado;
  - `OnDeleteAsync`, com Moq de `ICategoryHandler`, `ISnackbar` e `IDialogService`. O método e as propriedades `[Inject]` são públicos.

  **Não verificado:** se essa referência compila no projeto de teste e se dispensa o bUnit.
- **Atende (verificação automática):**
  - *Status da resposta* (só o mapeamento);
  - *Sem detalhe técnico* (só o mapeamento);
  - *Registro sem dados pessoais*;
  - com a referência ao Web: *Anúncio*, *Mensagem de bloqueio*, as duas mensagens genéricas e *Pedido repetido*.
- **Não cobre automaticamente:** o handler da Api depende do `AppDbContext`, e não há provider de banco nos testes. Por isso ficam sem teste automático:
  - *Bloqueio*;
  - *Exclusão sem lançamentos*;
  - *Somente o dono*;
  - *Resposta idêntica*;
  - o 500 com registro real;
  - *Preservação*, com a corrida e a FK.

  Esses itens ficam como roteiro manual contra o PostgreSQL do Docker, com evidência em `estudo/`. Uma saída para parte deles seria isolar a consulta numa interface, mas isso não é proposto aqui. Outra seria um `AppDbContext` com `UseNpgsql` apontando para uma porta fechada, que gera uma falha de conexão real sem Docker e cobriria o 500, o registro e a máscara (**não verificado**).
- **Custo:** baixo.
- **Risco:** o núcleo da regra de negócio e a regra mais importante para os dados do usuário ficam sem teste automático.
- **Revisão:** se a regra quebrar sem ninguém perceber.

**F2 — Testes de integração com PostgreSQL real**
- **Pacotes:** adicionar Testcontainers.PostgreSql ou equivalente (**pacote novo: precisa de confirmação**). Em `dotnet test`, um teste de handler contra um banco de verdade, com as migrations aplicadas:
  - bloqueio;
  - FK `Restrict`;
  - corrida simulada com duas conexões.
- **Web:** adicionar ao `ClaudeStore.Tests` uma referência ao `ClaudeStore.Web`, e talvez bUnit para a tela. Se uma referência a um projeto Blazor WebAssembly compila no projeto de teste é **não verificado**.
- **Migração:** igual a F1.
- **Atende:** a verificação automática de todos os requisitos, inclusive *Preservação*.
- **Custo:** pacotes novos; Docker obrigatório para `dotnet test`, o que muda a "definição de finalizado"; testes mais lentos.
- **Risco:** o teste pode falhar em máquinas sem Docker.
- **Revisão:** se a CI não tiver Docker.

InMemory foi descartado: não aplica FK nem reproduz a corrida.

**Recomendação:** depende do PO, porque o buraco de F1 é grande.
- **F1**, com a referência ao Web, se o PO aceitar o roteiro manual para o núcleo da regra:
  - manutenibilidade: nenhum pacote novo e nenhuma mudança na definição de finalizado;
  - antes de mexer, testes de caracterização do `Response` (o `Code` perdido) e do endpoint.
- **F2**, se a *confiabilidade dos dados do usuário* (*Bloqueio* e *Preservação*) exigir teste automático. Para essa regra central, F2 é a opção mais segura.

**Depende do PO/dev:** escolher entre F1 e F2, e autorizar a referência ao Web ou os pacotes.

---

## Resumo

| Grupo | Recomendação | Alternativa que não cumpre a spec |
|---|---|---|
| A | A2: checagem no handler e FK `Restrict` (com captura do `23503` como bloqueio) | A1 (corrida) |
| B | B1: status HTTP no handler do Web, só na exclusão | — |
| C | C1: `switch` explícito no endpoint, com 404→400 | — |
| D | D1: o Web separa "respondeu" de "não respondeu" e guarda os ids em andamento | — |
| E | E2: interface própria com máscara interna e id vindo do cookie | buscar o id no banco (falha com o banco fora) |
| F | Decisão do PO: F1 (sem pacote, referência ao Web, núcleo da regra só no roteiro manual) ou F2 (PostgreSQL real) | — (F1 deixa *Bloqueio* e *Preservação* sem teste automático) |

**Candidatas a ADR (afetam outras mudanças):**
- correção global de `Response`/`PagedResponse` (B2);
- status HTTP por resultado em todos os endpoints (contraria a convenção atual do CLAUDE.md);
- padrão de registro de falha com máscara (E2);
- `ex.Message` exposto nos outros handlers. No `TransactionHandler`, durante a corrida, o texto aparece na tela como sucesso.

**Depende do PO:**
- autorizar a migração (A2);
- aceitar que as outras telas sigam com `IsSuccess` errado (B1);
- sessão expirada mostrar só a mensagem genérica (D);
- H7 (onde e por quanto tempo guardar o registro), H8 (base legal) e o formato do erro completo (E);
- escolher entre F1 e F2, e autorizar a referência ao Web nos testes ou os pacotes novos (F).
