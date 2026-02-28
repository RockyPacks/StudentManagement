using Havoc.Frontend.Models;

namespace Havoc.Frontend.Services;

/// <summary>
/// Holds the AI-generated UI theme for the current session.
/// Registered as Scoped so it lives for the lifetime of the WASM session.
/// </summary>
public class ThemeService
{
    public UiTheme? CurrentTheme { get; private set; }

    public event Action? OnThemeChanged;

    public void SetTheme(UiTheme theme)
    {
        CurrentTheme = theme;
        OnThemeChanged?.Invoke();
    }

    public void Clear()
    {
        CurrentTheme = null;
        OnThemeChanged?.Invoke();
    }
}
