using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ClaudeStore.Api.Data;
using ClaudeStore.Core.Enums;
using ClaudeStore.Core.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace ClaudeStore.Tests.Contrato;

// Testes de contrato do DELETE v1/categories/{id} (D9): API em memória, autenticação real do Identity
// (cadastro e login por cookie) e banco InMemory, uma fábrica (e um banco) por teste.
// Os números entre parênteses são as linhas da matriz em openspec/changes/archive/2026-12-22-impedir-exclusao-categoria-com-lancamentos/testes.md.
// O corpo é lido com JsonDocument, não como Response<Category?>: o Code só tem getter e voltaria sempre 200.
public sealed class DeleteCategoryContratoTests : IDisposable
{
    private const string MensagemExcluida = "Categoria removida com sucesso";
    private const string MensagemNaoEncontrada = "Categoria não encontrada";
    private const string MensagemFalhaInesperada = "Não foi possível remover a categoria";
    private const string TrechoDaMensagemDeBloqueio = "Não é possível excluir a categoria";

    // Faz o papel da categoria 999 do spec: cada teste tem banco próprio, então esse id não existe.
    private const long IdInexistente = long.MaxValue;

    private readonly ApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private sealed record Lancamento(decimal Valor, ETransactionType Tipo = ETransactionType.Withdraw, DateTime? Data = null);

    private static string MensagemDeBloqueio(string nome, int quantidade)
        => quantidade == 1
            ? $"Não é possível excluir a categoria {nome}: ela possui 1 lançamento. Exclua ou mova o lançamento antes."
            : $"Não é possível excluir a categoria {nome}: ela possui {quantidade} lançamentos. Exclua ou mova os lançamentos antes.";

    private static string MensagemDeBloqueioSemNumero(string nome)
        => $"Não é possível excluir a categoria {nome}: ela possui lançamentos. Exclua ou mova os lançamentos antes.";

    #region Bloqueio

    [Fact]
    public async Task Delete_CategoriaComUmLancamentoAntigo_Retorna409EMantemCategoria()
    {
        // Cenário: Categoria com exatamente um lançamento antigo recebe bloqueio (1)
        var (cliente, email) = await EntrarComoNovoUsuarioAsync(_factory, "usuario-a");
        var id = await SemearCategoriaAsync(_factory, email, "Salário",
            new Lancamento(3000m, ETransactionType.Deposit, new DateTime(2023, 3, 15, 0, 0, 0, DateTimeKind.Utc)));

        var resposta = await ExcluirAsync(cliente, id);

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        AssertCorpoSemDados((await LerCorpoAsync(resposta)).Json, 409, MensagemDeBloqueio("Salário", 1));
        Assert.Contains("Salário", await ListarTitulosDasCategoriasAsync(_factory, email));
    }

    [Fact]
    public async Task Delete_CategoriaComSaqueSemDataDePagamento_Retorna409EMantemCategoria()
    {
        // Cenário: Lançamento sem data de pagamento também bloqueia (2)
        var (cliente, email) = await EntrarComoNovoUsuarioAsync(_factory, "usuario-a");
        var id = await SemearCategoriaAsync(_factory, email, "Lazer",
            new Lancamento(80m, ETransactionType.Withdraw, null));

        var resposta = await ExcluirAsync(cliente, id);

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        AssertCorpoSemDados((await LerCorpoAsync(resposta)).Json, 409, MensagemDeBloqueio("Lazer", 1));
        Assert.NotNull(await BuscarCategoriaAsync(_factory, id));
    }

    [Fact]
    public async Task Delete_CategoriaComDepositoDeRecebimentoFuturo_Retorna409EMantemCategoria()
    {
        // Cenário: Depósito com recebimento futuro também bloqueia (3)
        // O handler não usa a data de hoje; o lançamento só precisa existir com data futura.
        var (cliente, email) = await EntrarComoNovoUsuarioAsync(_factory, "usuario-a");
        var id = await SemearCategoriaAsync(_factory, email, "Freelance",
            new Lancamento(1500m, ETransactionType.Deposit, new DateTime(2027, 1, 10, 0, 0, 0, DateTimeKind.Utc)));

        var resposta = await ExcluirAsync(cliente, id);

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        AssertCorpoSemDados((await LerCorpoAsync(resposta)).Json, 409, MensagemDeBloqueio("Freelance", 1));
        Assert.NotNull(await BuscarCategoriaAsync(_factory, id));
    }

