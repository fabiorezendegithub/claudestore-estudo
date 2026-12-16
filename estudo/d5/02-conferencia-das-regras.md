# Conferência das regras do `openspec/config.yaml`

**Atenção:** os artefatos foram gerados pelo mesmo agente que leu as regras, na mesma máquina. O teste mostra que as regras chegam pelo `openspec instructions` e podem ser seguidas. Não prova que outro agente ou outra pessoa as seguiria.

Demanda de teste: o relatório de lançamentos por período deve filtrar pela data de pagamento ou recebimento, não pela data de cadastro. Arquivos em `estudo/d5/proposta-de-teste/teste-regras-config/`.

`openspec validate --strict`: falhou na primeira vez (2 avisos por seções extras na spec) e passou depois do ajuste. A validação não confere as regras abaixo.

| Regra | Apareceu? | Onde e trecho |
|---|---|---|
| context: dado pessoal segue a LGPD | sim, incompleto | `spec.md`, nos dois requisitos: "base legal (LGPD) ainda não definida". Nenhum outro cuidado da LGPD é tratado. |
| context: cada usuário só acessa os próprios dados, validado no servidor | sim | `spec.md`, "Consulta restrita ao dono": "validada no servidor" |
| context: log e mensagem não expõem segredo, dado pessoal nem detalhe técnico | sim, só como risco | `design.md`, Risks: "devolve o texto da exceção"; `proposal.md`, Out of Scope. Nenhum requisito garante a regra. |
| proposal: registrar o fora do escopo | sim | `proposal.md`: "## Out of Scope" |
| proposal: citar a origem da demanda | sim | `proposal.md`, Why: "Origem: demanda informada pelo usuário" |
| specs: cenário negativo ou de limite em todo requisito | sim | `spec.md`: "Pago no último dia do período"; "Lançamento de outro usuário" |
| specs: linha "Regra:" em SBVR com termos do vocabulário | **não** (parcial) | `spec.md` tem as duas linhas "Regra:", mas usa termos que não estão em `docs/vocabulario.md`: "consulta", "período", "data de pagamento ou recebimento" (só citada na definição de lançamento). Registrado em `proposal.md`, ponto 6. |
| specs: base legal declarada ou em aberto | sim | `spec.md`: "(ponto em aberto)"; `proposal.md`, ponto 5 |
| specs: desempenho com meta numérica | não se aplica | A demanda não tem requisito de desempenho |
| design: estratégia de testes por nível e legados sem testes | sim | `design.md`: tabela "Estratégia de testes" e "Trechos legados sem testes" |
| tasks: cada tarefa em até meio dia | sim, só declarado | `tasks.md`: "(até meio dia)" em todas. A estimativa não foi verificada. |
| tasks: testes de caracterização antes de alterar | sim | `tasks.md`, 2.1 e 2.2, antes da 2.3 |
| tasks: teste Playwright por cenário observável na interface | sim | `tasks.md`, 3.1 a 3.4, um para cada um dos 4 cenários |
| tasks: teste de carga por requisito de desempenho | não se aplica | Não há requisito de desempenho |
