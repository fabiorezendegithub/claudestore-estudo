using ClaudeStore.E2E.Infra;
using static Microsoft.Playwright.Assertions;

namespace ClaudeStore.E2E.Categorias;

// Tarefa 7.5: exclusão concluída, vista na tela.
// Cenários de specs/categorias/exclusao-de-categoria/spec.md (mudança impedir-exclusao-categoria-com-lancamentos).
[Collection(E2ECollection.Name)]
public class ExclusaoConcluidaTests(PlaywrightFixture fixture) : E2ETestBase(fixture)
{
    private const string Teste = "Teste";

    // Trecho fixo da mensagem de bloqueio, para garantir que nenhuma variante dela apareceu.
    private const string BlockedFragment = "ela possui lançamentos";

    [Fact(DisplayName = "Exclusão concluída é anunciada")]
    public Task ExcluirCategoria_Vazia_AnunciaExclusaoERetiraDaLista() => RunAsync(async () =>
    {
        await CreateAccountAndLoginAsync();
        await CreateCategoryAsync(Teste);
        await OpenCategoriesAsync(Page);

        await ConfirmDeletionAsync(Page, Teste);

        await Expect(Message(Page, DeletedMessage(Teste))).ToBeVisibleAsync();
        await Expect(CategoryRow(Page, Teste)).ToHaveCountAsync(0);
    });

    [Fact(DisplayName = "Exclusão concluída não mostra a mensagem de bloqueio")]
    public Task ExcluirCategoria_Vazia_NaoMostraMensagemDeBloqueio() => RunAsync(async () =>
    {
        await CreateAccountAndLoginAsync();
        await CreateCategoryAsync(Teste);
        await OpenCategoriesAsync(Page);

        await ConfirmDeletionAsync(Page, Teste);

        await Expect(Message(Page, DeletedMessage(Teste))).ToBeVisibleAsync();
        await Expect(Message(Page, BlockedMessage(Teste))).ToHaveCountAsync(0);
        await Expect(Page.GetByText(BlockedFragment)).ToHaveCountAsync(0);
    });

    [Fact(DisplayName = "Exclusão concluída não mostra a mensagem genérica")]
    public Task ExcluirCategoria_Vazia_NaoMostraMensagemGenerica() => RunAsync(async () =>
    {
        await CreateAccountAndLoginAsync();
        await CreateCategoryAsync(Teste);
        await OpenCategoriesAsync(Page);

        await ConfirmDeletionAsync(Page, Teste);

        await Expect(Message(Page, DeletedMessage(Teste))).ToBeVisibleAsync();
        await Expect(Message(Page, GenericFailureMessage(Teste))).ToHaveCountAsync(0);
    });

    [Fact(DisplayName = "Categoria vazia é excluída")]
    public Task ExcluirCategoria_Vazia_DeixaDeAparecerNaListaDepoisDeRecarregar() => RunAsync(async () =>
    {
        // "Outra" serve de âncora: depois de recarregar, a lista só está carregada quando ela aparece.
        const string outra = "Outra";
        await CreateAccountAndLoginAsync();
        await CreateCategoryAsync(Teste);
        await CreateCategoryAsync(outra);
        await OpenCategoriesAsync(Page);

        await ConfirmDeletionAsync(Page, Teste);
        await Expect(Message(Page, DeletedMessage(Teste))).ToBeVisibleAsync();

        // Recarrega a lista do servidor: a categoria saiu do banco, não só da tela.
        await OpenCategoriesAsync(Page);
        await Expect(CategoryRow(Page, outra)).ToBeVisibleAsync();
        await Expect(CategoryRow(Page, Teste)).ToHaveCountAsync(0);
    });