    [Fact]
    public async Task Delete_CategoriaQuePerdeuOUnicoLancamento_Retorna200EExclui()
    {
        // Cenário: Categoria que perdeu o único lançamento não recebe bloqueio (4)
        var (cliente, email) = await EntrarComoNovoUsuarioAsync(_factory, "usuario-a");
        var viagem = await SemearCategoriaAsync(_factory, email, "Viagem", new Lancamento(400m));
        var lazer = await SemearCategoriaAsync(_factory, email, "Lazer");
        // Pré-condição montada direto no banco: o lançamento é movido de "Viagem" para "Lazer".
        await MoverLancamentosAsync(_factory, viagem, lazer);

        var resposta = await ExcluirAsync(cliente, viagem);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Null(await BuscarCategoriaAsync(_factory, viagem));
        Assert.Single(await BuscarLancamentosAsync(_factory, lazer));
    }

    #endregion

    #region Quantidade na mensagem de bloqueio

    [Fact]
    public async Task Delete_CategoriaComLancamentoDeOutroUsuario_ContaSoOsLancamentosDoDono()
    {
        // Filtro por dono da checagem prévia: o lançamento de outro usuário é gravado direto no banco.
        var (cliente, email) = await EntrarComoNovoUsuarioAsync(_factory, "usuario-a");
        var id = await SemearCategoriaAsync(_factory, email, "Mercado",
            new Lancamento(50m), new Lancamento(120m), new Lancamento(35.90m));
        await RegistrarLancamentoAsync(_factory, id, NovoEmail("usuaria-b"), 10m);

        var resposta = await ExcluirAsync(cliente, id);

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        AssertCorpoSemDados((await LerCorpoAsync(resposta)).Json, 409, MensagemDeBloqueio("Mercado", 3));
    }

    [Fact]
    public async Task Delete_CategoriaComDoisLancamentos_InformaAQuantidadeNoPlural()
    {
        // Cenário: Dois lançamentos são informados no plural
        var (cliente, email) = await EntrarComoNovoUsuarioAsync(_factory, "usuario-a");
        var id = await SemearCategoriaAsync(_factory, email, "Lazer", new Lancamento(80m), new Lancamento(45m));

        var resposta = await ExcluirAsync(cliente, id);

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        AssertCorpoSemDados((await LerCorpoAsync(resposta)).Json, 409, MensagemDeBloqueio("Lazer", 2));
    }

    [Fact]
    public async Task Delete_OutraCategoriaEOutroUsuarioComLancamentos_NaoEntramNaQuantidade()
    {
        // Cenário: Quantidade não inclui lançamentos de outra categoria nem de outro usuário
        var (cliente, emailA) = await EntrarComoNovoUsuarioAsync(_factory, "usuario-a");
        var emailB = NovoEmail("usuaria-b");
        var id = await SemearCategoriaAsync(_factory, emailA, "Mercado",
            new Lancamento(50m), new Lancamento(120m), new Lancamento(35.90m));
        await SemearCategoriaAsync(_factory, emailA, "Lazer", new Lancamento(80m), new Lancamento(45m));
        await SemearCategoriaAsync(_factory, emailB, "Mercado",
            new Lancamento(1m), new Lancamento(2m), new Lancamento(3m), new Lancamento(4m), new Lancamento(5m));

        var resposta = await ExcluirAsync(cliente, id);

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        AssertCorpoSemDados((await LerCorpoAsync(resposta)).Json, 409, MensagemDeBloqueio("Mercado", 3));
    }

    [Fact]
    public async Task Delete_NovoPedidoDepoisDeMaisUmLancamento_InformaAQuantidadeAtualizada()
    {
        // Cenário: Novo pedido informa a quantidade atualizada
        var (cliente, email) = await EntrarComoNovoUsuarioAsync(_factory, "usuario-a");
        var id = await SemearCategoriaAsync(_factory, email, "Mercado",
            new Lancamento(50m), new Lancamento(120m), new Lancamento(35.90m));

        var primeira = await ExcluirAsync(cliente, id);
        await RegistrarLancamentoAsync(_factory, id, email, 15m);
        var segunda = await ExcluirAsync(cliente, id);

        AssertCorpoSemDados((await LerCorpoAsync(primeira)).Json, 409, MensagemDeBloqueio("Mercado", 3));
        AssertCorpoSemDados((await LerCorpoAsync(segunda)).Json, 409, MensagemDeBloqueio("Mercado", 4));
    }

