using AndroidX.Core.View;

namespace WhenBusChernivtsi.Services;

public static partial class ThemeService
{
    static partial void ApplyPlatformTheme(AppTheme theme)
    {
        if (Platform.CurrentActivity?.Window is null)
        {
            return;
        }

        var isDarkTheme = theme == AppTheme.Dark;
        var window = Platform.CurrentActivity.Window;
        var barColor = Android.Graphics.Color.ParseColor(isDarkTheme ? "#111614" : "#F4F2EC");
        window.SetStatusBarColor(barColor);
        window.SetNavigationBarColor(barColor);

        var controller = WindowCompat.GetInsetsController(window, window.DecorView);
        if (controller is null)
        {
            return;
        }

        controller.AppearanceLightStatusBars = !isDarkTheme;
        controller.AppearanceLightNavigationBars = !isDarkTheme;
    }
}
