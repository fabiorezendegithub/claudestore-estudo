using ClaudeStore.Core.Handlers;
using ClaudeStore.Core.Models;
using ClaudeStore.Core.Requests.Categories;
using ClaudeStore.Core.Requests.Transactions;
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

    [Inject] public ISnackbar Snackbar { get; set; } = null!;

    [Inject]
    public NavigationManager NavigationManager { get; set; } = null!;

    [Inject]
    public ITransactionHandler Handler { get; set; } = null!;

    [Inject]
    public ICategoryHandler CategoryHandler { get; set; } = null!;

    #endregion Services

    #region Overrides

    protected override async Task OnInitializedAsync()
    {
        IsBusy = true;

        try
        {
            var categoriesResult = await CategoryHandler.GetAllAsync(new GetAllCategoriesRequest());
            if (categoriesResult.IsSuccess)
                Categories = categoriesResult.Data ?? [];
        }
        catch (Exception ex)
        {
            Snackbar.Add(ex.Message, Severity.Error);
        }

        GetByIdTransactionRequest? request = null;
        try
        {
            request = new GetByIdTransactionRequest { Id = long.Parse(Id) };
        }
        catch (Exception e)
        {
            Snackbar.Add(e.Message, Severity.Error);
        }

        if (request is null)
        {
            IsBusy = false;
            return;
        }

        try
        {
            var response = await Handler.GetByIdAsync(request);

            if (response is { IsSuccess: true, Data: not null })
                InputModel = new UpdateTransactionRequest
                {
                    Id = response.Data.Id,
                    Title = response.Data.Title,
                    Amount = response.Data.Amount,
                    Type = response.Data.Type,
                    PaidOrReceivedAt = response.Data.PaidOrReceivedAt,
                    CategoryId = response.Data.CategoryId
                };
        }
        catch (Exception e)
        {
            Snackbar.Add(e.Message, Severity.Error);
        }
        finally
        {
            IsBusy = false;
        }
    }

    #endregion Overrides

    #region Methods

    public async Task OnValidSubmitAsync()
    {
        IsBusy = true;

        try
        {
            var result = await Handler.UpdateAsync(InputModel);
            if (result.IsSuccess)
            {
                Snackbar.Add("Transação atualizada", Severity.Success);
                NavigationManager.NavigateTo("/transacoes");
            }
            else
                Snackbar.Add(result.Message ?? string.Empty, Severity.Error);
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
}