    [Fact]
    public async Task Delete_QuantidadeConfirmada_NaoUsaAMensagemSemNumero()
    {
        // Cenário: Quantidade confirmada não usa a mensagem sem número
        var (cliente, email) = await EntrarComoNovoUsuarioAsync(_factory, "usuario-a");
        var id = await SemearCategoriaAsync(_factory, email, "Mercado",
            new Lancamento(50m), new Lancamento(120m), new Lancamento(35.90m));

        var resposta = await ExcluirAsync(cliente, id);

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        var mensagem = (await LerCorpoAsync(resposta)).Json.GetProperty("message").GetString();
        Assert.NotEqual(MensagemDeBloqueioSemNumero("Mercado"), mensagem);
        Assert.Contains("ela possui 3 lançamentos", mensagem);
    }

    #endregion

    #region Exclusão sem lançamentos

    [Fact]
    public async Task Delete_CategoriaVazia_Retorna200ESaiDaListaDoDono()
    {
        // Cenário: Categoria vazia é excluída (5)
        var (cliente, email) = await EntrarComoNovoUsuarioAsync(_factory, "usuario-a");
        var id = await SemearCategoriaAsync(_factory, email, "Teste");

        var resposta = await ExcluirAsync(cliente, id);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.DoesNotContain("Teste", await ListarTitulosDasCategoriasAsync(_factory, email));
    }

    [Fact]
    public async Task Delete_CategoriaEsvaziada_Retorna200EExclui()
    {
        // Cenário: Categoria esvaziada passa a poder ser excluída (6)
        var (cliente, email) = await EntrarComoNovoUsuarioAsync(_factory, "usuario-a");
        var id = await SemearCategoriaAsync(_factory, email, "Mercado",
            new Lancamento(50m), new Lancamento(120m), new Lancamento(35.90m));
        // Pré-condição montada direto no banco: os 3 lançamentos de "Mercado" são excluídos.
        await ExcluirLancamentosAsync(_factory, id);

        var resposta = await ExcluirAsync(cliente, id);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.DoesNotContain(TrechoDaMensagemDeBloqueio, (await LerCorpoAsync(resposta)).Texto);
        Assert.Null(await BuscarCategoriaAsync(_factory, id));
    }

    #endregion

    #region Preservação dos lançamentos

    [Fact]
    public async Task Delete_CategoriaVaziaComOutraCategoriaComLancamentos_MantemOsLancamentosDaOutra()
    {
        // Cenário: Exclusão concluída não afeta lançamentos de outra categoria (10)
        var (cliente, email) = await EntrarComoNovoUsuarioAsync(_factory, "usuario-a");
        var teste = await SemearCategoriaAsync(_factory, email, "Teste");
        var mercado = await SemearCategoriaAsync(_factory, email, "Mercado", new Lancamento(50m), new Lancamento(120m));

        var resposta = await ExcluirAsync(cliente, teste);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Null(await BuscarCategoriaAsync(_factory, teste));
        Assert.Equal(2, (await BuscarLancamentosAsync(_factory, mercado)).Count);
    }

    [Fact]
    public async Task Delete_CategoriaComTresLancamentos_PreservaLancamentosComOsMesmosValores()
    {
        // Cenário: Bloqueio preserva os lançamentos (11)
        var (cliente, email) = await EntrarComoNovoUsuarioAsync(_factory, "usuario-a");
        var id = await SemearCategoriaAsync(_factory, email, "Mercado",
            new Lancamento(50m), new Lancamento(120m), new Lancamento(35.90m));

        var resposta = await ExcluirAsync(cliente, id);

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        var lancamentos = await BuscarLancamentosAsync(_factory, id);
        Assert.Equal(new[] { 35.90m, 50m, 120m }, lancamentos.Select(l => l.Amount).ToArray());
        Assert.All(lancamentos, l => Assert.Equal(id, l.CategoryId));
    }

    #endregion

    #region Somente o dono exclui

    [Fact]
    public async Task Delete_DonoComCategoriaVazia_ExcluiACategoria()
    {
        // Cenário: Dono exclui a própria categoria vazia (13)
        var (cliente, email) = await EntrarComoNovoUsuarioAsync(_factory, "usuario-a");
        var id = await SemearCategoriaAsync(_factory, email, "Teste");

        var resposta = await ExcluirAsync(cliente, id);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal(MensagemExcluida, (await LerCorpoAsync(resposta)).Json.GetProperty("message").GetString());
        Assert.Null(await BuscarCategoriaAsync(_factory, id));
    }

