using ClaudeStore.E2E.Infra;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ClaudeStore.E2E.Categorias;

// Tarefa 7.7: pedido repetido de exclusão no mesmo ponto de uso (a mesma aba).
[Collection(E2ECollection.Name)]
public class PedidoRepetidoTests(PlaywrightFixture fixture) : E2ETestBase(fixture)
{
    private static bool IsCategoryDelete(IRequest request)
        => request.Method == "DELETE" && request.Url.Contains("/v1/categories/");

    [Fact(DisplayName = "Confirmação repetida durante a exclusão")]
    public Task ConfirmarExclusao_DeNovoAntesDaResposta_FazUmUnicoPedido() => RunAsync(async () =>
    {
        const string teste = "Teste";
        await CreateAccountAndLoginAsync();
        await CreateCategoryAsync(teste);

        // Segura a resposta do DELETE: o handler da rota conta o pedido, guarda a rota e volta
        // sem continuar; o teste libera depois com ContinueAsync. Outros métodos (GET da lista e
        // o OPTIONS de CORS, se aparecer) seguem direto.
        var deleteCount = 0;
        var heldRoute = new TaskCompletionSource<IRoute>(TaskCreationOptions.RunContinuationsAsynchronously);
        await Page.RouteAsync("**/v1/categories/*", async route =>
        {
            if (route.Request.Method == "DELETE")
            {
                Interlocked.Increment(ref deleteCount);
                heldRoute.TrySetResult(route);
                return;
            }

            await route.ContinueAsync();
        });

        await OpenCategoriesAsync(Page);

        var released = false;
        try
        {
            await ConfirmDeletionAsync(Page, teste);

            // Pedido em andamento: o botão de excluir da categoria fica desabilitado.
            var held = await heldRoute.Task.WaitAsync(TimeSpan.FromMilliseconds(E2EConfig.TimeoutMs));
            await Expect(DeleteButton(Page, teste)).ToBeDisabledAsync();

            // Tenta confirmar de novo. Force pula a espera por "habilitado" (sem ela o clique
            // esperaria até o tempo-limite); num botão desabilitado o navegador não dispara o clique.
            await DeleteButton(Page, teste).ClickAsync(new LocatorClickOptions { Force = true });

            released = true;
            await held.ContinueAsync();

            await Expect(Message(Page, DeletedMessage(teste))).ToBeVisibleAsync();
            await Expect(CategoryRow(Page, teste)).ToHaveCountAsync(0);
            await Expect(Message(Page, NotFoundMessage)).ToHaveCountAsync(0);
            Assert.Equal(1, Volatile.Read(ref deleteCount));
        }
        finally
        {
            // Se o teste falhou antes de liberar, solta a rota para não deixar o pedido pendurado.
            if (!released && heldRoute.Task.IsCompletedSuccessfully)
            {
                try
                {
                    var pending = await heldRoute.Task;
                    await pending.ContinueAsync();
                }
                catch (PlaywrightException)
                {
                    // Contexto já fechado ou rota já tratada: nada a liberar.
                }
            }
        }
    });

    [Fact(DisplayName = "Novo pedido depois que o anterior terminou")]
    public Task ExcluirCategoria_DeNovoDepoisDoBloqueioEDosLancamentosExcluidos_FazNovoPedidoEExclui() => RunAsync(async () =>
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

        var deleteCount = 0;
        Page.Request += (_, request) =>
        {
            if (IsCategoryDelete(request))
                Interlocked.Increment(ref deleteCount);
        };

        await OpenCategoriesAsync(Page);

        // Primeiro pedido: bloqueio.
        await ConfirmDeletionAsync(Page, mercado);
        await Expect(Message(Page, BlockedMessage(mercado, 3))).ToBeVisibleAsync();
        await Expect(DeleteButton(Page, mercado)).ToBeEnabledAsync();

        // O usuário exclui os 3 lançamentos (pela API) e pede de novo, na mesma aba, sem recarregar.
        foreach (var transactionId in transactionIds)
            await DeleteTransactionAsync(transactionId);

        await ConfirmDeletionAsync(Page, mercado);

        await Expect(Message(Page, DeletedMessage(mercado))).ToBeVisibleAsync();
        await Expect(CategoryRow(Page, mercado)).ToHaveCountAsync(0);
        Assert.Equal(2, Volatile.Read(ref deleteCount));
    });
}
