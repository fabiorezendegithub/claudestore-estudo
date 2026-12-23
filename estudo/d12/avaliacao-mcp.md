# D12, passo 7: algum MCP elimina uma cópia manual?

**Situação:** aceita em 23/12/2026; os conectores já existentes ficam como estão (limitação registrada). Nenhum MCP foi chamado nem conectado para esta avaliação.

**Recomendação:** não conectar nenhum MCP agora. As cópias encontradas já se resolvem com o `gh` ou com o terminal.

## Critério

Só vale conectar se o MCP eliminar uma cópia que **acontece de verdade**, que **se repete** e que **uma ferramenta já instalada não resolve**. Cada MCP traz mais ferramentas, credenciais e textos de fora para a sessão.

## Cópias do fluxo atual

| Cópia manual | Evidência | MCP possível | Alternativa que já existe | Vale o MCP? |
|---|---|---|---|---|
| Descrição do PR, do arquivo para o GitHub | `estudo/d10/pr-descricao.md` e `estudo/d11/pr-descricao.md`; PRs 1 e 2. **Hipótese:** o texto foi colado à mão | GitHub | `gh pr create --body-file <arquivo>` | Não |
| Saída de testes para `estudo/` | Arquivos `*-resultado.txt` do D10 e do D11; o diário diz que o desenvolvedor rodou os comandos no D8 | Nenhum específico | `dotnet test \| Tee-Object <arquivo>` | Não |
| Resultado da tela (print, HAR) | `estudo/d9/03-bloqueio-na-tela.png` e a demanda 6 do D6 | Navegador (Playwright) | Os testes `ClaudeStore.E2E` já verificam a tela | Não |
| Consulta ao banco nos roteiros | Roteiros `.ps1` do D10 e do D11 | PostgreSQL | Os próprios roteiros, já repetíveis | Não; daria ao agente acesso direto ao banco |
| Requisitos e tarefas do Azure DevOps | **Não existe:** o diário registra "sem ligação" | Azure DevOps | Não se aplica | Não hoje |

## O que pode mudar a decisão

O passo 4 do módulo pede abrir um Bug P1 no Azure DevOps para achado crítico ou alto.

- **Abrir o bug** deve ser tarefa da esteira, para funcionar sem ninguém com o Claude aberto. Não pede MCP.
- **Triar os achados** (prompts SEG-2 a SEG-4) pode virar uma cópia repetida do bug para a conversa. Se acontecer, reavalie o MCP do Azure DevOps: um projeto só, credencial de menor acesso, leitura liberada e escrita com confirmação.

Reavalie quando a mesma cópia for feita três vezes. O número é uma sugestão, não regra do curso.

## Menor privilégio também vale para o que já está conectado

Conectores da sua conta ou do aplicativo podem aparecer nesta sessão sem que o projeto precise deles. Sugestão: desligar neste projeto os que não são usados.

Para os conectores do claude.ai existe a opção `"disableClaudeAiConnectors": true`. Ela não entrou em `settings.proposto.json` por ser decisão sua, e não foi testado se alcança os conectores entregues pelo aplicativo de desktop.
