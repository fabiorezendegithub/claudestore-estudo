using ClaudeStore.E2E.Infra;
using static Microsoft.Playwright.Assertions;

namespace ClaudeStore.E2E.Categorias;

// Tarefa 7.4: bloqueio da exclusão de categoria com lançamentos, visto na tela.
// Cenários de specs/categorias/exclusao-de-categoria/spec.md (mudanças impedir-exclusao-categoria-com-lancamentos
// e informar-quantidade-no-bloqueio-de-categoria).
[Collection(E2ECollection.Name)]
public class BloqueioDaExclusaoTests(PlaywrightFixture fixture) : E2ETestBase(fixture)
{
    private const string Mercado = "Mercado";

    // "Mercado" com 3 lançamentos de 50,00, 120,00 e 35,90 (saques pagos ontem).
    private async Task<long> CreateMercadoWithThreeTransactionsAsync()
    {
        var categoryId = await CreateCategoryAsync(Mercado);
        var paidAt = DateTime.UtcNow.Date.AddDays(-1);
        await CreateTransactionAsync(categoryId, "Compra 1", 50.00m, Withdraw, paidAt);
        await CreateTransactionAsync(categoryId, "Compra 2", 120.00m, Withdraw, paidAt);
        await CreateTransactionAsync(categoryId, "Compra 3", 35.90m, Withdraw, paidAt);
        return categoryId;
    }

    [Fact(DisplayName = "Bloqueio informa a mensagem de bloqueio")]
    public Task ExcluirCategoria_ComTresLancamentos_InformaMensagemDeBloqueio() => RunAsync(async () =>
    {
        await CreateAccountAndLoginAsync();
        await CreateMercadoWithThreeTransactionsAsync();
        await OpenCategoriesAsync(Page);

        await ConfirmDeletionAsync(Page, Mercado);

        await Expect(Message(Page, BlockedMessage(Mercado, 3))).ToBeVisibleAsync();
    });

    [Fact(DisplayName = "Bloqueio não mostra a mensagem genérica de falha")]
    public Task ExcluirCategoria_ComTresLancamentos_NaoMostraMensagemGenerica() => RunAsync(async () =>
    {
        await CreateAccountAndLoginAsync();
        await CreateMercadoWithThreeTransactionsAsync();
        await OpenCategoriesAsync(Page);

        await ConfirmDeletionAsync(Page, Mercado);

        // Primeiro o resultado positivo (a resposta chegou); só então a ausência faz sentido.
        await Expect(Message(Page, BlockedMessage(Mercado, 3))).ToBeVisibleAsync();
        await Expect(Message(Page, GenericFailureMessage(Mercado))).ToHaveCountAsync(0);
    });

    [Fact(DisplayName = "Bloqueio não é anunciado como exclusão")]
    public Task ExcluirCategoria_ComTresLancamentos_MantemNaListaSemAnunciarExclusao() => RunAsync(async () =>
    {
        await CreateAccountAndLoginAsync();
        await CreateMercadoWithThreeTransactionsAsync();
        await OpenCategoriesAsync(Page);

        await ConfirmDeletionAsync(Page, Mercado);

        await Expect(Message(Page, BlockedMessage(Mercado, 3))).ToBeVisibleAsync();
        await Expect(Message(Page, DeletedMessage(Mercado))).ToHaveCountAsync(0);
        await Expect(CategoryRow(Page, Mercado)).ToBeVisibleAsync();
    });

    [Fact(DisplayName = "Um lançamento é informado no singular")]
    public Task ExcluirCategoria_ComUmLancamento_InformaAQuantidadeNoSingular() => RunAsync(async () =>
    {
        const string salario = "Salário";
        await CreateAccountAndLoginAsync();
        var categoryId = await CreateCategoryAsync(salario);
        await CreateTransactionAsync(categoryId, "Salário do mês", 3000.00m, Deposit, DateTime.UtcNow.Date.AddDays(-1));
        await OpenCategoriesAsync(Page);

        await ConfirmDeletionAsync(Page, salario);

        await Expect(Message(Page,
            "Não é possível excluir a categoria Salário: ela possui 1 lançamento. Exclua ou mova o lançamento antes."))
            .ToBeVisibleAsync();
    });

    [Fact(DisplayName = "Dois lançamentos são informados no plural")]
    public Task ExcluirCategoria_ComDoisLancamentos_InformaAQuantidadeNoPlural() => RunAsync(async () =>
    {
        const string lazer = "Lazer";
        await CreateAccountAndLoginAsync();
        var categoryId = await CreateCategoryAsync(lazer);
        var paidAt = DateTime.UtcNow.Date.AddDays(-1);
        await CreateTransactionAsync(categoryId, "Cinema", 80.00m, Withdraw, paidAt);
        await CreateTransactionAsync(categoryId, "Teatro", 45.00m, Withdraw, paidAt);
        await OpenCategoriesAsync(Page);

        await ConfirmDeletionAsync(Page, lazer);

        await Expect(Message(Page,
            "Não é possível excluir a categoria Lazer: ela possui 2 lançamentos. Exclua ou mova os lançamentos antes."))
            .ToBeVisibleAsync();
    });

