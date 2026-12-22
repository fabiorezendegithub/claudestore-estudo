using ClaudeStore.Core.Handlers;
using ClaudeStore.Core.Models;
using ClaudeStore.Core.Requests.Categories;
using ClaudeStore.Core.Responses;
using ClaudeStore.Web.Pages.Categories;
using Moq;
using MudBlazor;

namespace ClaudeStore.Tests;

// Começou como teste de caracterização (tarefa 2.6 do D8); na tarefa 6.2 passou a fixar a decisão pelo status (200, 409, 400, 500) e a mensagem genérica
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

    private const string BloqueioMensagem =
        "Não é possível excluir a categoria Alimentação: ela possui 3 lançamentos. Exclua ou mova os lançamentos antes.";
    private const string GenericaMensagem =
        "Não foi possível excluir a categoria Alimentação. Tente novamente em instantes.";

    [Fact]
    public async Task OnDeleteAsync_Codigo200_RemoveDaListaEAnunciaExcluida()
    {
        var (page, handler, snackbar) = CriarPagina();
        handler.Setup(h => h.DeleteAsync(It.IsAny<DeleteCategoryRequest>()))
            .ReturnsAsync(new Response<Category?>(null, 200, "Categoria removida com sucesso"));

        await page.OnDeleteAsync(1, "Alimentação");

        Assert.DoesNotContain(page.Categories, c => c.Id == 1);
        Assert.Contains(page.Categories, c => c.Id == 2);
        VerificarSnackbar(snackbar, "Categoria Alimentação excluída", Severity.Success, Times.Once());
        handler.Verify(h => h.DeleteAsync(It.Is<DeleteCategoryRequest>(r => r.Id == 1)), Times.Once());
    }

    [Fact]
    public async Task OnDeleteAsync_Codigo409_MostraMensagemDeBloqueioEMantemListaSemAnunciarExclusao()
    {
        var (page, handler, snackbar) = CriarPagina();
        handler.Setup(h => h.DeleteAsync(It.IsAny<DeleteCategoryRequest>()))
            .ReturnsAsync(new Response<Category?>(null, 409, BloqueioMensagem));

        await page.OnDeleteAsync(1, "Alimentação");

        Assert.Equal(2, page.Categories.Count);
        VerificarSnackbar(snackbar, BloqueioMensagem, Severity.Error, Times.Once());
        VerificarSnackbar(snackbar, GenericaMensagem, Severity.Error, Times.Never());
        VerificarSnackbar(snackbar, "Categoria Alimentação excluída", Severity.Success, Times.Never());
    }

    [Fact]
    public async Task OnDeleteAsync_Codigo400_MostraCategoriaNaoEncontradaSemAnunciarExclusao()
    {
        var (page, handler, snackbar) = CriarPagina();
        handler.Setup(h => h.DeleteAsync(It.IsAny<DeleteCategoryRequest>()))
            .ReturnsAsync(new Response<Category?>(null, 400, "Categoria não encontrada"));

        await page.OnDeleteAsync(1, "Alimentação");

        Assert.Equal(2, page.Categories.Count);
        VerificarSnackbar(snackbar, "Categoria não encontrada", Severity.Error, Times.Once());
        VerificarSnackbar(snackbar, "Categoria Alimentação excluída", Severity.Success, Times.Never());
    }

    [Theory]
    [InlineData(500)]
    [InlineData(0)]
    [InlineData(201)]
    public async Task OnDeleteAsync_Codigo500OuInesperado_MostraMensagemGenericaSemTextoTecnico(int code)
    {
        var (page, handler, snackbar) = CriarPagina();
        handler.Setup(h => h.DeleteAsync(It.IsAny<DeleteCategoryRequest>()))
            .ReturnsAsync(new Response<Category?>(null, code, "Connection refused"));

        await page.OnDeleteAsync(1, "Alimentação");

        Assert.Equal(2, page.Categories.Count);
        VerificarSnackbar(snackbar, GenericaMensagem, Severity.Error, Times.Once());
        VerificarSnackbar(snackbar, "Connection refused", Severity.Error, Times.Never());
        VerificarSnackbar(snackbar, "Categoria Alimentação excluída", Severity.Success, Times.Never());
    }

    [Theory]
    [InlineData("http")]
    [InlineData("cancelada")]
    [InlineData("outra")]
    public async Task OnDeleteAsync_HandlerLancaExcecao_MostraMensagemGenericaSemTextoDaExcecao(string tipo)
    {
        var (page, handler, snackbar) = CriarPagina();
        Exception excecao = tipo switch
        {
            "http" => new HttpRequestException("falha simulada"),
            "cancelada" => new TaskCanceledException("falha simulada"),
            _ => new InvalidOperationException("falha simulada")
        };
        handler.Setup(h => h.DeleteAsync(It.IsAny<DeleteCategoryRequest>())).ThrowsAsync(excecao);

        await page.OnDeleteAsync(1, "Alimentação");

        Assert.Equal(2, page.Categories.Count);
        VerificarSnackbar(snackbar, GenericaMensagem, Severity.Error, Times.Once());
        VerificarSnackbar(snackbar, "falha simulada", Severity.Error, Times.Never());
        VerificarSnackbar(snackbar, "Categoria Alimentação excluída", Severity.Success, Times.Never());
    }
}
