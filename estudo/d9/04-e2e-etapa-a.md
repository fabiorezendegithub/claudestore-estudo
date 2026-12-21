# D9: testes de interface (Playwright), etapa A (tarefas 7.1 a 7.7)

Registro do que foi feito e executado em 21/12/2026. Nenhum segredo neste arquivo.

## O que foi criado

- Projeto `ClaudeStore.E2E` (xUnit 2.9.3 + `Microsoft.Playwright` 1.66.1), **fora** da `ClaudeStore.slnx`. Escrito por subagente (Opus), revisado por mim. Autorizado na 1.0 (`estudo/d8/07-confirmacoes-1-0.md`).
- Conta de teste gerada em cada teste (`e2e-<guid>@teste.local`, senha gerada na hora), criada pela API; login pela tela; categorias e lançamentos semeados pela API. O teste só exclui o que criou.
- Trace e screenshot salvos só quando o teste falha (`bin/Debug/net10.0/traces/`). Modo visível por `E2E_HEADED=1` e `E2E_SLOWMO`.
- O service worker da Web é bloqueado no contexto do teste: ele repete toda chamada à API e esconderia o DELETE da interceptação do cenário "Confirmação repetida durante a exclusão" (ver descoberta 20 de `estudo/d8/02-descobertas.md`).

## Comandos executados (pelo desenvolvedor) e resultado

| Comando | Resultado |
|---|---|
| `dotnet build ClaudeStore.E2E` | êxito |
| `playwright.ps1 install chromium` | Chromium 161 baixado (cerca de 317 MiB, mais o headless shell de 139 MiB) |
| `dotnet test ClaudeStore.E2E` (Docker no ar, navegador visível, `E2E_SLOWMO=400`) | **18 testes, 0 falhas**, 166,6 s, na primeira execução |
| `dotnet build` (solução, sem o E2E) | êxito |

## Limites

- A primeira execução foi no modo visível, com pausa de 400 ms; depois da mutação, o conjunto completo rodou escondido (padrão): ver o fim deste arquivo.
- A prova de mutação cobre só os testes de bloqueio (7.4). Os demais testes não foram submetidos a mutação.
- Os testes de falha (parar contêineres, tarefas 7.8, 7.9a e 7.9b) são a etapa B.

## Prova de mutação (21/12/2026)

Para saber se os testes realmente "mordem", estraguei de propósito a tela: em `ListCategories.razor.cs`, o status 409 passou a cair no mesmo ramo do 200 (remove a categoria da lista e anuncia "Categoria … excluída"), que é o defeito original da mudança. A Web do Docker foi reconstruída com isso (`docker compose up --build -d web`).

Resultado de `dotnet test ClaudeStore.E2E --filter "FullyQualifiedName~BloqueioDaExclusaoTests"`: **6 de 6 falharam**, nos 3 cenários de bloqueio e nas 3 variantes do `Theory`. Em todos, a falha foi "Expect ToBeVisibleAsync: a mensagem de bloqueio não foi encontrada" (a tela não mostrava o bloqueio).

A mutação foi desfeita no código (o `git diff` de `ClaudeStore.Web` fica vazio) e a Web foi reconstruída de novo. Conclusão: os testes de bloqueio detectam o defeito original.

Depois de restaurar o código e reconstruir a Web, `dotnet test ClaudeStore.E2E` no modo escondido (padrão): **18 de 18 passaram**, 115,1 s.
