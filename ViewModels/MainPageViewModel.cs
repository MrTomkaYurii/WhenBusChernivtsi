using System.Collections.ObjectModel;
using WhenBusChernivtsi.Models;
using WhenBusChernivtsi.Services;

namespace WhenBusChernivtsi.ViewModels;

public sealed class MainPageViewModel : ObservableObject
{
    private readonly RouteScheduleService _scheduleService;
    private RouteOption? _selectedRoute;
    private RouteSchedule? _schedule;
    private DateOnly? _loadedServiceDate;
    private bool _isBusy;
    private bool _isRefreshing;
    private bool _isStartupVisible = true;
    private bool _suppressSelectedRouteLoad;
    private string _dayTypeText = string.Empty;
    private string _nowText = string.Empty;
    private string _themeGlyph = "☾";

    public MainPageViewModel(RouteScheduleService scheduleService)
    {
        _scheduleService = scheduleService;
        ThemeService.ApplySavedTheme();
        UpdateThemeGlyph();
        RefreshCommand = new AsyncCommand(() => LoadRoutesAsync(forceRefresh: true), () => !IsBusy);
        RefreshGestureCommand = new AsyncCommand(() => LoadRoutesAsync(forceRefresh: true), () => !IsBusy);
        ToggleThemeCommand = new AsyncCommand(ToggleThemeAsync);
    }

    public event EventHandler<string>? ErrorRaised;

    public event EventHandler? ScrollToCurrentRequested;

    public ObservableCollection<RouteOption> Routes { get; } = [];

    public DirectionColumnViewModel LeftColumn { get; } = new();

    public DirectionColumnViewModel RightColumn { get; } = new();

    public AsyncCommand RefreshCommand { get; }

    public AsyncCommand RefreshGestureCommand { get; }

    public AsyncCommand ToggleThemeCommand { get; }

