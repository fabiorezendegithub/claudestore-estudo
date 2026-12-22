## O que muda

- Categoria com lançamento não é mais excluída: a API responde 409 e a tela informa o motivo. A FK passou de cascata para `Restrict`.
- A exclusão usa o status HTTP real e grava registro de falha com e-mail mascarado.
- Especificação vigente: `openspec/specs/categorias/exclusao-de-categoria/spec.md`.

## Evidências

- Relatório e aceite do PO (com ressalvas): `estudo/d10/relatorio-aceite.md`
- Matriz cenário → teste: `openspec/changes/archive/2026-12-22-impedir-exclusao-categoria-com-lancamentos/testes.md`
- 138 testes de unidade e contrato e 24 Playwright: `estudo/d10/teste-final-build-test.txt` e `teste-final-e2e.txt`
- Cobertura das linhas alteradas: 98,8%
- Pacotes vulneráveis: nenhum (`estudo/d10/sca-pacotes.txt`)
- Revisão independente com segurança: `estudo/d10/revisao-independente.md`

SAST, DAST, teste de desempenho e pipeline de CI não existem neste projeto.

## Atenção na implantação

Há migration (FK `Restrict`), aplicada na inicialização da API. API e Web sobem juntas, e as abas abertas devem ser fechadas.

🤖 Generated with [Claude Code](https://claude.com/claude-code)
