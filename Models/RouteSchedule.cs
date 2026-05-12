namespace WhenBusChernivtsi.Models;

public sealed record RouteSchedule(
    string RouteName,
    IReadOnlyList<DirectionSchedule> Workdays,
    IReadOnlyList<DirectionSchedule> Weekends,
    DateTimeOffset UpdatedAt)
{
    public IReadOnlyList<DirectionSchedule> ForDate(DateTime date)
    {
        return date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ? Weekends : Workdays;
    }
}