    public RouteOption? SelectedRoute
    {
        get => _selectedRoute;
        set
        {
            if (SetProperty(ref _selectedRoute, value) && value is not null)
            {
                if (!_suppressSelectedRouteLoad)
                {
                    _ = LoadScheduleAsync();
                }
            }
        }
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                RefreshCommand.RaiseCanExecuteChanged();
                RefreshGestureCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public bool IsRefreshing
    {
        get => _isRefreshing;
        set => SetProperty(ref _isRefreshing, value);
    }

    public bool IsStartupVisible
    {
        get => _isStartupVisible;
        private set => SetProperty(ref _isStartupVisible, value);
    }

    public string DayTypeText
    {
        get => _dayTypeText;
        private set => SetProperty(ref _dayTypeText, value);
    }

    public string NowText
    {
        get => _nowText;
        private set => SetProperty(ref _nowText, value);
    }

    public string ThemeGlyph
    {
        get => _themeGlyph;
        private set => SetProperty(ref _themeGlyph, value);
    }

    public async Task InitializeAsync()
    {
        try
        {
            if (Routes.Count == 0)
            {
                await LoadRoutesAsync();
            }
        }
        finally
        {
            IsStartupVisible = false;
        }
    }

    public async Task TickAsync()
    {
        var serviceDate = GetCurrentServiceDate();
        if (_loadedServiceDate is not null && serviceDate > _loadedServiceDate)
        {
            await LoadRoutesAsync(forceRefresh: true);
            return;
        }

        NowText = DateTime.Now.ToString("HH:mm:ss");
        UpdateDisplayedTimeState();
    }

    private async Task LoadRoutesAsync(bool forceRefresh = false)
    {
        SetLoading(true, forceRefresh);

        try
        {
            var preferredRouteId = SelectedRoute?.Id;
            var routes = await _scheduleService.GetRoutesAsync(forceRefresh);

            Routes.Clear();
            foreach (var route in routes)
            {
                Routes.Add(route);
            }

            _loadedServiceDate = GetCurrentServiceDate();
            await SelectRouteAsync(FindInitialRoute(preferredRouteId), forceRefresh);

            if (SelectedRoute is null)
            {
                ClearSchedule("Маршрути не знайдені");
            }
        }
        catch (Exception ex)
        {
            RaiseError("Не вдалося оновити маршрути", ex);
        }
        finally
        {
            SetLoading(false, forceRefresh);
        }
    }

    private async Task LoadScheduleAsync(bool forceRefresh = false)
    {
        if (SelectedRoute is null)
        {
            return;
        }

        SetLoading(true, forceRefresh);

        try
        {
            _schedule = await _scheduleService.GetScheduleAsync(SelectedRoute.Id, forceRefresh);
            if (_schedule is null)
            {
                ClearSchedule("Розклад ще не завантажений");
                return;
            }

            RenderSchedule(_schedule);
            ScrollToCurrentRequested?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            RaiseError("Не вдалося оновити розклад", ex);
        }
        finally
        {
            SetLoading(false, forceRefresh);
        }
    }

    private async Task SelectRouteAsync(RouteOption? route, bool forceRefresh = false)
    {
        _suppressSelectedRouteLoad = true;
        try
        {
            SelectedRoute = route;
        }
        finally
        {
            _suppressSelectedRouteLoad = false;
        }

        if (route is not null)
        {
            await LoadScheduleAsync(forceRefresh);
        }
    }

    private void RenderSchedule(RouteSchedule schedule)
    {
        var today = DateTime.Today;
        DayTypeText = IsWeekend(today) ? "Вихідні дні: субота або неділя" : "Будні дні: понеділок-п'ятниця";

        var directions = schedule.ForDate(today);
        var left = directions.FirstOrDefault();
        var right = directions.Skip(1).FirstOrDefault();
        var now = TimeOnly.FromDateTime(DateTime.Now);
        var labels = GetDirectionLabels(left, right);

        LeftColumn.Bind(left, now, labels.Left);
        RightColumn.Bind(right, now, labels.Right);
    }

    private void UpdateDisplayedTimeState()
    {
        var now = TimeOnly.FromDateTime(DateTime.Now);
        NowText = DateTime.Now.ToString("HH:mm:ss");
        LeftColumn.UpdateTimeState(now);
        RightColumn.UpdateTimeState(now);
    }

    private RouteOption? FindInitialRoute(string? preferredRouteId)
    {
        return Routes.FirstOrDefault(route => route.Id == preferredRouteId)
            ?? Routes.FirstOrDefault(route => route.Number.Equals("15К", StringComparison.OrdinalIgnoreCase))
            ?? Routes.FirstOrDefault();
    }

    private void ClearSchedule(string message)
    {
        DayTypeText = string.Empty;
        LeftColumn.Clear(message);
        RightColumn.Clear(message);
    }

    private void SetLoading(bool isLoading, bool isRefreshGesture)
    {
        IsBusy = isLoading;
        if (!isLoading || isRefreshGesture)
        {
            IsRefreshing = isLoading && isRefreshGesture;
        }
    }

    private void RaiseError(string title, Exception exception)
    {
        ErrorRaised?.Invoke(this, $"{title}: {exception.Message}");
    }

    private Task ToggleThemeAsync()
    {
        ThemeService.ToggleTheme();
        UpdateThemeGlyph();
        UpdateDisplayedTimeState();
        return Task.CompletedTask;
    }

    private void UpdateThemeGlyph()
    {
        ThemeGlyph = ThemeService.CurrentTheme == AppTheme.Dark ? "☀" : "☾";
    }

    private static (string? Left, string? Right) GetDirectionLabels(DirectionSchedule? left, DirectionSchedule? right)
    {
        if (left is null)
        {
            return (null, right?.ShortName);
        }

        if (right is null)
        {
            return (left.ShortName, null);
        }

        if (!DirectionSchedule.TrySplitTerminals(left.Name, out var leftStart, out var leftEnd)
            || !DirectionSchedule.TrySplitTerminals(right.Name, out var rightStart, out var rightEnd))
        {
            return (left.ShortName, right.ShortName);
        }

        return SameTerminal(leftStart, rightEnd) && SameTerminal(leftEnd, rightStart)
            ? (leftStart, rightStart)
            : (left.ShortName, right.ShortName);
    }

    private static bool SameTerminal(string first, string second)
    {
        return string.Equals(NormalizeTerminal(first), NormalizeTerminal(second), StringComparison.OrdinalIgnoreCase);
    }

    private static string NormalizeTerminal(string value)
    {
        return string.Join(
            ' ',
            value
                .Replace('“', '"')
                .Replace('”', '"')
                .Replace('«', '"')
                .Replace('»', '"')
                .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }

    private static bool IsWeekend(DateTime date)
    {
        return date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
    }

    private static DateOnly GetCurrentServiceDate()
    {
        var now = DateTime.Now;
        var serviceDate = now.TimeOfDay < TimeSpan.FromHours(5) ? now.Date.AddDays(-1) : now.Date;
        return DateOnly.FromDateTime(serviceDate);
    }
}
