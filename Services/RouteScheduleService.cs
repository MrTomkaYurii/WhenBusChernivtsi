using WhenBusChernivtsi.Data;
using WhenBusChernivtsi.Models;

namespace WhenBusChernivtsi.Services;

public sealed class RouteScheduleService
{
    private const string CatalogUrl = "https://trolleybus.cv.ua/clock/";
    private const string CatalogSyncKey = "catalog";

    private readonly HttpClient _httpClient = new();
    private readonly TransitDatabase _database = new();

    public async Task<IReadOnlyList<RouteOption>> GetRoutesAsync(bool forceRefresh = false, CancellationToken cancellationToken = default)
    {
        await SyncCatalogIfNeededAsync(forceRefresh, cancellationToken);

        var routes = await _database.GetRoutesAsync();
        return routes.Select(route => new RouteOption(
            route.Id,
            route.Number,
            route.DisplayName,
            route.VehicleType,
            route.SourceUrl,
            route.SortOrder,
            route.DirectionFilter)).ToArray();
    }

    public async Task<RouteSchedule?> GetScheduleAsync(
        string routeId,
        bool forceRefresh = false,
        CancellationToken cancellationToken = default)
    {
        await SyncCatalogIfNeededAsync(forceRefresh: false, cancellationToken);

        var cached = await _database.GetScheduleAsync(routeId);
        var syncState = await _database.GetSyncStateAsync(TransitDatabase.RouteSyncKey(routeId));
        if (!forceRefresh && cached is not null && IsSyncedForCurrentServiceDay(syncState))
        {
            return cached;
        }

        var route = await _database.GetRouteAsync(routeId);
        if (route is null)
        {
            return cached;
        }

        var html = await _httpClient.GetStringAsync(route.SourceUrl, cancellationToken);
        var schedule = ScheduleParser.ParseRoute(html, route.DisplayName, DateTimeOffset.Now, route.DirectionFilter);
        await _database.SaveScheduleAsync(routeId, schedule);
        await _database.SetSyncedForServiceDateAsync(TransitDatabase.RouteSyncKey(routeId), GetCurrentServiceDate());

        return schedule;
    }

    private async Task SyncCatalogIfNeededAsync(bool forceRefresh, CancellationToken cancellationToken)
    {
        var syncState = await _database.GetSyncStateAsync(CatalogSyncKey);
        var hasRoutes = (await _database.GetRoutesAsync()).Count > 0;

        if (!forceRefresh && hasRoutes && IsSyncedForCurrentServiceDay(syncState))
        {
            return;
        }

        var html = await _httpClient.GetStringAsync(CatalogUrl, cancellationToken);
        var catalogRoutes = ScheduleParser.ParseRouteCatalog(html).ToList();
        var routes = new List<RouteOption>();

        foreach (var route in catalogRoutes)
        {
            var routeHtml = await _httpClient.GetStringAsync(route.SourceUrl, cancellationToken);
            var variants = ScheduleParser.DiscoverRouteVariants(routeHtml, route);

            if (variants.Count > 0)
            {
                routes.AddRange(variants);
            }
            else
            {
                routes.Add(route);
            }
        }

        var routeEntities = routes
            .GroupBy(route => route.Id, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.OrderBy(route => route.DirectionFilter.Length).First())
            .OrderBy(route => route.SortOrder)
            .Select(route => new TransitRouteEntity
            {
                Id = route.Id,
                Number = route.Number,
                DisplayName = route.DisplayName,
                VehicleType = route.VehicleType,
                SourceUrl = route.SourceUrl,
                DirectionFilter = route.DirectionFilter,
                SortOrder = route.SortOrder
            });

        await _database.ReplaceRoutesAsync(routeEntities);
        await _database.SetSyncedForServiceDateAsync(CatalogSyncKey, GetCurrentServiceDate());
    }

    private static bool IsSyncedForCurrentServiceDay(SyncStateEntity? state)
    {
        return state?.SyncedDate == GetCurrentServiceDate().ToString("yyyy-MM-dd");
    }

    private static DateOnly GetCurrentServiceDate()
    {
        var now = DateTime.Now;
        var serviceDate = now.TimeOfDay < TimeSpan.FromHours(5) ? now.Date.AddDays(-1) : now.Date;
        return DateOnly.FromDateTime(serviceDate);
    }
}
