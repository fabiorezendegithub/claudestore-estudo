## O que muda

A mensagem de bloqueio da exclusão de categoria passa a informar **quantos lançamentos** a categoria possui:

- 1 lançamento: "Não é possível excluir a categoria {nome}: ela possui 1 lançamento. Exclua ou mova o lançamento antes."
- 2 ou mais: "... ela possui {n} lançamentos. Exclua ou mova os lançamentos antes."
- Quantidade não confirmada (lançamento criado durante o pedido e contagem que dá 0 ou falha): a mensagem anterior, sem número, com o mesmo status 409.

A contagem considera só os lançamentos do dono. Só a API muda; não há migration nem alteração no Web.

## Especificação

Mudança `informar-quantidade-no-bloqueio-de-categoria`, arquivada em `openspec/changes/archive/`. A especificação vigente passa de 15 requisitos e 51 cenários para 16 e 59.

## Evidências

- `dotnet build`: 0 erros; `dotnet test`: 150 aprovados.
- E2E (Playwright): 29 de 29 (`estudo/d11/e2e-resultado.txt`).
- Corrida no PostgreSQL do Docker: 59 verificações, 0 falhas (`estudo/d11/roteiro-corrida-resultado.md`).
- Testes novos falham sem o código que protegem (`estudo/d11/testes-falham-resultado.txt`).
- `dotnet format`: nenhum erro novo (`estudo/d11/format.txt`).
- Verificação sem problema crítico nem aviso; aceite do PO registrado no `study-log.md`.

## Limites

- "Contagem falha" e "contagem dá 0" foram testados só com simulação.
- A revisão do código foi feita por quem coordenou o subagente que o escreveu, sem revisão independente.
- A base legal (LGPD) para informar a quantidade ao dono segue como ponto em aberto.

🤖 Generated with [Claude Code](https://claude.com/claude-code)