    [Fact]
    public async Task Delete_OutroUsuarioComCategoriaComLancamentos_Retorna400NaoEncontradaEMantemTudo()
    {
        // Cenário: Outro usuário tenta excluir categoria com lançamentos (14)
        var (_, emailA) = await EntrarComoNovoUsuarioAsync(_factory, "usuario-a");
        var (clienteB, _) = await EntrarComoNovoUsuarioAsync(_factory, "usuaria-b");
        var id = await SemearCategoriaAsync(_factory, emailA, "Mercado",
            new Lancamento(50m), new Lancamento(120m), new Lancamento(35.90m));

        var resposta = await ExcluirAsync(clienteB, id);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        var corpo = await LerCorpoAsync(resposta);
        AssertCorpoSemDados(corpo.Json, 400, MensagemNaoEncontrada);
        Assert.DoesNotContain(TrechoDaMensagemDeBloqueio, corpo.Texto);
        Assert.NotNull(await BuscarCategoriaAsync(_factory, id));
        Assert.Equal(3, (await BuscarLancamentosAsync(_factory, id)).Count);
    }

    [Fact]
    public async Task Delete_OutroUsuarioComCategoriaVazia_Retorna400NaoEncontradaEMantemCategoria()
    {
        // Cenário: Outro usuário tenta excluir categoria vazia (15)
        var (_, emailA) = await EntrarComoNovoUsuarioAsync(_factory, "usuario-a");
        var (clienteB, _) = await EntrarComoNovoUsuarioAsync(_factory, "usuaria-b");
        var id = await SemearCategoriaAsync(_factory, emailA, "Teste");

        var resposta = await ExcluirAsync(clienteB, id);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        AssertCorpoSemDados((await LerCorpoAsync(resposta)).Json, 400, MensagemNaoEncontrada);
        Assert.NotNull(await BuscarCategoriaAsync(_factory, id));
    }

    #endregion

    #region Resposta idêntica

    [Fact]
    public async Task Delete_InexistenteEDeOutroUsuarioVazia_RespondemIgual()
    {
        // Cenário: Respostas idênticas para categoria inexistente e categoria de outro usuário (16)
        var (_, emailA) = await EntrarComoNovoUsuarioAsync(_factory, "usuario-a");
        var (clienteB, _) = await EntrarComoNovoUsuarioAsync(_factory, "usuaria-b");
        var deA = await SemearCategoriaAsync(_factory, emailA, "Teste");

        var inexistente = await ExcluirAsync(clienteB, IdInexistente);
        var deOutro = await ExcluirAsync(clienteB, deA);

        await AssertRespostasIdenticasDeNaoEncontradaAsync(inexistente, deOutro);
    }

    [Fact]
    public async Task Delete_InexistenteEDeOutroUsuarioComLancamentos_RespondemIgualSemBloqueio()
    {
        // Cenário: Lançamentos da categoria de outro usuário não mudam a resposta (17)
        var (_, emailA) = await EntrarComoNovoUsuarioAsync(_factory, "usuario-a");
        var (clienteB, _) = await EntrarComoNovoUsuarioAsync(_factory, "usuaria-b");
        var deA = await SemearCategoriaAsync(_factory, emailA, "Mercado",
            new Lancamento(50m), new Lancamento(120m), new Lancamento(35.90m));

        var inexistente = await ExcluirAsync(clienteB, IdInexistente);
        var deOutro = await ExcluirAsync(clienteB, deA);

        var (textoInexistente, textoDeOutro) = await AssertRespostasIdenticasDeNaoEncontradaAsync(inexistente, deOutro);
        Assert.DoesNotContain(TrechoDaMensagemDeBloqueio, textoInexistente);
        Assert.DoesNotContain(TrechoDaMensagemDeBloqueio, textoDeOutro);
    }

    #endregion

    #region Pedido sem autenticação

    [Fact]
    public async Task Delete_SemAutenticacaoComCategoriaComLancamentos_RecusaEMantemTudo()
    {
        // Cenário: Pedido sem autenticação é recusado (18)
        var emailA = NovoEmail("usuario-a");
        var id = await SemearCategoriaAsync(_factory, emailA, "Mercado",
            new Lancamento(50m), new Lancamento(120m), new Lancamento(35.90m));

        var resposta = await ExcluirAsync(CriarCliente(_factory), id);

        await AssertRecusadoAsync(resposta);
        Assert.NotNull(await BuscarCategoriaAsync(_factory, id));
        var lancamentos = await BuscarLancamentosAsync(_factory, id);
        Assert.Equal(new[] { 35.90m, 50m, 120m }, lancamentos.Select(l => l.Amount).ToArray());
    }

    [Fact]
    public async Task Delete_SemAutenticacaoComCategoriaVazia_RecusaEMantemCategoria()
    {
        // Cenário: Pedido sem autenticação de categoria vazia é recusado (19)
        var id = await SemearCategoriaAsync(_factory, NovoEmail("usuario-a"), "Teste");

        var resposta = await ExcluirAsync(CriarCliente(_factory), id);

        await AssertRecusadoAsync(resposta);
        Assert.NotNull(await BuscarCategoriaAsync(_factory, id));
    }

