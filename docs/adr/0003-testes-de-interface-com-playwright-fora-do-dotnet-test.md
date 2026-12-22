# ADR 0003 — Testes de interface com Playwright, fora do `dotnet test`

- **Status:** aceita no Gate 2 da mudança de origem, aprovado pelo PO em 18/12/2026 (`study-log.md`, D6); proposta em 17/12/2026
- **Origem:** decisão G (complemento de F, decisão do PO) da mudança `impedir-exclusao-categoria-com-lancamentos` (`estudo/d6/03-decisoes-do-po.md`)

## Contexto

- O `openspec/config.yaml` exige um teste Playwright por cenário observável na interface.
- O projeto `ClaudeStore.Tests` (xUnit e Moq) não tem pacote de navegador e roda sem Docker; a definição de finalizado do `CLAUDE.md` pede `dotnet test` passando.
- Testes de interface precisam da aplicação inteira no ar (Web, API e PostgreSQL pelo `docker compose`), de um pacote novo (`Microsoft.Playwright`) e do download dos navegadores (centenas de MB). Instalar pacote ou programa exige confirmação do usuário.
- Nada disso foi instalado nem verificado nesta máquina.

## Decisão

- Os testes de interface ficam num projeto separado, `ClaudeStore.E2E` (xUnit e Playwright para .NET), que roda contra a aplicação no Docker (Web em `http://localhost:5000`).
- O projeto fica **fora da `ClaudeStore.slnx`**: o `dotnet build` e o `dotnet test` da definição de finalizado não o compilam nem o rodam; ele é construído e rodado por comando próprio.
- A definição de finalizado passa a exigir rodar os testes E2E antes de finalizar uma mudança com cenários observáveis na interface, com resultado e trace guardados em `estudo/`. As seções "Comandos" e "Definição de finalizado" do `CLAUDE.md` são atualizadas na implementação da mudança de origem.
- Conta e dados de teste são criados pelo próprio teste, com valores gerados em tempo de execução; nenhum segredo vai para o repositório.

Alternativas descartadas:

- **Ficar na `ClaudeStore.slnx` e filtrar por `Trait` ou `Category`:** o `dotnet build` passaria a compilar o projeto e o pacote do Playwright, e o `dotnet test` dependeria de lembrar o filtro.
- **bUnit na tela:** também é pacote novo, não passa por navegador, API e banco reais e não atende à regra do `config.yaml`.
- **Só roteiro manual:** não é repetível e contraria o `config.yaml`.
- **E2E num ciclo seguinte (D9):** deixaria a mudança sem os testes de interface exigidos; o PO decidiu incluí-los agora.

## Consequências

- O `dotnet build` e o `dotnet test` continuam rápidos e sem Docker; o `CLAUDE.md` ("Estrutura") registra o projeto E2E como fora da solução.
- Finalizar a mudança passa a depender do Docker no ar e de um passo manual extra (rodar o E2E); se ele for esquecido, nada no `dotnet test` avisa.
- Navegadores de centenas de MB, conta e dados de teste no banco local, testes mais lentos e potencialmente instáveis.
- Cenários que a tela não mostra (status HTTP, log, FK, corrida) continuam em unidade ou roteiro manual.

## Condição de revisão

Rever se os testes E2E se mostrarem instáveis ou lentos demais para rodar antes de cada finalização, se o pacote ou a instalação dos navegadores for negada, ou no D9 (incluir o E2E no CI).

## Atualização (22/12/2026)

- O projeto `ClaudeStore.E2E`, o pacote do Playwright e o navegador foram instalados e usados nesta máquina: 24 testes, 24 aprovados, contra a aplicação no Docker (`estudo/d10/e2e-7.10-resultado.txt`).
- O trace só é gravado quando um teste falha; por isso essa execução não tem trace (`estudo/d10/e2e-7.10-nota.md`).
