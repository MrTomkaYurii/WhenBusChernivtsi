namespace WhenBusChernivtsi.Services;

public static partial class ThemeService
{
    private const string ThemePreferenceKey = "selected_theme";
    private const string LightTheme = "light";
    private const string DarkTheme = "dark";

    public static AppTheme CurrentTheme
    {
        get
        {
            var saved = Preferences.Default.Get(ThemePreferenceKey, string.Empty);
            return saved == DarkTheme ? AppTheme.Dark : AppTheme.Light;
        }
    }

    public static void ApplySavedTheme()
    {
        ApplyTheme(CurrentTheme);
    }

    public static AppTheme ToggleTheme()
    {
        var nextTheme = CurrentTheme == AppTheme.Dark ? AppTheme.Light : AppTheme.Dark;
        ApplyTheme(nextTheme);
        return nextTheme;
    }

    public static void ApplyTheme(AppTheme theme)
    {
        Preferences.Default.Set(ThemePreferenceKey, theme == AppTheme.Dark ? DarkTheme : LightTheme);

        if (Application.Current is not null)
        {
            Application.Current.UserAppTheme = theme;
        }

        ApplyPlatformTheme(theme);
    }

    static partial void ApplyPlatformTheme(AppTheme theme);
}
