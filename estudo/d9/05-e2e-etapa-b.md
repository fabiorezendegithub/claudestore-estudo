# D9: testes de interface (Playwright), etapa B (tarefas 7.8, 7.9a e 7.9b)

Registro do que foi feito e executado em 21/12/2026. Nenhum segredo neste arquivo.

## O que foi criado

- `Infra/DockerCompose.cs`: roda **só** `docker compose stop` e `docker compose start`, com lista fechada de subcomandos e de serviços (`postgres`, `api`, `web`). Religa os três no `finally` e espera a aplicação responder (`Infra/AppHealth.cs`, prazo de 90 s).
- `Falhas/ContainersParadosTests.cs` (7.9a, marcados com `Categoria=ParaContainers`): "Servidor indisponível mostra a mensagem genérica" (API parada), "Falha inesperada mostra somente a mensagem genérica" e "Falha inesperada não é anunciada como exclusão" (banco parado, API no ar; o teste exige que o `DELETE` receba 500).
- `Falhas/FalhaDeComunicacaoNoNavegadorTests.cs` (7.9b): "Sem conexão mostra a mensagem genérica" (navegador offline), "Sessão expirada mostra a mensagem genérica" e "Falha de comunicação não é anunciada como exclusão" (cookies apagados com a lista já carregada).
- Não virou teste de interface: "Falha de comunicação não exige registro de falha" (cenário 42): sem resposta, o handler da API nem roda. Coberto por unidade (`CategoryHandlerDeleteAsyncBancoInalcancavelTests`), registrado no `LEIAME.md` e em `testes.md`.
- 7.8: a paralelização do xUnit já estava desligada (`AssemblyInfo.cs`). O `LEIAME.md` documenta como parar e religar contêineres e que, se a execução for interrompida, o conserto é `docker compose start` (nunca `down -v`).

## Comandos executados (pelo desenvolvedor) e resultado

| Comando | Resultado |
|---|---|
| `dotnet test ClaudeStore.E2E --filter "Categoria!=ParaContainers"` | **21 de 21 passaram**, 105,2 s (18 da etapa A + 3 da 7.9b) |
| `dotnet test ClaudeStore.E2E --filter "Categoria=ParaContainers"` | **3 de 3 passaram**, 27,6 s (API e banco foram parados e religados) |

Total da suíte E2E: **24 testes, 0 falhas.**

## Limites

- Os testes passaram na primeira execução e **não passaram por prova de mutação**. Só os de bloqueio (7.4) foram estragados de propósito (ver `04-e2e-etapa-a.md`).
- Apagar os cookies simula uma sessão sem cookie, não um cookie vencido de verdade. O status da sessão expirada no navegador (401 ou 302) não foi registrado; os testes não dependem dele.
- Não foi medido o tempo da falha com o banco parado (o teste dá até 60 s de folga).
- A 7.10 (rodar o E2E como verificação final, com resultado e trace em `estudo/`) depende dos roteiros manuais do grupo 8 e continua pendente.
