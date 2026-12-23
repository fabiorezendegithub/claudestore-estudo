# D12, passo 5: política de permissões do Claude Code

**Situação:** aprovada e aplicada em 23/12/2026 pelo desenvolvedor, em `.claude/settings.json` (igual a `settings.proposto.json`). Os dois `settings.local.json` saíram do Git.

Sintaxe conferida na documentação oficial em 23/12/2026: [permissões](https://code.claude.com/docs/en/permissions.md), [configurações](https://code.claude.com/docs/en/settings.md), [gatilhos](https://code.claude.com/docs/en/hooks.md) e [sandbox](https://code.claude.com/docs/en/sandboxing.md).

## Como as regras funcionam

- A ordem é **negar, perguntar, permitir**. Uma regra de permitir nunca abre exceção em uma de negar ou perguntar.
- O que não tem regra segue o modo da sessão: no manual, o Claude pergunta; no automático, um classificador decide.
- As regras de todos os arquivos de configuração se somam.

## Classificação

"Permitir" significa **sem regra que bloqueie ou pergunte**. A proposta não cria nenhum `allow`, para não abrir nada.

### Comandos

| Assunto | Permitir | Perguntar | Negar |
|---|---|---|---|
| .NET | `dotnet build`, `test`, `restore`, `format --verify-no-changes` | pacote novo, `dotnet tool install`, `dotnet ef migrations`, `dotnet ef database update` | `dotnet ef database drop`, todo `dotnet user-secrets` |
| OpenSpec | `openspec validate`, `list`, `show` | | |
| Git | `status`, `diff`, `log`, criar branch | `commit`, `merge`, `push`, `pull`, `rebase`, `restore`, `clean`, `checkout --`, mudar os remotos | push forçado, `reset --hard`, apagar branch (local ou remota), push para `upstream` |
| Docker | `compose up`, `stop`, `start`, `down` sem volumes | `exec`, `run`, `inspect`, `system prune` | `down -v`, apagar volumes, `compose config` (mostra valores do `.env`) |
| Banco | | `psql` | scripts `drop-database` |
| Arquivos | leitura do projeto | apagar pasta inteira (`rm -r`, `Remove-Item -Recurse`) | |

### Áreas do repositório

| Área | Regra | Motivo |
|---|---|---|
| Código, testes, `docs/`, `estudo/`, mudanças OpenSpec em andamento | Permitir | Trabalho normal, revisado no diff e no commit |
| `.claude/` (raiz e API) | Perguntar | Guarda as próprias travas e o gatilho |
| `docker-compose.yml`, Dockerfiles, `ClaudeStore.Api/Migrations/` | Perguntar | O `CLAUDE.md` já exige confirmação |
| `.github/` | Perguntar | Vai guardar a esteira de segurança |
| `openspec/changes/archive/` | Perguntar | Histórico das mudanças |
| Arquivos de segredo | Negar | Ver abaixo |

### Rede

**Escolhido:** regras de permissão, porque o sandbox do Claude Code só roda em macOS, Linux e WSL2, não no Windows nativo.

- **Perguntar:** `WebFetch`, `WebSearch`, `curl`, `wget`, `Invoke-WebRequest`, `Invoke-RestMethod`, `ssh`, `scp`, `gh`, `npx` e instalação de pacotes.
- Não dá para "negar tudo e permitir alguns sites", porque negar sempre vence.
- **Efeito colateral:** pergunta também em `Invoke-RestMethod` para `localhost`, em `gh pr view` e na leitura da documentação oficial.

### Segredos (negar)

- `.env`, `.env.local` e variantes de ambiente. O `.env.example` continua liberado.
- `user-secrets`, `secrets.json`, `appsettings.Production.json`, `appsettings.Local.json`.
- Chaves e certificados: `.pem`, `.key`, `.pfx`, `~/.ssh`.
- Credenciais do Git, Docker, NuGet e `gh`, inclusive `gh auth token`.

## O que muda em relação ao atual

| Mudança | Por quê |
|---|---|
| Variações dos comandos proibidos | A regra atual `git push --force*` não pega `git push origin main --force`; a de `down -v` não pega `down --remove-orphans -v` |
| `dotnet add package*` e `dotnet package add*` | A regra atual exige o nome do projeto no meio do comando |
| Todo `user-secrets`, não só `list` | `set` colocaria a senha na conversa. **Você** continua usando no seu terminal |
| Leitura de `.env` pelo terminal | A regra atual de leitura já alcança `cat`, `head`, `tail` e `sed` no Bash; a documentação não diz o mesmo do PowerShell |
| Rede e áreas sensíveis | Hoje não há regra |
| `disableBypassPermissionsMode` | Impede ligar, neste projeto, o modo que pula as confirmações |
| Gatilho do OpenSpec | Passo 6 |

Todas as 27 regras de negar e as 14 de perguntar foram mantidas. A proposta tem 117 e 87; quase todas aparecem em par, uma para Bash e outra para PowerShell.

## Os dois `settings.local.json` versionados

São arquivos pessoais, mas estão no repositório público. Não têm segredo, só permissões amplas:

| Arquivo | Permissões que preocupam |
|---|---|
| `.claude/` | `dotnet run *`, `dotnet build *`, `New-Item *` e caminhos de outra máquina |
| `ClaudeStore.Api/.claude/` | `dotnet tool *` (instala ferramentas) e `dotnet ef migrations *` (o `CLAUDE.md` exige confirmação) |

**Recomendação:** tirar os dois do Git, acrescentar `**/.claude/settings.local.json` ao `.gitignore` e apagar o da API. O histórico do Git continua com as versões antigas, o que é aceitável, pois não há segredo.

```powershell
git rm --cached .claude/settings.local.json
git rm ClaudeStore.Api/.claude/settings.local.json
```

Depois, revise o arquivo da raiz, que continua no seu disco e valendo.

**Atenção:** pela documentação, o `settings.json` é lido da pasta onde a sessão começa, e no Windows o arquivo local também. Quem abre o Claude dentro de `ClaudeStore.Api/` fica com as permissões amplas e **sem as proibições da raiz**. Abra sempre na raiz. (Lido na documentação, não testado.)

## Limitações

- **As regras comparam texto e são contornáveis.** `sh -c "..."`, o caminho completo do programa ou um script passam. Elas evitam engano; não são barreira de segurança.
- **Os padrões foram conferidos só por simulação** de comparação de texto no PowerShell, não pelo Claude Code.
- **Rede:** um programa liberado, como `dotnet test`, pode acessar a internet sem perguntar.
- **Segredos:** a documentação avisa que uma busca na pasta inteira ou um script ainda pode ler um arquivo negado. As regras de terminal cobrem só os comandos mais comuns.
- **O gatilho roda fora dessas regras**, com o mesmo acesso do usuário.
- **O `.claudeignore` do repositório não tem efeito**, segundo a documentação. Não conte com ele para proteger `.env.local`.
- **Falso bloqueio:** a regra `*drop-database*` também barra comandos que só citam esse nome.
- **Proteção de verdade** exige isolamento (WSL2 com sandbox, contêiner ou máquina virtual) e não deixar segredo real na máquina.

## Como aplicar

1. Copie `validar-openspec.ps1` para `.claude/hooks/`. Faça isso antes do passo 3; sem o script, o gatilho dá erro a cada resposta.
2. Acrescente ao `.gitignore`:
   ```
   .claude/hooks/registro/
   **/.claude/settings.local.json
   ```
3. Substitua `.claude/settings.json` pelo conteúdo de `settings.proposto.json`.
4. Em uma sessão nova na raiz, confira `/status`, `/permissions` e `/hooks`.
5. Peça ao Claude algo que deva ser negado e sem risco, como `git branch -D branch-que-nao-existe`, e veja se ele é barrado.

## Gatilho do OpenSpec (passo 6)

- **Por que `Stop`:** o evento de fim de sessão (`SessionEnd`) não consegue bloquear. O `Stop` consegue, mas roda ao fim de **cada resposta**, não só da sessão.
- **Quando valida:** se `openspec/` difere do commit em que a sessão começou, contando commits, alterações e arquivos novos. Alteração pendente de antes da sessão também conta.
- **Inválido:** bloqueia uma vez, com o motivo. Se continuar inválido, avisa você e deixa parar, para não entrar em laço.
- **Sem `openspec` ou com erro inesperado:** mostra "a validação NÃO foi feita" e não bloqueia.
- **Registro:** `.claude/hooks/registro/validar-openspec.log`, com data, sessão e resultado. O `*.log` já é ignorado pelo Git; a linha nova do `.gitignore` cobre também os pontos de partida (`.base`).
- **Não cobre:** resposta interrompida por você, erro da API e mais de 120 segundos de execução. Neste último caso, o registro fica com `VALIDANDO` sem resultado.
- **Mudança em elaboração:** com só o `proposal.md`, a validação estrita falha, então o gatilho bloqueia uma vez a cada resposta nesse período. A mensagem orienta o Claude a não inventar artefatos só para passar.
- **Testes:** 14 de 14 verificações aprovadas em `gatilho-teste-resultado.txt`, com o evento simulado. Em sessão real, o gatilho disparou em 23/12/2026 e registrou `VALIDO` (2 itens). O bloqueio de uma especificação inválida só foi visto no teste simulado.
