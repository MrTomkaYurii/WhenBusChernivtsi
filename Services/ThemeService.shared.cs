namespace WhenBusChernivtsi.Services;

public static partial class ThemeService
{
#if !ANDROID
    static partial void ApplyPlatformTheme(AppTheme theme)
    {
    }
#endif
}
