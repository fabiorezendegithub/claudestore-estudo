#pragma warning disable BL0006 // Renderer mínimo só para este teste de caracterização
using ClaudeStore.Core.Handlers;
using ClaudeStore.Core.Models;
using ClaudeStore.Core.Requests.Categories;
using ClaudeStore.Core.Responses;
using ClaudeStore.Web.Pages.Categories;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.RenderTree;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MudBlazor;

namespace ClaudeStore.Tests;

// Teste de caracterização: fixa o comportamento atual (tarefa 2.7 do D8); será alterado quando a mudança for implementada
public class ListCategoriesPageOnDeleteButtonClickedAsyncTests
{
    // Renderizador mínimo: dá um RenderHandle à página para que StateHasChanged() funcione sem erro
    // e avisa cada renderização, já que OnDeleteButtonClickedAsync é async void e não pode ser aguardado.
    private sealed class RenderizadorDeTeste : Renderer
    {
        private readonly TaskCompletionSource _segundaRenderizacao = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _renderizacoes;

        public RenderizadorDeTeste()
            : base(new ServiceProviderVazio(), NullLoggerFactory.Instance)
        {
        }

        public override Dispatcher Dispatcher { get; } = new DispatcherSincrono();

        public Task SegundaRenderizacao => _segundaRenderizacao.Task;

        public Task RenderizarAsync(IComponent componente)
        {
            var id = AssignRootComponentId(componente);
            return RenderRootComponentAsync(id);
        }

        protected override void HandleException(Exception exception) => throw exception;

        protected override Task UpdateDisplayAsync(in RenderBatch renderBatch)
        {
            if (++_renderizacoes == 2)
                _segundaRenderizacao.TrySetResult();
            return Task.CompletedTask;
        }
    }

    private sealed class ServiceProviderVazio : IServiceProvider
    {
        public object? GetService(Type serviceType) => null;
    }

    private sealed class DispatcherSincrono : Dispatcher
    {
        public override bool CheckAccess() => true;
        public override Task InvokeAsync(Action workItem) { workItem(); return Task.CompletedTask; }
        public override Task InvokeAsync(Func<Task> workItem) => workItem();
        public override Task<TResult> InvokeAsync<TResult>(Func<TResult> workItem) => Task.FromResult(workItem());
        public override Task<TResult> InvokeAsync<TResult>(Func<Task<TResult>> workItem) => workItem();
    }

    private static async Task<(ListCategoriesPage Page, Mock<ICategoryHandler> Handler, Mock<IDialogService> Dialog, Mock<ISnackbar> Snackbar, RenderizadorDeTeste Renderizador)>
        CriarPaginaAsync(bool? respostaDoDialogo)
    {
        var categorias = new List<Category>
        {
            new() { Id = 1, Title = "Alimentação" },
            new() { Id = 2, Title = "Transporte" }
        };

        var handler = new Mock<ICategoryHandler>();
        handler.Setup(h => h.DeleteAsync(It.IsAny<DeleteCategoryRequest>()))
            .ReturnsAsync(new Response<Category?>(null, 200, "ok"));
        // OnInitializedAsync da página chama GetAllAsync ao renderizar; sem este Setup o mock devolve null e a página mostra um erro no snackbar.
        handler.Setup(h => h.GetAllAsync(It.IsAny<GetAllCategoriesRequest>()))
            .ReturnsAsync(new PagedResponse<List<Category>>(categorias, 200, "ok"));

        var dialog = new Mock<IDialogService>();
        dialog.Setup(d => d.ShowMessageBoxAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<DialogOptions>()))
            .ReturnsAsync(respostaDoDialogo);

        var snackbar = new Mock<ISnackbar>();
        var page = new ListCategoriesPage
        {
            Handler = handler.Object,
            DialogService = dialog.Object,
            Snackbar = snackbar.Object,
            Categories = categorias
        };

        var renderizador = new RenderizadorDeTeste();
        await renderizador.RenderizarAsync(page);
        return (page, handler, dialog, snackbar, renderizador);
    }

    private static async Task AguardarFimAsync(RenderizadorDeTeste renderizador)
    {
        var concluida = await Task.WhenAny(renderizador.SegundaRenderizacao, Task.Delay(TimeSpan.FromSeconds(5)));
        Assert.Same(renderizador.SegundaRenderizacao, concluida);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(false)]
    public async Task OnDeleteButtonClickedAsync_DialogoNaoConfirmado_NaoChamaHandlerEMantemLista(bool? resposta)
    {
        var (page, handler, dialog, snackbar, renderizador) = await CriarPaginaAsync(resposta);

        page.OnDeleteButtonClickedAsync(1, "Alimentação");
        await AguardarFimAsync(renderizador);

        dialog.Verify(d => d.ShowMessageBoxAsync(
            "ATENÇÃO",
            "Ao prosseguir a categoria Alimentação será excluída. Esta é uma ação irreversível! Deseja continuar?",
            "EXCLUIR", It.IsAny<string>(), "Cancelar", It.IsAny<DialogOptions>()), Times.Once());
        handler.Verify(h => h.DeleteAsync(It.IsAny<DeleteCategoryRequest>()), Times.Never());
        Assert.Equal(2, page.Categories.Count);
        snackbar.Verify(s => s.Add(It.IsAny<string>(), It.IsAny<Severity>(), It.IsAny<Action<SnackbarOptions>>(), It.IsAny<string>()), Times.Never());
    }

    [Fact]
    public async Task OnDeleteButtonClickedAsync_DialogoConfirmado_ChamaOnDeleteAsyncERenderizaDepois()
    {
        var (page, handler, _, snackbar, renderizador) = await CriarPaginaAsync(true);

        page.OnDeleteButtonClickedAsync(1, "Alimentação");
        await AguardarFimAsync(renderizador);

        handler.Verify(h => h.DeleteAsync(It.Is<DeleteCategoryRequest>(r => r.Id == 1)), Times.Once());
        Assert.DoesNotContain(page.Categories, c => c.Id == 1);
        snackbar.Verify(s => s.Add("Categoria Alimentação excluída", Severity.Success, It.IsAny<Action<SnackbarOptions>>(), It.IsAny<string>()), Times.Once());
    }
}
