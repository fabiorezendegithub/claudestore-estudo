// Sem paralelismo do xUnit: os testes rodam um de cada vez.
// Motivo: a etapa B (tarefas 7.8 e 7.9a) traz testes de falha que param contêineres do Docker
// (banco parado com a API no ar; API parada) e mexem no estado compartilhado da aplicação.
// Rodando em paralelo, um teste de falha derrubaria os testes vizinhos.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
