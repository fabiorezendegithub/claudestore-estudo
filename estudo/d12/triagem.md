# D12: triagem dos relatórios de segurança

Data: 23/12/2026. Execução analisada: [run 51439323760](https://github.com/fabiorezendegithub/claudestore-estudo/actions/runs/51439323760), branch `main`, commit `975e3c9`. Os relatórios ficam nos artefatos da execução por 90 dias.

## Decisão

Nenhum achado alto ou crítico em aberto; nada exige correção ou aceite formal de risco para seguir. Por decisão do aluno em 23/12/2026, **nada desta lista é corrigido no D12**: os itens reais vão para o backlog abaixo, e as correções entram depois, por PR, na `main` já protegida.

## Resultado

| Análise | Resultado |
|---|---|
| SAST (CodeQL: C#, JavaScript e Actions) | 0 alertas |
| SCA | 0 vulnerabilidades nos 5 projetos; licenças dentro da lista (uma exceção já registrada, `xunit.abstractions`) |
| DAST (ZAP) | 0 alto; Web: 4 médios e 7 baixos; API: 1 médio e 6 baixos (tipos de alerta) |

## Já corrigido no D12

| Achado | Evidência |
|---|---|
| DAST alto: nginx com vulnerabilidades conhecidas | bloqueou o PR #3, abriu a issue #5 (P1, ligada à Feature #4); corrigido com `nginx:1.30.9-alpine` (commit `170a8f8`); issue fechada |

## Limites: o que "nenhum alerta" não cobre

- O ZAP não fez login: nada atrás da autenticação foi testado.
- A análise C# (`build-mode: none`) registrou erros de compilação, portanto foi parcial. Os arquivos `.razor` foram extraídos (21 de 21). Fonte: diagnósticos do SARIF, lidos pelo subagente de triagem.
- Os scripts Python da esteira e o Bootstrap copiado em `wwwroot/lib` não são analisados; as imagens base do Docker não têm varredura própria.

## Backlog (itens reais)

| Prioridade | Item | Onde | Observação |
|---|---|---|---|
| 1 | `ex.Message` devolvido na resposta | `CategoryHandler.cs` (33, 60, 153, 179), `TransactionHandler.cs` (41, 77, 100, 120, 150) | muda o comportamento: mudança OpenSpec, seguindo o ADR 0001. Nenhuma ferramenta detectou |
| 1 | Erro 500 sem login em rotas de conta | `/v1/Identity/`: `confirmEmail`, `forgotPassword`, `refresh`, `resendConfirmationEmail` | reproduzir antes; causa não confirmada |
| 2 | Cabeçalhos no site: anti-clickjacking, `nosniff`, `Permissions-Policy`; remover CORS `*` dos estáticos; `server_tokens off` | `ClaudeStore.Web/nginx.conf` | `location` com `add_header` próprio não herda os do `server` |
| 2 | `nosniff` na API | API | |
| 2 | OpenAPI mapeado fora de Development | `AppExtension.cs` (`UseDocumentation`) | não detectado por ferramenta |
| 2 | `.env` fora do `.dockerignore` | `.dockerignore` | entraria no estágio de build; a imagem final só copia o `publish` |
| 3 | DAST com login (usuário de teste no job) | `.github/workflows/seguranca.yml` | |
| 3 | CodeQL C# com build | idem | |
| 3 | `Content-Security-Policy` | `nginx.conf` | alto risco de quebrar o Blazor; começar em Report-Only |
| 3 | COOP e CORP | `nginx.conf`, API | |
| 3 | Dockerfiles sem `USER` | Api e Web | exige confirmação para alterar |
| 3 | `pageSize` sem máximo | endpoints de listagem | a tela de lançamentos pede 1000 |
| 3 | Varredura de imagem de contêiner | esteira | |

## Aceitos sem ação (severidade média ou baixa)

| Alerta | Motivo |
|---|---|
| Application Error Disclosure e Debug Error Messages em `swagger.json` | falso positivo: é a descrição do erro 500 documentado no DELETE de categoria |
| Timestamp Disclosure | falso positivo: constantes numéricas em JavaScript |
| Content-Type inesperado em `/swagger/` | falso positivo: é a página HTML do Swagger |
| SRI ausente no Google Fonts | pouco prático para essa folha de estilo |
| COEP ausente | sem ganho claro aqui e pode quebrar as fontes externas |

## Os três prompts de triagem

| Prompt | Aplicação no primeiro relatório |
|---|---|
| SEG-2 (SAST) | pede análise dos achados críticos e altos: não houve nenhum. Na prova, o `cs/path-injection` plantado é verdadeiro positivo (o parâmetro da URL vai direto para `File.ReadAllText`); o PR foi fechado sem mesclar, por isso não há correção nem teste |
| SEG-3 (SCA) | idem: nenhuma vulnerabilidade no primeiro relatório. As duas da prova vieram do pacote plantado, direto, que o código não chama |
| SEG-4 (DAST) | tabelas acima, mais a classificação e a configuração abaixo |

### OWASP Top 10 (2025) por tipo de alerta

Classificação feita pelo agente, de memória, não pela ferramenta; conferir antes de reaproveitar.

| Categoria | Alertas | Componente |
|---|---|---|
| A01 Controle de acesso | CORS `*` nos estáticos | `nginx.conf` |
| A02 Configuração insegura | CSP, anti-clickjacking, `nosniff`, Permissions-Policy, COOP, CORP, COEP, versão no `Server`, Content-Type no `/swagger/` | `nginx.conf`, API |
| A03 Cadeia de suprimentos | nginx vulnerável (corrigido) | `ClaudeStore.Web/Dockerfile` |
| A08 Integridade | SRI ausente | `index.html` |
| A10 Tratamento de condições excepcionais | erros 500 do Identity, Application Error Disclosure, Debug Error Messages | rotas `/v1/Identity/`, `swagger.json` |
| sem categoria | Timestamp Disclosure (falso positivo) | JavaScript publicado |

### Cabeçalhos: configuração proposta, não aplicada nem testada

Em `ClaudeStore.Web/nginx.conf`, no bloco `server` e repetida dentro do `location` dos estáticos (lá, no lugar da linha do CORS):

```nginx
server_tokens off;
add_header X-Frame-Options "DENY" always;
add_header X-Content-Type-Options "nosniff" always;
add_header Permissions-Policy "camera=(), microphone=(), geolocation=()" always;
add_header Cross-Origin-Opener-Policy "same-origin" always;
add_header Cross-Origin-Resource-Policy "same-origin" always;
add_header Content-Security-Policy-Report-Only "default-src 'self'; script-src 'self' 'wasm-unsafe-eval' 'unsafe-inline'; style-src 'self' 'unsafe-inline' https://fonts.googleapis.com; font-src 'self' https://fonts.gstatic.com; img-src 'self' data:; connect-src 'self' http://localhost:5500" always;
```

Na API, antes do mapeamento dos endpoints:

```csharp
app.Use((context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    return next();
});
```

## Como foi feita

Um subagente (modelo Opus) leu os relatórios e o código, só em leitura. O agente principal conferiu as contagens nos relatórios e, no código, o `ex.Message`, o `UseDocumentation`, o `nginx.conf` e o `.dockerignore`.