    [Fact]
    public async Task Delete_SemAutenticacaoComCategoriaInexistente_RecusaSemExcluirNada()
    {
        // Cenário: Pedido sem autenticação de categoria inexistente é recusado (20)
        var existente = await SemearCategoriaAsync(_factory, NovoEmail("usuario-a"), "Teste");

        var resposta = await ExcluirAsync(CriarCliente(_factory), IdInexistente);

        await AssertRecusadoAsync(resposta);
        Assert.NotNull(await BuscarCategoriaAsync(_factory, existente));
    }

    [Fact]
    public async Task Delete_DonoAutenticadoComCategoriaVazia_NaoRecusaEExclui()
    {
        // Cenário: Pedido do dono autenticado não é recusado (21)
        var (cliente, email) = await EntrarComoNovoUsuarioAsync(_factory, "usuario-a");
        var id = await SemearCategoriaAsync(_factory, email, "Viagem");

        var resposta = await ExcluirAsync(cliente, id);

        Assert.NotEqual(HttpStatusCode.Redirect, resposta.StatusCode);
        Assert.NotEqual(HttpStatusCode.Unauthorized, resposta.StatusCode);
        Assert.Null(await BuscarCategoriaAsync(_factory, id));
    }

    #endregion

    #region Status da resposta

    [Fact]
    public async Task Delete_CategoriaVazia_Retorna200ComACategoriaExcluida()
    {
        // Cenário: Exclusão concluída devolve 200 (22)
        var (cliente, email) = await EntrarComoNovoUsuarioAsync(_factory, "usuario-a");
        var id = await SemearCategoriaAsync(_factory, email, "Teste");

        var resposta = await ExcluirAsync(cliente, id);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var corpo = (await LerCorpoAsync(resposta)).Json;
        Assert.Equal(200, corpo.GetProperty("code").GetInt32());
        Assert.Equal(MensagemExcluida, corpo.GetProperty("message").GetString());
        Assert.Equal(id, corpo.GetProperty("data").GetProperty("id").GetInt64());
    }

    [Fact]
    public async Task Delete_CategoriaComLancamentos_Retorna409ENao400()
    {
        // Cenário: Bloqueio devolve 409 (23)
        var (cliente, email) = await EntrarComoNovoUsuarioAsync(_factory, "usuario-a");
        var id = await SemearCategoriaAsync(_factory, email, "Mercado",
            new Lancamento(50m), new Lancamento(120m), new Lancamento(35.90m));

        var resposta = await ExcluirAsync(cliente, id);

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        Assert.Equal(409, (await LerCorpoAsync(resposta)).Json.GetProperty("code").GetInt32());
    }

    [Fact]
    public async Task Delete_CategoriaInexistente_Retorna400NaoEncontrada()
    {
        // Cenário: Categoria não encontrada devolve 400 (24)
        var (cliente, _) = await EntrarComoNovoUsuarioAsync(_factory, "usuario-a");

        var resposta = await ExcluirAsync(cliente, IdInexistente);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        AssertCorpoSemDados((await LerCorpoAsync(resposta)).Json, 400, MensagemNaoEncontrada);
    }

    #endregion

    #region Sem detalhe técnico e registro de falha

    [Fact]
    public async Task Delete_BancoRecusaConexao_Retorna500SemDetalheTecnico()
    {
        // Cenário: Falha inesperada sem detalhe técnico na resposta (37)
        // O interceptador lança "Connection refused" no SaveChanges da exclusão; o resto do banco funciona.
        using var factory = new ApiFactory(falharAoExcluirCategoria: true);
        var (cliente, email) = await EntrarComoNovoUsuarioAsync(factory, "usuario-a");
        var id = await SemearCategoriaAsync(factory, email, "Teste");

        var resposta = await ExcluirAsync(cliente, id);

        Assert.Equal(HttpStatusCode.InternalServerError, resposta.StatusCode);
        var corpo = await LerCorpoAsync(resposta);
        AssertCorpoSemDados(corpo.Json, 500, MensagemFalhaInesperada);
        Assert.DoesNotContain(FalhaAoExcluirCategoriaInterceptor.TextoDaFalha, corpo.Texto);
        Assert.DoesNotContain(nameof(InvalidOperationException), corpo.Texto);
        // Confirma que o pedido passou pelo caminho da falha inesperada (o registro em si é coberto pelos testes de unidade).
        Assert.Equal(1, factory.FailureLog.Chamadas);
    }

