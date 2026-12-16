# Tasks

## 1. Preparação

- [ ] 1.1 (até meio dia) Obter do PO as respostas dos pontos em aberto e atualizar os artefatos; verificar com `openspec validate --strict`
- [ ] 1.2 (até meio dia) Preparar o projeto de testes de integração com PostgreSQL; verificar com um teste simples passando
- [ ] 1.3 (até meio dia) Preparar o Playwright; verificar abrindo a lista de lançamentos num teste

## 2. Consulta por período

- [ ] 2.1 (até meio dia) Antes de alterar o código, criar testes de caracterização de `GetByPeriodAsync` e do endpoint (filtro, ordenação, paginação, dono); verificar que passam
- [ ] 2.2 (até meio dia) Antes de alterar o código, criar teste Playwright de caracterização da lista de lançamentos; verificar que passa
- [ ] 2.3 (até meio dia) Trocar o filtro para `PaidOrReceivedAt` e ajustar os testes; verificar os cenários "pago dentro", "cadastrado dentro e pago fora", "último dia" e "outro usuário" com `dotnet test`

## 3. Interface

- [ ] 3.1 (até meio dia) Teste Playwright: pago dentro do mês e cadastrado fora aparece na lista
- [ ] 3.2 (até meio dia) Teste Playwright: cadastrado dentro do mês e pago fora não aparece na lista
- [ ] 3.3 (até meio dia) Teste Playwright: pago no último dia do mês aparece na lista
- [ ] 3.4 (até meio dia) Teste Playwright: lançamento de outro usuário não aparece na lista
