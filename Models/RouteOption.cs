namespace WhenBusChernivtsi.Models;

public sealed record RouteOption(
    string Id,
    string Number,
    string DisplayName,
    string VehicleType,
    string SourceUrl,
    int SortOrder,
    string DirectionFilter = "");