    [Fact(DisplayName = "Quantidade não inclui lançamentos de outra categoria nem de outro usuário")]
    public Task ExcluirCategoria_ComOutraCategoriaEOutroUsuario_InformaSoOsLancamentosDaCategoria() => RunAsync(async () =>
    {
        await CreateAccountAndLoginAsync();
        await CreateMercadoWithThreeTransactionsAsync();
        var paidAt = DateTime.UtcNow.Date.AddDays(-1);
        var lazerId = await CreateCategoryAsync("Lazer");
        await CreateTransactionAsync(lazerId, "Cinema", 80.00m, Withdraw, paidAt);
        await CreateTransactionAsync(lazerId, "Teatro", 45.00m, Withdraw, paidAt);

        // Usuária B: outra conta, com a própria categoria "Mercado" e 5 lançamentos.
        var contextB = await CreateOtherAccountContextAsync();
        try
        {
            var mercadoB = await CreateCategoryAsync(Mercado, contextB);
            for (var i = 1; i <= 5; i++)
                await CreateTransactionAsync(mercadoB, $"Compra {i}", 10.00m, Withdraw, paidAt, contextB);
        }
        finally
        {
            await contextB.CloseAsync();
        }

        await OpenCategoriesAsync(Page);

        await ConfirmDeletionAsync(Page, Mercado);

        // O texto exato com 3 exclui 5, 8 e 10.
        await Expect(Message(Page, BlockedMessage(Mercado, 3))).ToBeVisibleAsync();
    });

    [Fact(DisplayName = "Novo pedido informa a quantidade atualizada")]
    public Task ExcluirCategoria_DeNovoDepoisDeMaisUmLancamento_InformaAQuantidadeAtualizada() => RunAsync(async () =>
    {
        await CreateAccountAndLoginAsync();
        var categoryId = await CreateMercadoWithThreeTransactionsAsync();
        await OpenCategoriesAsync(Page);

        await ConfirmDeletionAsync(Page, Mercado);
        await Expect(Message(Page, BlockedMessage(Mercado, 3))).ToBeVisibleAsync();
        await Expect(DeleteButton(Page, Mercado)).ToBeEnabledAsync();

        // Mais um lançamento (pela API) e novo pedido, na mesma aba, sem recarregar.
        await CreateTransactionAsync(categoryId, "Compra 4", 15.00m, Withdraw, DateTime.UtcNow.Date.AddDays(-1));
        await ConfirmDeletionAsync(Page, Mercado);

        await Expect(Message(Page, BlockedMessage(Mercado, 4))).ToBeVisibleAsync();
    });

    [Fact(DisplayName = "Quantidade confirmada não usa a mensagem sem número")]
    public Task ExcluirCategoria_ComTresLancamentos_NaoMostraMensagemSemNumero() => RunAsync(async () =>
    {
        await CreateAccountAndLoginAsync();
        await CreateMercadoWithThreeTransactionsAsync();
        await OpenCategoriesAsync(Page);

        await ConfirmDeletionAsync(Page, Mercado);

        // Primeiro a mensagem com 3 (a resposta chegou); só então a ausência faz sentido.
        await Expect(Message(Page, BlockedMessage(Mercado, 3))).ToBeVisibleAsync();
        await Expect(Page.GetByText("ela possui lançamentos")).ToHaveCountAsync(0);
    });

    // Variantes do requisito "Bloqueio da exclusão de categoria com lançamentos": qualquer data e tipo.
    // O primeiro parâmetro é o título exato do cenário; o xUnit 2 o mostra no nome da linha do Theory.
    // Datas e valores são montados no código porque InlineData não aceita decimal nem DateTime.
    [Theory(DisplayName = "Bloqueio da exclusão de categoria com lançamentos")]
    [InlineData("Categoria com exatamente um lançamento antigo recebe bloqueio", "Salário", "antigo")]
    [InlineData("Lançamento sem data de pagamento também bloqueia", "Lazer", "sem-data")]
    [InlineData("Depósito com recebimento futuro também bloqueia", "Freelance", "futuro")]
    public Task ExcluirCategoria_ComUmLancamentoDeQualquerDataOuTipo_RecebeBloqueioEContinuaNaLista(
        string cenario, string categoria, string variante) => RunAsync(async () =>
    {
        Assert.False(string.IsNullOrWhiteSpace(cenario));

        await CreateAccountAndLoginAsync();
        var categoryId = await CreateCategoryAsync(categoria);

        switch (variante)
        {
            case "antigo":
                // Março de 2023. A API só deixa escolher a data de pagamento (PaidOrReceivedAt);
                // a data de criação (CreatedAtUtc) é sempre a hora do servidor.
                await CreateTransactionAsync(categoryId, "Salário de março", 3000.00m, Deposit,
                    new DateTime(2023, 3, 15, 12, 0, 0, DateTimeKind.Utc));
                break;
            case "sem-data":
                // Saque de 80,00 sem data de pagamento.
                await CreateTransactionAsync(categoryId, "Cinema", 80.00m, Withdraw, null);
                break;
            case "futuro":
                // Depósito de 1.500,00 com recebimento futuro. A spec usa 10/01/2027 com "hoje" em
                // 16/12/2026; aqui a data é relativa ao dia da execução para continuar futura.
                await CreateTransactionAsync(categoryId, "Projeto", 1500.00m, Deposit,
                    DateTime.UtcNow.Date.AddDays(25));
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(variante), variante, "Variante desconhecida");
        }

        await OpenCategoriesAsync(Page);

        await ConfirmDeletionAsync(Page, categoria);

        await Expect(Message(Page, BlockedMessage(categoria, 1))).ToBeVisibleAsync();
        await Expect(CategoryRow(Page, categoria)).ToBeVisibleAsync();
    }, variante);
}
