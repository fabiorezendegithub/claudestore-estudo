using ClaudeStore.E2E.Infra;
using static Microsoft.Playwright.Assertions;

namespace ClaudeStore.E2E.Categorias;

// Tarefa 7.4: bloqueio da exclusão de categoria com lançamentos, visto na tela.
// Cenários de specs/categorias/exclusao-de-categoria/spec.md (mudança impedir-exclusao-categoria-com-lancamentos).
[Collection(E2ECollection.Name)]
public class BloqueioDaExclusaoTests(PlaywrightFixture fixture) : E2ETestBase(fixture)
{
    private const string Mercado = "Mercado";

    // "Mercado" com 3 lançamentos de 50,00, 120,00 e 35,90 (saques pagos ontem).
    private async Task CreateMercadoWithThreeTransactionsAsync()
    {
        var categoryId = await CreateCategoryAsync(Mercado);
        var paidAt = DateTime.UtcNow.Date.AddDays(-1);
        await CreateTransactionAsync(categoryId, "Compra 1", 50.00m, Withdraw, paidAt);
        await CreateTransactionAsync(categoryId, "Compra 2", 120.00m, Withdraw, paidAt);
        await CreateTransactionAsync(categoryId, "Compra 3", 35.90m, Withdraw, paidAt);
    }

    [Fact(DisplayName = "Bloqueio informa a mensagem de bloqueio")]
    public Task ExcluirCategoria_ComTresLancamentos_InformaMensagemDeBloqueio() => RunAsync(async () =>
    {
        await CreateAccountAndLoginAsync();
        await CreateMercadoWithThreeTransactionsAsync();
        await OpenCategoriesAsync(Page);

        await ConfirmDeletionAsync(Page, Mercado);

        await Expect(Message(Page, BlockedMessage(Mercado))).ToBeVisibleAsync();
    });

    [Fact(DisplayName = "Bloqueio não mostra a mensagem genérica de falha")]
    public Task ExcluirCategoria_ComTresLancamentos_NaoMostraMensagemGenerica() => RunAsync(async () =>
    {
        await CreateAccountAndLoginAsync();
        await CreateMercadoWithThreeTransactionsAsync();
        await OpenCategoriesAsync(Page);

        await ConfirmDeletionAsync(Page, Mercado);

        // Primeiro o resultado positivo (a resposta chegou); só então a ausência faz sentido.
        await Expect(Message(Page, BlockedMessage(Mercado))).ToBeVisibleAsync();
        await Expect(Message(Page, GenericFailureMessage(Mercado))).ToHaveCountAsync(0);
    });

    [Fact(DisplayName = "Bloqueio não é anunciado como exclusão")]
    public Task ExcluirCategoria_ComTresLancamentos_MantemNaListaSemAnunciarExclusao() => RunAsync(async () =>
    {
        await CreateAccountAndLoginAsync();
        await CreateMercadoWithThreeTransactionsAsync();
        await OpenCategoriesAsync(Page);

        await ConfirmDeletionAsync(Page, Mercado);

        await Expect(Message(Page, BlockedMessage(Mercado))).ToBeVisibleAsync();
        await Expect(Message(Page, DeletedMessage(Mercado))).ToHaveCountAsync(0);
        await Expect(CategoryRow(Page, Mercado)).ToBeVisibleAsync();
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

        await Expect(Message(Page, BlockedMessage(categoria))).ToBeVisibleAsync();
        await Expect(CategoryRow(Page, categoria)).ToBeVisibleAsync();
    }, variante);
}
