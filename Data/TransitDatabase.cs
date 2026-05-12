using WhenBusChernivtsi.Models;
using SQLite;

namespace WhenBusChernivtsi.Data;

public sealed class TransitDatabase
{
    private readonly SQLiteAsyncConnection _connection;
    private bool _initialized;

    public TransitDatabase()
    {
        var path = Path.Combine(FileSystem.AppDataDirectory, "transit.db3");
        _connection = new SQLiteAsyncConnection(path);
    }

    public async Task InitializeAsync()
    {
        if (_initialized)
        {
            return;
        }

        await _connection.CreateTableAsync<TransitRouteEntity>();
        await _connection.CreateTableAsync<TransitDirectionEntity>();
        await _connection.CreateTableAsync<DepartureTimeEntity>();
        await _connection.CreateTableAsync<SyncStateEntity>();
        _initialized = true;
    }

    public async Task<IReadOnlyList<TransitRouteEntity>> GetRoutesAsync()
    {
        await InitializeAsync();
        return await _connection.Table<TransitRouteEntity>()
            .OrderBy(route => route.SortOrder)
            .ToListAsync();
    }

    public async Task<TransitRouteEntity?> GetRouteAsync(string routeId)
    {
        await InitializeAsync();
        return await _connection.FindAsync<TransitRouteEntity>(routeId);
    }

    public async Task ReplaceRoutesAsync(IEnumerable<TransitRouteEntity> routes)
    {
        await InitializeAsync();

        await _connection.DeleteAllAsync<DepartureTimeEntity>();
        await _connection.DeleteAllAsync<TransitDirectionEntity>();
        await _connection.DeleteAllAsync<TransitRouteEntity>();

        foreach (var route in routes)
        {
            await _connection.InsertAsync(route);
        }
    }

    public async Task<RouteSchedule?> GetScheduleAsync(string routeId)
    {
        await InitializeAsync();

        var route = await GetRouteAsync(routeId);
        if (route is null)
        {
            return null;
        }

        var directions = await _connection.Table<TransitDirectionEntity>()
            .Where(direction => direction.RouteId == routeId)
            .OrderBy(direction => direction.DayType)
            .ThenBy(direction => direction.Position)
            .ToListAsync();

        if (directions.Count == 0)
        {
            return null;
        }

        var workdays = await BuildDirectionsAsync(directions.Where(direction => direction.DayType == DayTypes.Workday));
        var weekends = await BuildDirectionsAsync(directions.Where(direction => direction.DayType == DayTypes.Weekend));
        var syncState = await GetSyncStateAsync(RouteSyncKey(routeId));
        var updatedAt = DateTimeOffset.TryParse(syncState?.SyncedAt, out var parsed) ? parsed : DateTimeOffset.Now;

        return new RouteSchedule(route.DisplayName, workdays, weekends, updatedAt);
    }

    public async Task SaveScheduleAsync(string routeId, RouteSchedule schedule)
    {
        await InitializeAsync();

        var oldDirections = await _connection.Table<TransitDirectionEntity>()
            .Where(direction => direction.RouteId == routeId)
            .ToListAsync();

        foreach (var direction in oldDirections)
        {
            await _connection.Table<DepartureTimeEntity>()
                .DeleteAsync(time => time.DirectionId == direction.Id);
        }

        await _connection.Table<TransitDirectionEntity>()
            .DeleteAsync(direction => direction.RouteId == routeId);

        await InsertDirectionsAsync(routeId, DayTypes.Workday, schedule.Workdays);
        await InsertDirectionsAsync(routeId, DayTypes.Weekend, schedule.Weekends);
    }

    public async Task<SyncStateEntity?> GetSyncStateAsync(string key)
    {
        await InitializeAsync();
        return await _connection.FindAsync<SyncStateEntity>(key);
    }

    public async Task SetSyncedForServiceDateAsync(string key, DateOnly serviceDate)
    {
        await InitializeAsync();
        await _connection.InsertOrReplaceAsync(new SyncStateEntity
        {
            Key = key,
            SyncedDate = serviceDate.ToString("yyyy-MM-dd"),
            SyncedAt = DateTimeOffset.Now.ToString("O")
        });
    }

    public static string RouteSyncKey(string routeId)
    {
        return $"route:{routeId}";
    }

    private async Task<IReadOnlyList<DirectionSchedule>> BuildDirectionsAsync(IEnumerable<TransitDirectionEntity> directions)
    {
        var result = new List<DirectionSchedule>();

        foreach (var direction in directions)
        {
            var times = await _connection.Table<DepartureTimeEntity>()
                .Where(time => time.DirectionId == direction.Id)
                .OrderBy(time => time.Position)
                .ToListAsync();

            result.Add(new DirectionSchedule(
                direction.Name,
                times.Select(time => TimeOnly.Parse(time.Time)).ToArray()));
        }

        return result;
    }

    private async Task InsertDirectionsAsync(string routeId, string dayType, IReadOnlyList<DirectionSchedule> directions)
    {
        for (var directionIndex = 0; directionIndex < directions.Count; directionIndex++)
        {
            var direction = directions[directionIndex];
            var entity = new TransitDirectionEntity
            {
                RouteId = routeId,
                Name = direction.Name,
                DayType = dayType,
                Position = directionIndex
            };

            await _connection.InsertAsync(entity);

            var times = direction.Departures.Select((time, index) => new DepartureTimeEntity
            {
                DirectionId = entity.Id,
                Time = time.ToString("HH:mm"),
                Position = index
            });

            await _connection.InsertAllAsync(times);
        }
    }
}
