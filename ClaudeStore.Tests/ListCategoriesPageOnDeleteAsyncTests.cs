using ClaudeStore.Core.Handlers;
using ClaudeStore.Core.Models;
using ClaudeStore.Core.Requests.Categories;
using ClaudeStore.Core.Responses;
using ClaudeStore.Web.Pages.Categories;
using Moq;
using MudBlazor;

namespace ClaudeStore.Tests;

// Teste de caracterização: fixa o comportamento atual (tarefa 2.6 do D8); será alterado quando a mudança for implementada
public class ListCategoriesPageOnDeleteAsyncTests
{
    private static (ListCategoriesPage Page, Mock<ICategoryHandler> Handler, Mock<ISnackbar> Snackbar) CriarPagina()
    {
        var handler = new Mock<ICategoryHandler>();
        var snackbar = new Mock<ISnackbar>();
        var page = new ListCategoriesPage
        {
            Handler = handler.Object,
            Snackbar = snackbar.Object,
            Categories =
            [
                new Category { Id = 1, Title = "Alimentação" },
                new Category { Id = 2, Title = "Transporte" }
            ]
        };
        return (page, handler, snackbar);
    }

    private static void VerificarSnackbar(Mock<ISnackbar> snackbar, string mensagem, Severity severidade, Times vezes)
        => snackbar.Verify(
            s => s.Add(mensagem, severidade, It.IsAny<Action<SnackbarOptions>>(), It.IsAny<string>()),
            vezes);

    [Theory]
    [InlineData(200)]
    [InlineData(400)]
    [InlineData(500)]
    public async Task OnDeleteAsync_QualquerResultadoDoHandler_RemoveDaListaEAnunciaExcluida(int code)
    {
        var (page, handler, snackbar) = CriarPagina();
        handler.Setup(h => h.DeleteAsync(It.IsAny<DeleteCategoryRequest>()))
            .ReturnsAsync(new Response<Category?>(null, code, "mensagem ignorada"));

        await page.OnDeleteAsync(1, "Alimentação");

        Assert.DoesNotContain(page.Categories, c => c.Id == 1);
        Assert.Contains(page.Categories, c => c.Id == 2);
        VerificarSnackbar(snackbar, "Categoria Alimentação excluída", Severity.Success, Times.Once());
        handler.Verify(h => h.DeleteAsync(It.Is<DeleteCategoryRequest>(r => r.Id == 1)), Times.Once());
    }

    [Fact]
    public async Task OnDeleteAsync_HandlerLancaExcecao_MostraMensagemDaExcecaoEMantemLista()
    {
        var (page, handler, snackbar) = CriarPagina();
        handler.Setup(h => h.DeleteAsync(It.IsAny<DeleteCategoryRequest>()))
            .ThrowsAsync(new InvalidOperationException("falha simulada"));

        await page.OnDeleteAsync(1, "Alimentação");

        Assert.Equal(2, page.Categories.Count);
        VerificarSnackbar(snackbar, "falha simulada", Severity.Error, Times.Once());
        VerificarSnackbar(snackbar, "Categoria Alimentação excluída", Severity.Success, Times.Never());
    }
}
