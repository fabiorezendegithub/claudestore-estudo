using ClaudeStore.Core.Handlers;
using ClaudeStore.Core.Requests.Account;
using ClaudeStore.Web.Security;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace ClaudeStore.Web.Pages.Identity;

public partial class RegisterPage : ComponentBase
{
    #region Dependences
    
    public MudForm? MudForm { get; set; }
    
    [Inject] 
    public ICookieAuthenticationStateProvider AuthenticationStateProvider { get; set; } = null!;
    
    [Inject]
    public IAccountHandler Handler { get; set; } = null!;
    
    [Inject]
    public ISnackbar Snackbar { get; set; } = null!;
    
    [Inject]
    public NavigationManager NavigationManager { get; set; } = null!;
    
    #endregion Dependences
    
    #region Properties
    
    public bool IsBusy { get; set; } = false;
    public RegisterRequest InputModel { get; set; } = new();
    public List<string> ValidationErrors { get; set; } = [];
    
    #endregion Properties
    
    #region Overrides

    protected override async Task OnInitializedAsync()
    {
        var authState = await AuthenticationStateProvider.GetAuthenticationStateAsync();
        var user = authState.User;

        if (user.Identity is { IsAuthenticated: true })
            NavigationManager.NavigateTo("/");
    }

    #endregion
    
    #region Methods

    public async Task OnValidSubmitAsync()
    {
        IsBusy = true;
        ValidationErrors.Clear();

        try
        {
            var result = await Handler.RegisterAsync(InputModel);

            if (result.IsSuccess)
            {
                Snackbar.Add(result.Message ?? string.Empty, Severity.Success);
                NavigationManager.NavigateTo("/login");
            }
            else
            {
                if (result.Errors is { Count: > 0 })
                    ValidationErrors = result.Errors;
                else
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

    #endregion
    
}