    [Fact(DisplayName = "Categoria esvaziada passa a poder ser excluída")]
    public Task ExcluirCategoria_DepoisDeExcluirOsTresLancamentos_ResultaEmExclusaoConcluida() => RunAsync(async () =>
    {
        const string mercado = "Mercado";
        await CreateAccountAndLoginAsync();
        var categoryId = await CreateCategoryAsync(mercado);
        var paidAt = DateTime.UtcNow.Date.AddDays(-1);
        var transactionIds = new[]
        {
            await CreateTransactionAsync(categoryId, "Compra 1", 50.00m, Withdraw, paidAt),
            await CreateTransactionAsync(categoryId, "Compra 2", 120.00m, Withdraw, paidAt),
            await CreateTransactionAsync(categoryId, "Compra 3", 35.90m, Withdraw, paidAt)
        };

        // Esvazia a categoria excluindo, pela API, os 3 lançamentos que o próprio teste criou.
        foreach (var transactionId in transactionIds)
            await DeleteTransactionAsync(transactionId);

        await OpenCategoriesAsync(Page);
        await ConfirmDeletionAsync(Page, mercado);

        await Expect(Message(Page, DeletedMessage(mercado))).ToBeVisibleAsync();
        await Expect(Page.GetByText(BlockedFragment)).ToHaveCountAsync(0);
        await Expect(CategoryRow(Page, mercado)).ToHaveCountAsync(0);
        Assert.Equal(400, await GetCategoryStatusAsync(categoryId));
    });

    [Fact(DisplayName = "Categoria que perdeu o único lançamento não recebe bloqueio")]
    public Task ExcluirCategoria_DepoisDeMoverOUnicoLancamento_NaoRecebeBloqueio() => RunAsync(async () =>
    {
        const string viagem = "Viagem";
        const string lazer = "Lazer";
        await CreateAccountAndLoginAsync();
        var viagemId = await CreateCategoryAsync(viagem);
        var lazerId = await CreateCategoryAsync(lazer);
        var paidAt = DateTime.UtcNow.Date.AddDays(-1);
        var transactionId = await CreateTransactionAsync(viagemId, "Passagem", 400.00m, Withdraw, paidAt);

        // Move o único lançamento de "Viagem" para "Lazer" pela edição de lançamento da API.
        await UpdateTransactionAsync(transactionId, lazerId, "Passagem", 400.00m, Withdraw, paidAt);

        await OpenCategoriesAsync(Page);
        await ConfirmDeletionAsync(Page, viagem);

        await Expect(Message(Page, DeletedMessage(viagem))).ToBeVisibleAsync();
        await Expect(Page.GetByText(BlockedFragment)).ToHaveCountAsync(0);
        await Expect(CategoryRow(Page, viagem)).ToHaveCountAsync(0);
        await Expect(CategoryRow(Page, lazer)).ToBeVisibleAsync();
    });

    [Fact(DisplayName = "Dono exclui a própria categoria vazia")]
    public Task ExcluirCategoria_DoProprioDonoVazia_ExcluiACategoria() => RunAsync(async () =>
    {
        await CreateAccountAndLoginAsync();
        var categoryId = await CreateCategoryAsync(Teste);
        Assert.Equal(200, await GetCategoryStatusAsync(categoryId));
        await OpenCategoriesAsync(Page);

        await ConfirmDeletionAsync(Page, Teste);

        await Expect(Message(Page, DeletedMessage(Teste))).ToBeVisibleAsync();
        // A categoria, pelo id, deixou de existir para o dono (o endpoint responde 400 "Categoria não encontrada").
        Assert.Equal(400, await GetCategoryStatusAsync(categoryId));
    });

    [Fact(DisplayName = "Pedido do dono autenticado não é recusado")]
    public Task ExcluirCategoria_PeloDonoAutenticado_NaoERecusadoEExclui() => RunAsync(async () =>
    {
        const string viagem = "Viagem";
        await CreateAccountAndLoginAsync();
        await CreateCategoryAsync(viagem);
        await OpenCategoriesAsync(Page);

        await DeleteButton(Page, viagem).ClickAsync();
        var response = await Page.RunAndWaitForResponseAsync(
            () => ConfirmButton(Page).ClickAsync(),
            r => r.Request.Method == "DELETE" && r.Url.Contains("/v1/categories/"));

        // Não recusado: 200 (sem 401 nem 302 de sessão), e a categoria sai da lista.
        Assert.Equal(200, response.Status);
        await Expect(Message(Page, DeletedMessage(viagem))).ToBeVisibleAsync();
        await Expect(CategoryRow(Page, viagem)).ToHaveCountAsync(0);
    });
}