    [Fact]
    public async Task Delete_CategoriaComLancamentos_CorpoTrazSomenteAMensagemDeBloqueio()
    {
        // Cenário: Bloqueio traz somente a mensagem de bloqueio (38)
        var (cliente, email) = await EntrarComoNovoUsuarioAsync(_factory, "usuario-a");
        var id = await SemearCategoriaAsync(_factory, email, "Mercado",
            new Lancamento(50m), new Lancamento(120m), new Lancamento(35.90m));

        var resposta = await ExcluirAsync(cliente, id);

        // Só os quatro campos de Response<T>, data e errors nulos e a mensagem exata do handler.
        AssertCorpoSemDados((await LerCorpoAsync(resposta)).Json, 409, MensagemDeBloqueio("Mercado", 3));
    }

    [Fact]
    public async Task Delete_CategoriaComLancamentos_NaoGeraRegistroDeFalha()
    {
        // Cenário: Bloqueio não gera registro de falha (41)
        var (cliente, email) = await EntrarComoNovoUsuarioAsync(_factory, "usuario-a");
        var id = await SemearCategoriaAsync(_factory, email, "Mercado",
            new Lancamento(50m), new Lancamento(120m), new Lancamento(35.90m));

        var resposta = await ExcluirAsync(cliente, id);

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        AssertCorpoSemDados((await LerCorpoAsync(resposta)).Json, 409, MensagemDeBloqueio("Mercado", 3));
        Assert.NotNull(await BuscarCategoriaAsync(_factory, id));
        Assert.Equal(0, _factory.FailureLog.Chamadas);
    }

    #endregion

    #region Corrida

    [Fact]
    public async Task Delete_ViolacaoDeChaveEstrangeiraNaExclusao_Retorna409SemRegistroDeFalha()
    {
        // Cenário: Lançamento registrado durante a exclusão não é excluído (12) — apenas o ramo de segurança; a corrida real fica no roteiro 8.4
        // Cenário: Lançamento que sai da categoria antes da contagem — a categoria continua sem lançamentos, então a nova contagem dá 0.
        // A checagem prévia passa (categoria sem lançamentos); o interceptador faz o DELETE falhar com SqlState 23503.
        using var factory = new ApiFactory(violarChaveEstrangeiraAoExcluirCategoria: true);
        var (cliente, email) = await EntrarComoNovoUsuarioAsync(factory, "usuario-a");
        var id = await SemearCategoriaAsync(factory, email, "Teste");

        var resposta = await ExcluirAsync(cliente, id);

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        var corpo = await LerCorpoAsync(resposta);
        AssertCorpoSemDados(corpo.Json, 409, MensagemDeBloqueioSemNumero("Teste"));
        Assert.DoesNotContain("0 lançamentos", corpo.Json.GetProperty("message").GetString());
        Assert.DoesNotContain(ViolacaoDeChaveEstrangeiraAoExcluirCategoriaInterceptor.TextoDoBanco, corpo.Texto);
        Assert.DoesNotContain(nameof(DbUpdateException), corpo.Texto);
        Assert.NotNull(await BuscarCategoriaAsync(factory, id));
        Assert.Equal(0, factory.FailureLog.Chamadas);
    }

    [Fact]
    public async Task Delete_LancamentoRegistradoDuranteAExclusao_InformaUmLancamentoDoDono()
    {
        // Cenário: Lançamento registrado durante a exclusão entra na quantidade
        // O lançamento de outro usuário prova que a nova contagem também filtra pelo dono.
        using var factory = new ApiFactory(violarChaveEstrangeiraAoExcluirCategoria: true);
        var (cliente, email) = await EntrarComoNovoUsuarioAsync(factory, "usuario-a");
        var id = await SemearCategoriaAsync(factory, email, "Teste");
        factory.AntesDaViolacaoDeChaveEstrangeira = async _ =>
        {
            await RegistrarLancamentoAsync(factory, id, email, 20m);
            await RegistrarLancamentoAsync(factory, id, NovoEmail("usuaria-b"), 30m);
        };

        var resposta = await ExcluirAsync(cliente, id);

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        AssertCorpoSemDados((await LerCorpoAsync(resposta)).Json, 409, MensagemDeBloqueio("Teste", 1));
        Assert.NotNull(await BuscarCategoriaAsync(factory, id));
        Assert.Equal(2, (await BuscarLancamentosAsync(factory, id)).Count);
        Assert.Equal(0, factory.FailureLog.Chamadas);
    }

