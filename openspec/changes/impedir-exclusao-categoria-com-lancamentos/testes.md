# Matriz cenário → teste

Mudança `impedir-exclusao-categoria-com-lancamentos`. Matriz do D9 em 21/12/2026, com 104 testes passando (80 de unidade e 24 de contrato); ao fim do D10, são 138 (`estudo/d10/teste-final-build-test.txt`). Cobre os 15 requisitos e os 51 cenários de `specs/categorias/exclusao-de-categoria/spec.md`. Atualizada em 22/12/2026 (D10) com a execução do Playwright (24 de 24, `estudo/d10/e2e-7.10-resultado.txt`) e os roteiros 8.1 a 8.5 (`estudo/d10/`). Revisada em 22/12/2026: nível I acrescentado aos cenários 26 a 35, 49 e 50.

**Níveis:** U = unidade (xUnit, sem banco), C = contrato da API, I = interface (Playwright), M = roteiro manual no Docker.

**Situação:**
- **Coberto:** há teste automatizado que verifica o cenário.
- **Parcial:** há teste, mas só da tela, com o handler simulado; falta provar o texto de ponta a ponta no navegador (Playwright).
- **Lacuna:** nenhum teste automatizado.

**Siglas dos arquivos de teste** (todos em `ClaudeStore.Tests/`):
- `E` = `DeleteCategoryEndpointTests`
- `P` = `ListCategoriesPageOnDeleteAsyncTests`
- `B` = `ListCategoriesPageOnDeleteButtonClickedAsyncTests`
- `W` = `WebCategoryHandlerDeleteAsyncTests`
- `F` = `FailureLogTests`
- `M` = `EmailMaskTests`
- `H` = `CategoryHandlerDeleteAsyncBancoInalcancavelTests`

**Planejado:** números do `tasks.md` (7.x = Playwright, 8.x = roteiro manual) ou "contrato D9" (testes novos do D9, ainda sem tarefa própria). As tarefas 7.x e 8.x citadas na coluna já foram executadas (22/12/2026). Os testes de nível I ficam em `ClaudeStore.E2E/` e são citados pelo nome da classe.

