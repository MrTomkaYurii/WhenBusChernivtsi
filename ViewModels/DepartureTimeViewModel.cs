namespace WhenBusChernivtsi.ViewModels;

public sealed class DepartureTimeViewModel : ObservableObject
{
    private Color _textColor = Color.FromArgb("#2D3338");
    private Color _markerColor = Color.FromArgb("#C9CCCE");

    public DepartureTimeViewModel(TimeOnly time)
    {
        Time = time;
        Text = time.ToString("HH:mm");
    }

    public TimeOnly Time { get; }

    public string Text { get; }

    public Color TextColor
    {
        get => _textColor;
        private set => SetProperty(ref _textColor, value);
    }

    public Color MarkerColor
    {
        get => _markerColor;
        private set => SetProperty(ref _markerColor, value);
    }

    public void UpdateState(TimeOnly now, bool isNext)
    {
        if (isNext)
        {
            TextColor = ResolveColor("#1F6273", "#6DC2D4");
            MarkerColor = ResolveColor("#1F6273", "#6DC2D4");
            return;
        }

        if (Time < now)
        {
            TextColor = ResolveColor("#C9CCCE", "#4E5B55");
            MarkerColor = ResolveColor("#E6E2D6", "#2B3632");
            return;
        }

        TextColor = ResolveColor("#2D3338", "#D9E1DC");
        MarkerColor = ResolveColor("#C9CCCE", "#4E5B55");
    }

    private static Color ResolveColor(string light, string dark)
    {
        var app = Application.Current;
        var isDark = app?.UserAppTheme == AppTheme.Dark
            || (app?.UserAppTheme == AppTheme.Unspecified && app.RequestedTheme == AppTheme.Dark);

        return isDark
            ? Color.FromArgb(dark)
            : Color.FromArgb(light);
    }
}
