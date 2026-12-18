# D8 — Verificações 1.1 (claim `NameIdentifier`) e 1.2a (logs do EF Core com o banco parado)

Registro de 18/12/2026. Sem cookie, token, senha ou connection string.

## 1.1 — O login traz o identificador numérico no claim `NameIdentifier`?

Verificado **por leitura da configuração** (uma das duas formas que a tarefa admite):

- A API usa `AddIdentityCore<User>()` com `IdentityRole<long>` e `AddIdentityCookies()` (`BuilderExtension.cs`); o contexto usa chaves `long` em todas as entidades de Identity.
- Não existe `IUserClaimsPrincipalFactory` próprio nem inclusão manual de claims no código da API (busca por `ClaimsFactory`, `AddClaims` e `NameIdentifier` sem resultado).
- Portanto vale o comportamento padrão do ASP.NET Core Identity: `NameIdentifier` = `Id` do usuário (numérico, como texto) e `Name` = `UserName` (aqui, o e-mail, como o `userId` visto nas respostas da API).

Limite: não foi lido o claim em execução. A confirmação em execução fica para o roteiro manual do registro de falha (tarefas 8.4 e 8.5), que verifica o identificador numérico no log. Se lá o valor não vier, a decisão E volta ao PO.

## 1.2a — O que o EF Core grava como erro quando o banco falha?

Cenário: `docker compose stop postgres` com a API no ar e uma exclusão de categoria (a consulta falhou antes de qualquer `DELETE`). Log inteiro da API filtrado por `fail:` e `crit:`:

| Categoria do EF Core | Evento | Ocorrências |
|---|---|---|
| `Microsoft.EntityFrameworkCore.Database.Connection` | 20004 | 1 |
| `Microsoft.EntityFrameworkCore.Database.Command` | 20102 (Failed executing DbCommand) | 2 |
| `Microsoft.EntityFrameworkCore.Query` | 10100 | 1 |

- `Database.Connection` **grava erro** com o banco parado (era "não verificado" no tasks.md).
- `Microsoft.EntityFrameworkCore.Update` não apareceu: a falha ocorreu na consulta, antes do `DELETE`. Fica para a 1.2b (bloqueio por 23503).
- Os valores dos parâmetros aparecem como `'?'` (log de dados sensíveis desligado): o texto traz `@request_UserId='?'`, não o e-mail.
- Busca por `@` em todo o log: só apareceram nomes de parâmetro SQL (`@request_UserId` etc.); **nenhum endereço de e-mail** no log inteiro, incluindo as mensagens de erro.

Conclusão: neste cenário os logs do EF Core não trazem e-mail; a mitigação 1.4 **não é acionada por esta verificação**. A 1.2b ainda precisa confirmar o cenário do bloqueio.
