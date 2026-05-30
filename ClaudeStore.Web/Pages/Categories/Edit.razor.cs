using ClaudeStore.Core.Handlers;
using ClaudeStore.Core.Requests.Categories;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace ClaudeStore.Web.Pages.Categories;

public partial class EditCategoryPage : ComponentBase
{
    #region Properties

    public bool IsBusy { get; set; } = false;
    public UpdateCategoryRequest InputModel { get; set; } = new();
    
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
    public ICategoryHandler Handler { get; set; } = null!;

    #endregion Services
    
    #region Overrides

    protected override async Task OnInitializedAsync()
    {
        GetByIdCategoryRequest? request = null;
        try
        {
            request = new GetByIdCategoryRequest()
            {
                Id = long.Parse(Id)
            };
        }
        catch (Exception e)
        {
            Snackbar.Add(e.Message, Severity.Error);
        }

        if (request is null)
            return;
        
        IsBusy = true;

        try
        {
            var response = await Handler.GetByIdAsync(request);

            if (response is { IsSuccess: true, Data: not null })
                InputModel = new UpdateCategoryRequest
                {
                    Id = response.Data.Id,
                    Title = response.Data.Title,
                    Description = response.Data.Description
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
                Snackbar.Add("Categoria atualizada", Severity.Success);
                NavigationManager.NavigateTo("/categorias");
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
}