    [Fact]
    public async Task Delete_FalhaAoContarDepoisDoBloqueio_Retorna409SemNumeroESemRegistroDeFalha()
    {
        // Cenário: Falha ao contar depois do bloqueio
        // Há 1 lançamento registrado: se a contagem não falhasse, a mensagem traria "1 lançamento".
        // Depois da checagem prévia, a consulta de lançamentos do contexto do pedido passa a lançar a falha.
        const string textoDaFalha = "Connection refused";
        var lancamentosComFalha = new Mock<DbSet<Transaction>>();
        var consulta = lancamentosComFalha.As<IQueryable<Transaction>>();
        consulta.Setup(q => q.Provider).Throws(new InvalidOperationException(textoDaFalha));

        using var factory = new ApiFactory(violarChaveEstrangeiraAoExcluirCategoria: true);
        var (cliente, email) = await EntrarComoNovoUsuarioAsync(factory, "usuario-a");
        var id = await SemearCategoriaAsync(factory, email, "Teste");
        factory.AntesDaViolacaoDeChaveEstrangeira = async contexto =>
        {
            await RegistrarLancamentoAsync(factory, id, email, 20m);
            ((AppDbContext)contexto).Transactions = lancamentosComFalha.Object;
        };

        var resposta = await ExcluirAsync(cliente, id);

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        var corpo = await LerCorpoAsync(resposta);
        AssertCorpoSemDados(corpo.Json, 409, MensagemDeBloqueioSemNumero("Teste"));
        Assert.DoesNotContain(textoDaFalha, corpo.Texto);
        Assert.DoesNotContain(nameof(InvalidOperationException), corpo.Texto);
        Assert.Equal(0, factory.FailureLog.Chamadas);
        // Confirma que a nova contagem foi tentada e chegou à falha.
        consulta.Verify(q => q.Provider, Times.AtLeastOnce());
    }

    [Fact]
    public async Task Delete_CategoriaExcluidaPorPedidoSimultaneo_Retorna400NaoEncontradaSemRegistroDeFalha()
    {
        // Duas exclusões simultâneas: a busca acha a categoria, mas o DELETE não afeta nenhuma linha (simulado).
        using var factory = new ApiFactory(simularExclusaoConcorrenteDaCategoria: true);
        var (cliente, email) = await EntrarComoNovoUsuarioAsync(factory, "usuario-a");
        var id = await SemearCategoriaAsync(factory, email, "Teste");

        var resposta = await ExcluirAsync(cliente, id);
        var inexistente = await ExcluirAsync(cliente, IdInexistente);

        var (texto, _) = await AssertRespostasIdenticasDeNaoEncontradaAsync(resposta, inexistente);
        Assert.DoesNotContain(ExclusaoConcorrenteDaCategoriaInterceptor.TextoDaFalha, texto);
        Assert.Equal(0, factory.FailureLog.Chamadas);
    }

    #endregion

    #region Apoio: autenticação e pedidos

    private static string NovoEmail(string prefixo) => $"{prefixo}-{Guid.NewGuid():N}@teste.local";

    // Cliente sem redirecionamento automático (para ver o 302 real) e com cookies próprios.
    private static HttpClient CriarCliente(ApiFactory factory)
        => factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

    // Cadastra e faz login de um usuário fictício pelos endpoints do Identity; o cookie fica no cliente.
    private static async Task<(HttpClient Cliente, string Email)> EntrarComoNovoUsuarioAsync(ApiFactory factory, string prefixo)
    {
        var cliente = CriarCliente(factory);
        var email = NovoEmail(prefixo);
        // Senha de teste gerada aqui: maiúscula, minúscula, dígito e símbolo (política padrão do Identity).
        var senha = $"Senha#1{Guid.NewGuid():N}";

        var cadastro = await cliente.PostAsJsonAsync("v1/Identity/register", new { email, password = senha });
        Assert.Equal(HttpStatusCode.OK, cadastro.StatusCode);

        var login = await cliente.PostAsJsonAsync("v1/Identity/login?useCookies=true", new { email, password = senha });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        return (cliente, email);
    }

    private static Task<HttpResponseMessage> ExcluirAsync(HttpClient cliente, long id)
        => cliente.DeleteAsync($"v1/categories/{id}");

    private static async Task<(string Texto, JsonElement Json)> LerCorpoAsync(HttpResponseMessage resposta)
    {
        var texto = await resposta.Content.ReadAsStringAsync();
        using var documento = JsonDocument.Parse(texto);
        return (texto, documento.RootElement.Clone());
    }

