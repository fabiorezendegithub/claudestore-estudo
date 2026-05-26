using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;

namespace ClaudeStore.Web.Layouts;

public class BaseLayout : LayoutComponentBase
{
    private const string StorageKey = "darkMode";

    [Inject] protected IJSRuntime JS { get; set; } = null!;

    private bool _isDarkModeValue;
    protected bool _isDarkMode
    {
        get => _isDarkModeValue;
        set
        {
            if (_isDarkModeValue == value) return;
            _isDarkModeValue = value;
            _ = JS.InvokeVoidAsync("localStorage.setItem", StorageKey, value.ToString());
        }
    }

    protected MudThemeProvider _mudThemeProvider = null!;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;

        var saved = await JS.InvokeAsync<string?>("localStorage.getItem", StorageKey);

        if (saved is not null)
            _isDarkModeValue = bool.Parse(saved);
        else
        {
            _isDarkModeValue = await _mudThemeProvider.GetSystemDarkModeAsync();
            await _mudThemeProvider.WatchSystemDarkModeAsync(OnSystemPreferenceChanged);
        }

        StateHasChanged();
    }

    private Task OnSystemPreferenceChanged(bool newValue)
    {
        _isDarkMode = newValue;
        StateHasChanged();
        return Task.CompletedTask;
    }
}
