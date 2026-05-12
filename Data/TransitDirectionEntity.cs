using SQLite;

namespace WhenBusChernivtsi.Data;

[Table("directions")]
public sealed class TransitDirectionEntity
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public string RouteId { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string DayType { get; set; } = string.Empty;

    public int Position { get; set; }
}
