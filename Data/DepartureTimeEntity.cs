using SQLite;

namespace WhenBusChernivtsi.Data;

[Table("departure_times")]
public sealed class DepartureTimeEntity
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int DirectionId { get; set; }

    public string Time { get; set; } = string.Empty;

    public int Position { get; set; }
}
