# ADR 0001 — Padrão de registro de falha

- **Status:** aceita no Gate 2 da mudança de origem, aprovado pelo PO em 18/12/2026 (`study-log.md`, D6); proposta em 17/12/2026
- **Origem:** decisão E2 da mudança `impedir-exclusao-categoria-com-lancamentos` (`estudo/d6/03-decisoes-do-po.md`)

## Contexto

A API não registra erros dos handlers hoje: nenhum handler usa `ILogger`, e os `catch` devolvem `ex.Message` ao cliente. O único log é o `LogWarning(ex, ...)` de `Program.cs`, no laço de nova tentativa da migração, que passa a exceção como objeto. O `openspec/config.yaml` exige que logs não exponham dado pessoal (LGPD). Passar a exceção como objeto ao `ILogger` grava `ex.ToString()` sem nenhuma máscara.

## Decisão

Toda falha inesperada que precise de registro passa por uma interface própria de registro de falha (nome sugerido `IFailureLog`), registrada com `AddTransient`. A implementação:

- grava data e hora em UTC, lidas de um `TimeProvider` injetado (nativo do .NET, testável sem pacote novo), os identificadores necessários (por exemplo, o da categoria) e o identificador numérico do usuário, nunca o e-mail;
- grava o erro completo (mensagem, exceções internas e rastreamento de pilha) com cada endereço de e-mail trocado por `***`, máscara aplicada dentro da implementação;
- escreve pelo `ILogger`, sem passar a exceção como objeto;
- não grava em tabela do banco (o registro precisa funcionar com o banco fora).

Guarda: sem prazo, por decisão do PO (17/12/2026).

## Consequências

- A máscara fica num ponto só e é testável com xUnit puro; a implementação de `IFailureLog` é testável por unidade com `ILogger` simulado e `TimeProvider` de horário fixo.
- Handlers que dependem do `AppDbContext` concreto (como o `CategoryHandler` da Api) **não** têm teste automático com Moq: sem provider de banco nos testes, a chamada ao `IFailureLog` é verificada por roteiro manual. Um `AppDbContext` com `UseNpgsql` apontando para host inexistente pode cobrir o caminho de falha de conexão sem Docker (não verificado). **Revisão (22/12/2026):** o `AppDbContext` com host inexistente funcionou (`CategoryHandlerDeleteAsyncBancoInalcancavelTests`), e os testes de contrato (InMemory, pacote aprovado em 21/12/2026, `estudo/d9/01-confirmacoes.md`) também cobrem o registro de falha do `CategoryHandler`. O registro real com o banco parado foi conferido no roteiro 8.5.
- O destino é o console da API, que se perde quando o contêiner é recriado; isso não atende à guarda sem prazo. O destino durável está por decidir (demanda separada).
- Guardar sem prazo conflita com o princípio da necessidade da LGPD; risco aceito pelo PO, a revisar com o encarregado de dados. A base legal para guardar o identificador do usuário ainda não foi confirmada (H8; provável legítimo interesse).
- Logs do próprio EF Core (categorias `Database.Command`, `Update`, `Query`) ficam fora deste padrão e podem conter texto sem máscara (não verificado). Na violação de FK tratada como bloqueio, o EF grava um `Error` esperado, que não é registro de falha. **Revisão (22/12/2026):** nos cenários dos roteiros 8.4 e 8.5 não apareceu e-mail nesses logs (`estudo/d10/`); isso não vale para qualquer outro erro.
- Outros handlers podem adotar o padrão em mudanças próprias; esta ADR não os altera, nem o `LogWarning` de `Program.cs`.

## Alternativas descartadas

Ver `design.md`, decisão E. `ILogger<CategoryHandler>` direto no handler: a máscara ficaria repetida em cada `catch` e o teste com Moq seria trabalhoso. Buscar o id do usuário no banco (`UserManager`): falharia justamente quando o banco recusa a conexão. Gravar o registro em tabela do banco: idem.

## Condição de revisão

Rever quando o destino durável for decidido (arquivo ou serviço externo), se H8 impedir guardar o identificador do usuário ou exigir prazo de guarda, ou se um segundo handler adotar o padrão e a interface precisar de outros campos.

## Atualização da máscara (22/12/2026)

A verificação da mudança mostrou endereços que escapavam da máscara (letras acentuadas, apóstrofo, domínio sem ponto). A expressão foi ampliada, mascarando mais em caso de dúvida (`user@host:5432` também vira `***`). Limites aceitos: endereço codificado (`%40`) não é reconhecido, e uma parte local sem aspas que comece por `'`, `=`, `{` ou crase deixa esse primeiro caractere visível.
