using Android.App;
using Android.Content.Res;
using Android.Content.PM;
using Android.OS;
using AndroidX.Core.View;
using WhenBusChernivtsi.Services;

namespace WhenBusChernivtsi;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        ApplySystemBars(ThemeService.CurrentTheme == AppTheme.Dark);
    }

    protected override void OnResume()
    {
        base.OnResume();
        ApplySystemBars(ThemeService.CurrentTheme == AppTheme.Dark);
    }

    public override void OnConfigurationChanged(Configuration newConfig)
    {
        base.OnConfigurationChanged(newConfig);
        ApplySystemBars(ThemeService.CurrentTheme == AppTheme.Dark);
    }

    private void ApplySystemBars(bool isDarkTheme)
    {
        if (Window is null)
        {
            return;
        }

        var barColor = Android.Graphics.Color.ParseColor(isDarkTheme ? "#15181B" : "#F4F2EC");
        Window.SetStatusBarColor(barColor);
        Window.SetNavigationBarColor(barColor);

        var controller = WindowCompat.GetInsetsController(Window, Window.DecorView);
        if (controller is null)
        {
            return;
        }

        controller.AppearanceLightStatusBars = !isDarkTheme;
        controller.AppearanceLightNavigationBars = !isDarkTheme;
    }
}
