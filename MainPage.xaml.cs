using WhenBusChernivtsi.ViewModels;

namespace WhenBusChernivtsi;

public partial class MainPage : ContentPage
{
    private readonly MainPageViewModel _viewModel;
    private bool _refreshTimerStarted;

    public MainPage()
        : this(new MainPageViewModel(new Services.RouteScheduleService()))
    {
    }

    public MainPage(MainPageViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
        _viewModel.ErrorRaised += OnErrorRaised;
        _viewModel.ScrollToCurrentRequested += OnScrollToCurrentRequested;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.InitializeAsync();
        StartRefreshTimer();
    }

    private async void OnErrorRaised(object? sender, string message)
    {
        await DisplayAlertAsync("Помилка", message, "OK");
    }

    private void OnScrollToCurrentRequested(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            await Task.Delay(100);
            ScrollToCurrent(LeftTimesView, _viewModel.LeftColumn.NextDepartureIndex);
            ScrollToCurrent(RightTimesView, _viewModel.RightColumn.NextDepartureIndex);
        });
    }

    private static void ScrollToCurrent(CollectionView collectionView, int index)
    {
        if (index < 0)
        {
            return;
        }

        collectionView.ScrollTo(index, position: ScrollToPosition.Center, animate: false);
    }

    private void StartRefreshTimer()
    {
        if (_refreshTimerStarted)
        {
            return;
        }

        _refreshTimerStarted = true;
        Dispatcher.StartTimer(TimeSpan.FromSeconds(1), () =>
        {
            MainThread.BeginInvokeOnMainThread(async () => await _viewModel.TickAsync());
            return true;
        });
    }
}
