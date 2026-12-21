using ClaudeStore.Core.Handlers;
using ClaudeStore.Core.Models;
using ClaudeStore.Core.Requests.Categories;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace ClaudeStore.Web.Pages.Categories;

public partial class ListCategoriesPage : ComponentBase
{
    #region Properties

    public bool IsBusy { get; set; } = false;
    public List<Category> Categories { get; set; } = [];
    public string SearchTerm { get; set; } = string.Empty;

    // Ids de categorias com exclusão em andamento: evita pedido repetido e desabilita o botão.
    private readonly HashSet<long> _deletingIds = [];

    public bool IsDeleting(long id) => _deletingIds.Contains(id);

    #endregion

    #region Services

    [Inject]
    public ISnackbar Snackbar { get; set; } = null!;

    [Inject]
    public IDialogService DialogService { get; set; } = null!;

    [Inject]
    public ICategoryHandler Handler { get; set; } = null!;

    #endregion
    
    #region Overrides

    protected override async Task OnInitializedAsync()
    {
        IsBusy = true;
        try
        {
            var request = new GetAllCategoriesRequest();
            var result = await Handler.GetAllAsync(request);
            if (result.IsSuccess)
                Categories = result.Data ?? [];
        }
        catch (Exception ex)
        {
            Snackbar.Add(ex.Message, Severity.Error);
        }
        finally
        {
            IsBusy = false;
        }
    }

    #endregion

    #region Methods

    public async void OnDeleteButtonClickedAsync(long id, string title)
    {
        var result = await DialogService.ShowMessageBoxAsync(
            "ATENÇÃO",
            $"Ao prosseguir a categoria {title} será excluída. Esta é uma ação irreversível! Deseja continuar?",
            yesText: "EXCLUIR",
            cancelText: "Cancelar");

        if (result is true)
        {
            // O id entra no conjunto antes do primeiro await de OnDeleteAsync; então o botão
            // já aparece desabilitado na primeira renderização, enquanto a exclusão não termina.
            var deletion = OnDeleteAsync(id, title);
            StateHasChanged();
            await deletion;
        }

        StateHasChanged();
    }

    public async Task OnDeleteAsync(long id, string title)
    {
        // Sem await antes desta linha: o id entra no conjunto de forma síncrona.
        // Pedido repetido da mesma categoria enquanto o anterior não terminou é ignorado.
        if (!_deletingIds.Add(id))
            return;

        try
        {
            var request = new DeleteCategoryRequest { Id = id };
            var result = await Handler.DeleteAsync(request);

            switch (result.Code)
            {
                case 200:
                    Categories.RemoveAll(x => x.Id == id);
                    Snackbar.Add($"Categoria {title} excluída", Severity.Success);
                    break;
                case 409:
                case 400:
                    // Bloqueio ou categoria não encontrada: a mensagem vem pronta da API.
                    Snackbar.Add(result.Message ?? GenericFailureMessage(title), Severity.Error);
                    break;
                default:
                    Snackbar.Add(GenericFailureMessage(title), Severity.Error);
                    break;
            }
        }
        catch (Exception)
        {
            // Falha de comunicação ou resposta inesperada: nunca mostra o texto da exceção.
            Snackbar.Add(GenericFailureMessage(title), Severity.Error);
        }
        finally
        {
            _deletingIds.Remove(id);
        }
    }

    private static string GenericFailureMessage(string title)
        => $"Não foi possível excluir a categoria {title}. Tente novamente em instantes.";

    public Func<Category, bool> Filter => category =>
    {
        if (string.IsNullOrWhiteSpace(SearchTerm))
            return true;

        if (category.Id.ToString().Contains(SearchTerm, StringComparison.OrdinalIgnoreCase))
            return true;

        if (category.Title.Contains(SearchTerm, StringComparison.OrdinalIgnoreCase))
            return true;

        if (category.Description is not null &&
            category.Description.Contains(SearchTerm, StringComparison.OrdinalIgnoreCase))
            return true;

        return false;
    };

    #endregion
}