| # | Requisito → cenário | Teste existente (nível) | Situação | Planejado |
|---|---|---|---|---|
| 1 | Bloqueio → 1 lançamento antigo recebe bloqueio | `DeleteCategoryContratoTests` `Delete_CategoriaComUmLancamentoAntigo_Retorna409EMantemCategoria` (C) | Coberto | 7.4, 8.1 |
| 2 | Bloqueio → lançamento sem data de pagamento | `DeleteCategoryContratoTests` `Delete_CategoriaComSaqueSemDataDePagamento_Retorna409EMantemCategoria` (C) | Coberto | 8.1 |
| 3 | Bloqueio → depósito com recebimento futuro | `DeleteCategoryContratoTests` `Delete_CategoriaComDepositoDeRecebimentoFuturo_Retorna409EMantemCategoria` (C) | Coberto | 8.1 |
| 4 | Bloqueio → categoria que perdeu o único lançamento | `DeleteCategoryContratoTests` `Delete_CategoriaQuePerdeuOUnicoLancamento_Retorna200EExclui` (C) | Coberto | 7.5, 8.1 |
| 5 | Sem lançamentos → categoria vazia é excluída | `E` repassa o 200 do handler simulado (U); `DeleteCategoryContratoTests` `Delete_CategoriaVazia_Retorna200ESaiDaListaDoDono` (C) | Coberto | 7.5, 8.2 |
| 6 | Sem lançamentos → categoria esvaziada | `DeleteCategoryContratoTests` `Delete_CategoriaEsvaziada_Retorna200EExclui` (C) | Coberto | 7.5, 8.2 |
| 7 | Mensagem de bloqueio → informa a mensagem | `P` `Codigo409_MostraMensagemDeBloqueio...` (U); `BloqueioDaExclusaoTests` "Bloqueio informa a mensagem de bloqueio" (I), aprovado em `estudo/d10/e2e-7.10-resultado.txt` | Coberto | contrato D9, 7.4 |
| 8 | Mensagem de bloqueio → não mostra a genérica | `P` `Codigo409_...` (U); `BloqueioDaExclusaoTests` "Bloqueio não mostra a mensagem genérica de falha" (I), aprovado em `estudo/d10/e2e-7.10-resultado.txt` | Coberto | 7.4 |
| 9 | Mensagem de bloqueio → exclusão concluída não mostra a de bloqueio | `P` `Codigo200_RemoveDaLista...` (U); `ExclusaoConcluidaTests` "Exclusão concluída não mostra a mensagem de bloqueio" (I), aprovado em `estudo/d10/e2e-7.10-resultado.txt` | Coberto | 7.5 |
| 10 | Preservação → exclusão não afeta outra categoria | `DeleteCategoryContratoTests` `Delete_CategoriaVaziaComOutraCategoriaComLancamentos_MantemOsLancamentosDaOutra` (C) | Coberto | 8.2 |
| 11 | Preservação → bloqueio preserva os lançamentos | `DeleteCategoryContratoTests` `Delete_CategoriaComTresLancamentos_PreservaLancamentosComOsMesmosValores` (C) | Coberto | 8.1 |
| 12 | Preservação → lançamento registrado durante a exclusão | `DeleteCategoryContratoTests` `Delete_ViolacaoDeChaveEstrangeiraNaExclusao_Retorna409SemRegistroDeFalha` (C, só o ramo de segurança; o `23503` é simulado). Corrida real no roteiro (M) `estudo/d10/roteiro-8.4-resultado.md`, sem falhas. **Acréscimo (22/12/2026, D10):** acrescentados `AppDbContextModeloTests` `Modelo_ChaveEstrangeiraDoLancamentoParaCategoria_UsaRestrict` (contra a volta a `Cascade`) e `ForeignKeyViolationTests` `IsForeignKeyViolation_InnerExceptionComSqlState23001_RetornaVerdadeiro` (PostgreSQL 18) | Parcial | 8.4 (a corrida real só o PostgreSQL reproduz) |
| 13 | Dono → exclui a própria categoria vazia | `E` `UsuarioComName_PreencheUserIdComIdentityName` (U); `DeleteCategoryContratoTests` `Delete_DonoComCategoriaVazia_ExcluiACategoria` (C) | Coberto | 8.3 |
| 14 | Dono → outro usuário, categoria com lançamentos | `DeleteCategoryContratoTests` `Delete_OutroUsuarioComCategoriaComLancamentos_Retorna400NaoEncontradaEMantemTudo` (C) | Coberto | 8.3 |
| 15 | Dono → outro usuário, categoria vazia | `DeleteCategoryContratoTests` `Delete_OutroUsuarioComCategoriaVazia_Retorna400NaoEncontradaEMantemCategoria` (C) | Coberto | 8.3 |
| 16 | Resposta idêntica → inexistente e de outro usuário | `E` `CategoriaInexistenteEDeOutroUsuario_RespondemIgual` (U, handler simulado); `DeleteCategoryContratoTests` `Delete_InexistenteEDeOutroUsuarioVazia_RespondemIgual` (C) | Coberto | 8.3 |
| 17 | Resposta idêntica → lançamentos de outro usuário não mudam a resposta | `DeleteCategoryContratoTests` `Delete_InexistenteEDeOutroUsuarioComLancamentos_RespondemIgualSemBloqueio` (C) | Coberto | 8.3 |
| 18 | Autenticação → pedido sem autenticação é recusado | `DeleteCategoryContratoTests` `Delete_SemAutenticacaoComCategoriaComLancamentos_RecusaEMantemTudo` (C) | Coberto | 8.3 |
| 19 | Autenticação → categoria vazia sem autenticação | `DeleteCategoryContratoTests` `Delete_SemAutenticacaoComCategoriaVazia_RecusaEMantemCategoria` (C) | Coberto | 8.3 |
| 20 | Autenticação → categoria inexistente sem autenticação | `DeleteCategoryContratoTests` `Delete_SemAutenticacaoComCategoriaInexistente_RecusaSemExcluirNada` (C) | Coberto | 8.3 |
| 21 | Autenticação → pedido do dono autenticado não é recusado | `DeleteCategoryContratoTests` `Delete_DonoAutenticadoComCategoriaVazia_NaoRecusaEExclui` (C) | Coberto | 8.3 |
| 22 | Status → exclusão concluída devolve 200 | `E` `HandlerComSucesso_Retorna200...` (U); `DeleteCategoryContratoTests` `Delete_CategoriaVazia_Retorna200ComACategoriaExcluida` (C) | Coberto | — |
| 23 | Status → bloqueio devolve 409 | `E` `HandlerComBloqueio_Retorna409...` (U); `DeleteCategoryContratoTests` `Delete_CategoriaComLancamentos_Retorna409ENao400` (C) | Coberto | — |
| 24 | Status → não encontrada devolve 400 | `E` `HandlerComCategoriaNaoEncontrada_Retorna400...` (U); `DeleteCategoryContratoTests` `Delete_CategoriaInexistente_Retorna400NaoEncontrada` (C) | Coberto | — |
| 25 | Status → falha inesperada devolve 500 | `E` `HandlerComFalhaOuCodigoInesperado_Retorna500...` (U), `H` (U) | Coberto | contrato D9 |
| 26 | Anúncio → exclusão concluída é anunciada | `P` `Codigo200_RemoveDaListaEAnunciaExcluida` (U); `ExclusaoConcluidaTests` "Exclusão concluída é anunciada" (I), aprovado em `estudo/d10/e2e-7.10-resultado.txt` | Coberto | 7.5 |
| 27 | Anúncio → bloqueio não é anunciado | `P` `Codigo409_...SemAnunciarExclusao` (U); `BloqueioDaExclusaoTests` "Bloqueio não é anunciado como exclusão" (I), aprovado em `estudo/d10/e2e-7.10-resultado.txt` | Coberto | 7.4 |
| 28 | Anúncio → não encontrada não é anunciada | `P` `Codigo400_...SemAnunciarExclusao` (U); `DuasAbasTests` "Categoria não encontrada não é anunciada como exclusão" (I), aprovado em `estudo/d10/e2e-7.10-resultado.txt` | Coberto | 7.6 |
| 29 | Anúncio → falha inesperada não é anunciada | `P` `Codigo500OuInesperado_...` (U); `ContainersParadosTests` "Falha inesperada não é anunciada como exclusão" (I), aprovado em `estudo/d10/e2e-7.10-resultado.txt` | Coberto | 7.9a |
| 30 | Anúncio → falha de comunicação não é anunciada | `P` `HandlerLancaExcecao_...` (U); `FalhaDeComunicacaoNoNavegadorTests` "Falha de comunicação não é anunciada como exclusão" (I), aprovado em `estudo/d10/e2e-7.10-resultado.txt` | Coberto | 7.9b |
| 31 | Genérica na falha inesperada → só a genérica | `P` `Codigo500OuInesperado_MostraMensagemGenerica...` (U); `ContainersParadosTests` "Falha inesperada mostra somente a mensagem genérica" (I), aprovado em `estudo/d10/e2e-7.10-resultado.txt` | Coberto | 7.9a |
| 32 | Genérica na falha inesperada → concluída não mostra a genérica | `P` `Codigo200_...` (U); `ExclusaoConcluidaTests` "Exclusão concluída não mostra a mensagem genérica" (I), aprovado em `estudo/d10/e2e-7.10-resultado.txt` | Coberto | 7.5 |
| 33 | Genérica na comunicação → servidor indisponível | `W` `FalhaDeComunicacao_Propaga...`, `TempoEsgotado_...`; `P` `HandlerLancaExcecao_...` (U); `ContainersParadosTests` "Servidor indisponível mostra a mensagem genérica" (I), aprovado em `estudo/d10/e2e-7.10-resultado.txt` | Coberto | 7.9a |
| 34 | Genérica na comunicação → sem conexão | `W` `FalhaDeComunicacao_...`; `P` `HandlerLancaExcecao_...` (U); `FalhaDeComunicacaoNoNavegadorTests` "Sem conexão mostra a mensagem genérica" (I), aprovado em `estudo/d10/e2e-7.10-resultado.txt` | Coberto | 7.9b |
| 35 | Genérica na comunicação → sessão expirada | `W` `SessaoExpirada404SemCorpo_LancaHttpRequestException` (U); `FalhaDeComunicacaoNoNavegadorTests` "Sessão expirada mostra a mensagem genérica" (I), aprovado em `estudo/d10/e2e-7.10-resultado.txt` | Coberto | 7.9b |
| 36 | Genérica na comunicação → pedido processado não é falha | `W` `Status409400Ou500_DevolveCode...` (U); `DuasAbasTests` "Pedido processado pelo servidor não é tratado como falha de comunicação" (I), aprovado em `estudo/d10/e2e-7.10-resultado.txt` | Coberto | 7.6 |
| 37 | Sem detalhe técnico → falha inesperada sem detalhe | `H` (texto fixo, `Errors` e `Data` nulos); `E` `RespostaDeFalha_RepassaSemAcrescentarDetalheTecnico` (U); `DeleteCategoryContratoTests` `Delete_BancoRecusaConexao_Retorna500SemDetalheTecnico` (C) | Coberto | 8.5 |
| 38 | Sem detalhe técnico → bloqueio traz só a mensagem de bloqueio | `DeleteCategoryContratoTests` `Delete_CategoriaComLancamentos_CorpoTrazSomenteAMensagemDeBloqueio` (C) | Coberto | — |
| 39 | Registro de falha → falha inesperada é registrada | `H` (`Write` uma vez), `F` `Write_FalhaInesperada_...` (U) | Coberto | 8.5 |
| 40 | Registro de falha → horário local registrado em UTC | `F` `Write_RelogioComHorarioLocalDeBrasilia_...` (U) | Coberto | — |
| 41 | Registro de falha → bloqueio não gera registro | `DeleteCategoryContratoTests` `Delete_CategoriaComLancamentos_NaoGeraRegistroDeFalha` (C) | Coberto | 8.1 |
| 42 | Registro de falha → falha de comunicação não exige registro | nenhum (o servidor nem recebe o pedido) | Lacuna | sem teste nem passo manual; por construção (5.2c), `estudo/d10/roteiro-8.6-interface.md` |
| 43 | Sem dados pessoais → identifica o usuário pelo número interno | `F` `Write_UsuarioComEmail_...`; `E` `ClaimNameIdentifier_PreencheUserNumericId` (U) | Coberto | 8.5 |
| 44 | Sem dados pessoais → sem valores de lançamentos | `F` `Write_QualquerFalha_TemSomenteOsCamposProprios...` (U) | Coberto | — |
| 45 | Sem dados pessoais → texto com nome e valor é mantido | `F` `Write_ErroComNomeEValor_...`; `M` `TextoComNomeEValor_...` (U) | Coberto | — |
| 46 | Sem dados pessoais → e-mail vira "***" | `F` `ErroComUmEmail_...`; `M` `TextoComUmEmail_...` (U) | Coberto | — |
| 47 | Sem dados pessoais → cada e-mail é substituído | `F` `ErroComVariosEmails_...`; `M` `TextoComVariosEmails_...` (U) | Coberto | — |
| 48 | Sem dados pessoais → erro sem e-mail fica inalterado | `F` `ErroSemEmail_...`; `M` `TextoSemEmail_...` (U) | Coberto | — |
| 49 | Pedido repetido → confirmação repetida durante a exclusão | `B` `ConfirmacaoRepetidaDuranteAExclusao_ChamaHandlerUmaVez`, `ExclusaoEmAndamento_BotaoFicaDesabilitadoAteTerminar` (U); `PedidoRepetidoTests` "Confirmação repetida durante a exclusão" (I), aprovado em `estudo/d10/e2e-7.10-resultado.txt` | Coberto | 7.7 |
| 50 | Pedido repetido → novo pedido depois que o anterior terminou | `B` `NovoPedidoDepoisQueOAnteriorTerminou_...` (U); `PedidoRepetidoTests` "Novo pedido depois que o anterior terminou" (I), aprovado em `estudo/d10/e2e-7.10-resultado.txt` | Coberto | 7.7 |
| 51 | Sem lançamentos → categoria excluída por outro pedido durante a exclusão (acrescentado em 22/12/2026, D10, decisão do PO; numerado ao fim para não mudar os demais) | `DeleteCategoryContratoTests` `Delete_CategoriaExcluidaPorPedidoSimultaneo_Retorna400NaoEncontradaSemRegistroDeFalha` (C; a concorrência é simulada por interceptador) | Coberto | revisão independente (R1) |

