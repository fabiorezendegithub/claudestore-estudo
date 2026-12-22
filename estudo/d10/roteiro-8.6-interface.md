# Roteiro 8.6 - interface no navegador

Tarefa 8.6 da mudança `impedir-exclusao-categoria-com-lancamentos`: roteiro manual em `http://localhost:5000` só para o que o Playwright (7.4 a 7.9b) não reproduz.

## Resultado

**Nenhum passo manual foi executado na 8.6.** O único cenário que o `ClaudeStore.E2E/LEIAME.md` registra como não reproduzível no navegador não tem nada observável na tela, por isso não há o que conferir à mão.

| Cenário | Por que o Playwright não reproduz | Onde fica coberto |
|---|---|---|
| Falha de comunicação não exige registro de falha | Sem resposta do servidor, o handler da API não roda, e a tela não enxerga o `IFailureLog` | Por construção (tarefa 5.2c): o `IFailureLog` só é chamado no `catch` geral do handler da API |

Os três candidatos da 7.9b (sem conexão, sessão expirada e falha de comunicação não anunciada) viraram teste de interface.

## Cenários da especificação sem teste Playwright

A especificação tem 50 cenários; 24 têm teste Playwright (`estudo/d10/e2e-7.10-resultado.txt`, 24 de 24 aprovados). Os outros 26 (numeração de `testes.md`) estão abaixo. Fora o cenário 42, o motivo de cada grupo foi escrito nesta tarefa: o `LEIAME.md` não os lista.

| Cenários | Assunto | Por que não há teste de interface | Onde fica coberto |
|---|---|---|---|
| 14 e 15 | Outro usuário tenta excluir a categoria | A tela só lista as categorias do próprio usuário, então a usuária B não tem como pedir a exclusão pela interface | Testes de contrato e roteiro 8.3 |
| 10 e 11 | Lançamentos preservados | O resultado é conferido no banco. Os lançamentos aparecem em outra tela, mas nenhum teste Playwright os confere depois da exclusão ou do bloqueio | Testes de contrato e roteiros 8.1 e 8.2 |
| 12 | Lançamento registrado durante a exclusão | Corrida entre dois pedidos, sem controle de ordem pela tela | Teste de contrato (`23503` simulado) e roteiro 8.4 |
| 16 a 20 | Resposta idêntica e pedido sem autenticação | Pedidos diretos à API | Testes de contrato e roteiro 8.3 |
| 22 a 25, 37 e 38 | Status e corpo da resposta | A tela não mostra o status nem o corpo | Testes de unidade e de contrato; roteiros 8.1 e 8.5 |
| 39 a 41 e 43 a 48 | Registro de falha | Fica no log da API | Testes de unidade e de contrato; roteiros 8.1 e 8.5 |
| 42 | Falha de comunicação não exige registro | Ver a tabela de "Resultado" | Por construção (5.2c) |

## Limite da sessão expirada

Os cenários de sessão expirada são testados apagando os cookies com a lista já carregada. **Um cookie vencido de verdade não é reproduzido** e não foi testado no navegador. A verificação 1.5 (`estudo/d8/05-sessao-expirada-1-5.md`) usou um cookie inválido por `curl`, também não um cookie vencido.

## Observação à parte: verificação manual do bloqueio no D9

Não faz parte da 8.6. Em 21/12/2026, o desenvolvedor usou a aplicação no Docker e viu a exclusão de categoria com lançamento ser bloqueada na tela (descoberta 21 de `estudo/d8/02-descobertas.md`). A captura `estudo/d9/03-bloqueio-na-tela.png` mostra a mensagem de bloqueio, a categoria ainda na lista e, no painel de rede filtrado, um pedido com status 409. A causa do comportamento anterior que ele relatou (categoria sumindo com mensagem de sucesso) continua **não confirmada**.
