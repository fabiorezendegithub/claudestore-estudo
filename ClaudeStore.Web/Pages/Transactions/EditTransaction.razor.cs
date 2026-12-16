using ClaudeStore.Core.Handlers;
using ClaudeStore.Core.Models;
using ClaudeStore.Core.Requests.Categories;
using ClaudeStore.Core.Requests.Transactions;
using ClaudeStore.Web.Handlers;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace ClaudeStore.Web.Pages.Transactions;

public partial class EditTransactionPage : ComponentBase
{
    #region Properties

    public bool IsBusy { get; set; } = false;
    public UpdateTransactionRequest InputModel { get; set; } = new();
    public List<Category> Categories { get; set; } = [];

    #endregion Properties

    #region Parameters

    [Parameter]
    public string Id { get; set; } = string.Empty;

    #endregion Parameters

    #region Services
    
    [Inject]
    public ITransactionHandler TransactionHandler { get; set; } = null!;

    [Inject]
    public ICategoryHandler CategoryHandler { get; set; } = null!;

    [Inject]
    public NavigationManager NavigationManager { get; set; } = null!;

    [Inject] public ISnackbar Snackbar { get; set; } = null!;

    #endregion Services

    #region Overrides

    protected override async Task OnInitializedAsync()
    {
        IsBusy = true;

        await GetTransactionByIdAsync();
        await GetCategoriesAsync();

        IsBusy = false;
    }

    #endregion Overrides

    #region Methods

    public async Task OnValidSubmitAsync()
    {
        IsBusy = true;

        try
        {
            var result = await TransactionHandler.UpdateAsync(InputModel);
            if (result.IsSuccess)
            {
                Snackbar.Add("Lançamento atualizado", Severity.Success);
                NavigationManager.NavigateTo("/lancamentos/historico");
            }
            else
            {
                Snackbar.Add(result.Message ?? string.Empty, Severity.Error);
            }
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

    #endregion Methods

    #region PrivateMethods

    private async Task GetTransactionByIdAsync()
    {
        IsBusy = true;
        try
        {
            var request = new GetByIdTransactionRequest { Id = long.Parse(Id) };
            var result = await TransactionHandler.GetByIdAsync(request);
            if (result is { IsSuccess: true, Data: not null })
            {
                InputModel = new UpdateTransactionRequest
                {
                    CategoryId = result.Data.CategoryId,
                    PaidOrReceivedAt = result.Data.PaidOrReceivedAt,
                    Title = result.Data.Title,
                    Type = result.Data.Type,
                    Amount = result.Data.Amount,
                    Id = result.Data.Id,
                };
            }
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

    private async Task GetCategoriesAsync()
    {
        IsBusy = true;
        try
        {
            var request = new GetAllCategoriesRequest();
            var result = await CategoryHandler.GetAllAsync(request);
            if (result.IsSuccess)
            {
                Categories = result.Data ?? [];
                await EnsureCurrentCategoryAsync();
            }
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

    // A listagem é paginada: a categoria atual pode não ter vindo na primeira página.
    private async Task EnsureCurrentCategoryAsync()
    {
        if (InputModel.CategoryId == 0 || Categories.Any(x => x.Id == InputModel.CategoryId))
            return;

        try
        {
            var request = new GetByIdCategoryRequest { Id = InputModel.CategoryId };
            var result = await CategoryHandler.GetByIdAsync(request);
            if (result is { IsSuccess: true, Data: not null })
                Categories.Add(result.Data);
            else
                Snackbar.Add("Não foi possível carregar a categoria atual", Severity.Warning);
        }
        catch (Exception)
        {
            Snackbar.Add("Não foi possível carregar a categoria atual", Severity.Warning);
        }
    }

    #endregion
}
