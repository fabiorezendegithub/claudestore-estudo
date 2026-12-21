using ClaudeStore.E2E.Infra;
using static Microsoft.Playwright.Assertions;

namespace ClaudeStore.E2E.Categorias;

// Tarefa 7.6: duas abas da mesma conta (duas páginas no MESMO contexto, com o mesmo cookie).
// A aba B exclui "Teste"; depois a aba A, que ainda mostra "Teste" na lista, pede a exclusão.
// O servidor responde 400 "Categoria não encontrada" e a tela deve mostrar essa mensagem,
// sem anunciar exclusão e sem a mensagem genérica de falha de comunicação.
[Collection(E2ECollection.Name)]
public class DuasAbasTests(PlaywrightFixture fixture) : E2ETestBase(fixture)
{
    private const string Teste = "Teste";

    // Prepara as duas abas: A abre a lista; B abre a lista e exclui "Teste".
    private async Task DeleteInTabBAfterTabAOpenedAsync()
    {
        await CreateAccountAndLoginAsync();
        await CreateCategoryAsync(Teste);

        var tabA = Page;
        await OpenCategoriesAsync(tabA);
        await Expect(CategoryRow(tabA, Teste)).ToBeVisibleAsync();

        var tabB = await Context.NewPageAsync();
        await OpenCategoriesAsync(tabB);
        await ConfirmDeletionAsync(tabB, Teste);
        await Expect(Message(tabB, DeletedMessage(Teste))).ToBeVisibleAsync();

        // A aba A não recarregou: "Teste" continua na lista dela.
        await Expect(CategoryRow(tabA, Teste)).ToBeVisibleAsync();
    }

    [Fact(DisplayName = "Categoria não encontrada não é anunciada como exclusão")]
    public Task ExcluirCategoria_JaExcluidaEmOutraAba_InformaNaoEncontradaSemAnunciarExclusao() => RunAsync(async () =>
    {
        await DeleteInTabBAfterTabAOpenedAsync();
        var tabA = Page;
        // Sem efeito em headless; com navegador visível evita timers lentos da aba em segundo plano.
        await tabA.BringToFrontAsync();

        await ConfirmDeletionAsync(tabA, Teste);

        await Expect(Message(tabA, NotFoundMessage)).ToBeVisibleAsync();
        await Expect(Message(tabA, DeletedMessage(Teste))).ToHaveCountAsync(0);
    });

    [Fact(DisplayName = "Pedido processado pelo servidor não é tratado como falha de comunicação")]
    public Task ExcluirCategoria_ServidorRespondeNaoEncontrada_NaoMostraMensagemGenerica() => RunAsync(async () =>
    {
        await DeleteInTabBAfterTabAOpenedAsync();
        var tabA = Page;
        await tabA.BringToFrontAsync();

        await ConfirmDeletionAsync(tabA, Teste);

        await Expect(Message(tabA, NotFoundMessage)).ToBeVisibleAsync();
        await Expect(Message(tabA, GenericFailureMessage(Teste))).ToHaveCountAsync(0);
    });
}
