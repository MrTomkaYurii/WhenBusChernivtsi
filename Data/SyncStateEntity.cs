using SQLite;

namespace WhenBusChernivtsi.Data;

[Table("sync_state")]
public sealed class SyncStateEntity
{
    [PrimaryKey]
    public string Key { get; set; } = string.Empty;

    public string SyncedDate { get; set; } = string.Empty;

    public string SyncedAt { get; set; } = string.Empty;
}
