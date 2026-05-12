using SQLite;

namespace WhenBusChernivtsi.Data;

[Table("routes")]
public sealed class TransitRouteEntity
{
    [PrimaryKey]
    public string Id { get; set; } = string.Empty;

    [Indexed]
    public string Number { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string VehicleType { get; set; } = string.Empty;

    public string SourceUrl { get; set; } = string.Empty;

    public string DirectionFilter { get; set; } = string.Empty;

    public int SortOrder { get; set; }
}