## Totais

| Situação | Cenários |
|---|---|
| Coberto | 49 |
| Parcial | 1 |
| Lacuna | 1 |
| **Total** | **51** |

## O que a matriz mostra

1. **As lacunas do D8 foram fechadas pelos testes de contrato** (24 testes em `ClaudeStore.Tests/Contrato/`, API em memória com autenticação real do Identity). Passaram de 18 lacunas e 8 parciais para 1 lacuna e 5 parciais (D9). No D10, ficou 1 lacuna e 1 parcial.
2. **7, 8, 9 e 36 passaram a cobertos no D10:** são de tela e, além do teste de unidade, o Playwright (7.4 a 7.6) provou o texto no navegador (`estudo/d10/e2e-7.10-resultado.txt`).
3. **O 12 (corrida) continua parcial:** o teste automatizado cobre só o ramo de segurança, com o `23503` simulado por interceptador. A corrida real, que só o PostgreSQL reproduz, foi executada no roteiro 8.4 (corrida forçada com 409 e 30 repetições: 16 bloqueios, 14 exclusões, 0 finais não aceitos). Pela legenda, roteiro manual não conta como teste automatizado. Em 22/12/2026 (D10) foram acrescentados o teste da FK `Restrict` e o do reconhecimento do `23001`; nenhum dos dois executa a corrida, então a situação segue Parcial.
4. **O cenário 42 não tem teste** porque, quando a falha é de comunicação, o servidor nem recebe o pedido. Fica como justificativa, sem teste: o `IFailureLog` só é chamado no `catch` geral do handler da API (`estudo/d10/roteiro-8.6-interface.md`).
5. **No cenário 37, a recusa do banco é simulada** (interceptador de teste). A prova com o banco parado de verdade foi feita no roteiro 8.5 (500 sem detalhe técnico, `estudo/d10/roteiro-8.5-resultado.md`).
6. **Não há requisito de desempenho** nesta mudança, então não há teste de carga (k6).
7. **Testes sem cenário próprio** (testes de caracterização do D8): `ResponseTests` e `ForeignKeyViolationTests`, que protegem o `Response<T>` (apoio ao requisito "Anúncio de exclusão somente quando ela ocorreu", cenários 26 a 30) e a detecção do `23503` e, com o teste acrescentado no D10, do `23001` (apoio ao cenário 12). Corrigido em 22/12/2026: antes citava os cenários 11 e 25. O `DateTimeExtensionsTests` é do código legado e não tem relação com esta mudança.
