using ClaudeStore.E2E.Infra;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ClaudeStore.E2E.Falhas;

// Tarefa 7.9b: falhas de comunicação reproduzidas só pelo navegador, sem parar contêineres.
// - Sem conexão: o contexto do Playwright fica offline depois de a lista carregar.
// - Sessão expirada: os cookies do contexto são apagados depois de a lista carregar, então o DELETE
//   sai sem o cookie do Identity. Como a Web manda X-Requested-With: XMLHttpRequest (CookieHandler),
//   a API deve responder 401 (não verificado no navegador; a 1.5, feita com curl sem esse cabeçalho,
//   viu 302). Qualquer dos dois faz o CategoryHandler da Web lançar exceção, e a tela mostra a
//   mensagem genérica. O teste segue a spec e não depende do status.
// Depois de apagar os cookies, nada é chamado pela API com Context.APIRequest (ele também perdeu o login).
[Collection(E2ECollection.Name)]
public class FalhaDeComunicacaoNoNavegadorTests(PlaywrightFixture fixture) : E2ETestBase(fixture)
{
    private const string Teste = "Teste";

    [Fact(DisplayName = "Sem conexão mostra a mensagem genérica")]
    public Task ExcluirCategoria_SemConexao_MostraMensagemGenericaEMantemNaLista() => RunAsync(async () =>
    {
        await CreateAccountAndLoginAsync();
        var categoryId = await CreateCategoryAsync(Teste);
        await OpenCategoriesAsync(Page);
        await Expect(CategoryRow(Page, Teste)).ToBeVisibleAsync();

        await Context.SetOfflineAsync(true);
        try
        {
            await ConfirmDeletionAsync(Page, Teste);

            await Expect(Message(Page, GenericFailureMessage(Teste))).ToBeVisibleAsync();
            await Expect(CategoryRow(Page, Teste)).ToBeVisibleAsync();
            await Expect(Message(Page, DeletedMessage(Teste))).ToHaveCountAsync(0);
        }
        finally
        {
            try
            {
                await Context.SetOfflineAsync(false);
            }
            catch (PlaywrightException)
            {
                // Contexto já fechado: não pode esconder a falha original do teste.
            }
        }

        // De volta online: o pedido não chegou ao servidor e a categoria continua existindo.
        Assert.Equal(200, await GetCategoryStatusAsync(categoryId));
    });

    [Fact(DisplayName = "Sessão expirada mostra a mensagem genérica")]
    public Task ExcluirCategoria_ComSessaoExpirada_MostraMensagemGenericaEMantemNaLista() => RunAsync(async () =>
    {
        await CreateAccountAndLoginAsync();
        await CreateCategoryAsync(Teste);
        await OpenCategoriesAsync(Page);
        await Expect(CategoryRow(Page, Teste)).ToBeVisibleAsync();

        await Context.ClearCookiesAsync();

        await ConfirmDeletionAsync(Page, Teste);

        await Expect(Message(Page, GenericFailureMessage(Teste))).ToBeVisibleAsync();
        await Expect(CategoryRow(Page, Teste)).ToBeVisibleAsync();
    });

    [Fact(DisplayName = "Falha de comunicação não é anunciada como exclusão")]
    public Task ExcluirCategoria_ComSessaoExpirada_MantemNaListaSemAnunciarExclusao() => RunAsync(async () =>
    {
        await CreateAccountAndLoginAsync();
        await CreateCategoryAsync(Teste);
        await OpenCategoriesAsync(Page);
        await Expect(CategoryRow(Page, Teste)).ToBeVisibleAsync();

        await Context.ClearCookiesAsync();

        await ConfirmDeletionAsync(Page, Teste);

        // A mensagem genérica marca que a tela já tratou a falha; só então a ausência do anúncio vale.
        await Expect(Message(Page, GenericFailureMessage(Teste))).ToBeVisibleAsync();
        await Expect(Message(Page, DeletedMessage(Teste))).ToHaveCountAsync(0);
        await Expect(CategoryRow(Page, Teste)).ToBeVisibleAsync();
    });
}