    private static void AssertCorpoSemDados(JsonElement corpo, int code, string mensagem)
    {
        // IsSuccess tem JsonIgnore; qualquer campo além destes seria detalhe a mais.
        var campos = corpo.EnumerateObject().Select(p => p.Name).OrderBy(n => n, StringComparer.Ordinal).ToArray();
        Assert.Equal(new[] { "code", "data", "errors", "message" }, campos);
        Assert.Equal(code, corpo.GetProperty("code").GetInt32());
        Assert.Equal(mensagem, corpo.GetProperty("message").GetString());
        Assert.Equal(JsonValueKind.Null, corpo.GetProperty("data").ValueKind);
        Assert.Equal(JsonValueKind.Null, corpo.GetProperty("errors").ValueKind);
    }

    private static async Task<(string TextoA, string TextoB)> AssertRespostasIdenticasDeNaoEncontradaAsync(
        HttpResponseMessage a, HttpResponseMessage b)
    {
        Assert.Equal(HttpStatusCode.BadRequest, a.StatusCode);
        Assert.Equal(a.StatusCode, b.StatusCode);
        var corpoA = await LerCorpoAsync(a);
        var corpoB = await LerCorpoAsync(b);
        // Nenhum campo depende do id (data é nulo), então os corpos devem ser iguais byte a byte.
        Assert.Equal(corpoA.Texto, corpoB.Texto);
        AssertCorpoSemDados(corpoA.Json, 400, MensagemNaoEncontrada);
        return (corpoA.Texto, corpoB.Texto);
    }

    // "Recusado": o pedido não chega ao handler (nem 200, 409 ou 400 com corpo do Response).
    // Pelo código, AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies() faz do cookie o
    // desafio padrão, que redireciona (302) para /Account/Login; o D8 mediu 302 (estudo/d8/05-sessao-expirada-1-5.md).
    // No .NET 10 o cookie pode devolver 401 para endpoints reconhecidos como de API; o teste aceita os dois.
    private static async Task AssertRecusadoAsync(HttpResponseMessage resposta)
    {
        Assert.True(
            resposta.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.Unauthorized,
            $"Status inesperado para pedido sem autenticação: {(int)resposta.StatusCode}");

        if (resposta.StatusCode == HttpStatusCode.Redirect)
        {
            var destino = resposta.Headers.Location;
            Assert.NotNull(destino);
            Assert.Contains("/Account/Login", destino.OriginalString);
        }

        var texto = await resposta.Content.ReadAsStringAsync();
        Assert.DoesNotContain("\"code\"", texto);
    }

    #endregion

    #region Apoio: banco

    private static async Task<long> SemearCategoriaAsync(ApiFactory factory, string dono, string titulo, params Lancamento[] lancamentos)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var categoria = new Category { Title = titulo, UserId = dono };
        foreach (var lancamento in lancamentos)
        {
            categoria.Transactions.Add(new Transaction
            {
                Title = $"Lançamento de {titulo}",
                Amount = lancamento.Valor,
                Type = lancamento.Tipo,
                PaidOrReceivedAt = lancamento.Data,
                UserId = dono
            });
        }

        db.Categories.Add(categoria);
        await db.SaveChangesAsync();
        return categoria.Id;
    }

    // Grava um lançamento numa categoria existente, por outro escopo; o dono pode não ser o da categoria.
    private static async Task RegistrarLancamentoAsync(ApiFactory factory, long categoriaId, string dono, decimal valor)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Transactions.Add(new Transaction
        {
            Title = "Lançamento avulso",
            Amount = valor,
            CategoryId = categoriaId,
            UserId = dono
        });
        await db.SaveChangesAsync();
    }

    private static async Task<Category?> BuscarCategoriaAsync(ApiFactory factory, long id)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
    }

    private static async Task<List<string>> ListarTitulosDasCategoriasAsync(ApiFactory factory, string dono)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.Categories.AsNoTracking().Where(c => c.UserId == dono).Select(c => c.Title).ToListAsync();
    }

    private static async Task<List<Transaction>> BuscarLancamentosAsync(ApiFactory factory, long categoriaId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.Transactions.AsNoTracking()
            .Where(t => t.CategoryId == categoriaId)
            .OrderBy(t => t.Amount)
            .ToListAsync();
    }

    private static async Task MoverLancamentosAsync(ApiFactory factory, long deCategoriaId, long paraCategoriaId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var lancamentos = await db.Transactions.Where(t => t.CategoryId == deCategoriaId).ToListAsync();
        foreach (var lancamento in lancamentos)
            lancamento.CategoryId = paraCategoriaId;
        await db.SaveChangesAsync();
    }

    private static async Task ExcluirLancamentosAsync(ApiFactory factory, long categoriaId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Transactions.RemoveRange(await db.Transactions.Where(t => t.CategoryId == categoriaId).ToListAsync());
        await db.SaveChangesAsync();
    }

    #endregion
}
