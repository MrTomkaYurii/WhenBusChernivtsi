using System.Collections.ObjectModel;
using WhenBusChernivtsi.Models;

namespace WhenBusChernivtsi.ViewModels;

public sealed class DirectionColumnViewModel : ObservableObject
{
    private string _directionName = "Немає даних";
    private string _nextDeparture = "--:--";
    private string _countdown = "Спробуйте оновити";
    private int _nextDepartureIndex = -1;

    public ObservableCollection<DepartureTimeViewModel> Departures { get; } = [];

    public string DirectionName
    {
        get => _directionName;
        private set => SetProperty(ref _directionName, value);
    }

    public string NextDeparture
    {
        get => _nextDeparture;
        private set => SetProperty(ref _nextDeparture, value);
    }

    public string Countdown
    {
        get => _countdown;
        private set => SetProperty(ref _countdown, value);
    }

    public int NextDepartureIndex
    {
        get => _nextDepartureIndex;
        private set => SetProperty(ref _nextDepartureIndex, value);
    }

    public void Bind(DirectionSchedule? direction, TimeOnly now, string? directionName = null)
    {
        Departures.Clear();

        if (direction is null)
        {
            DirectionName = "Немає даних";
            NextDeparture = "--:--";
            Countdown = "Спробуйте оновити";
            NextDepartureIndex = -1;
            return;
        }

        DirectionName = string.IsNullOrWhiteSpace(directionName) ? direction.ShortName : directionName;

        foreach (var time in direction.Departures)
        {
            var item = new DepartureTimeViewModel(time);
            Departures.Add(item);
        }

        UpdateTimeState(now);
    }

    public void Clear(string message)
    {
        DirectionName = message;
        NextDeparture = "--:--";
        Countdown = string.Empty;
        Departures.Clear();
    }

    public void UpdateTimeState(TimeOnly now)
    {
        var next = Departures.FirstOrDefault(departure => departure.Time >= now);
        var nextIndex = next is null ? -1 : Departures.IndexOf(next);

        foreach (var departure in Departures)
        {
            departure.UpdateState(now, Departures.IndexOf(departure) == nextIndex);
        }

        if (next is null)
        {
            NextDeparture = "--:--";
            Countdown = "На сьогодні рейсів більше немає";
            NextDepartureIndex = Departures.Count > 0 ? Departures.Count - 1 : -1;
            return;
        }

        NextDeparture = next.Text;
        var remaining = next.Time - now;
        Countdown = $"через {FormatRemaining(remaining)}";
        NextDepartureIndex = nextIndex;
    }

    private static string FormatRemaining(TimeSpan remaining)
    {
        if (remaining.TotalSeconds <= 0)
        {
            return "відправляється";
        }

        var hours = (int)remaining.TotalHours;
        var minutes = remaining.Minutes;
        var seconds = remaining.Seconds;

        return hours > 0
            ? $"{hours} год {minutes} хв {seconds:D2} с"
            : $"{minutes} хв {seconds:D2} с";
    }
}
