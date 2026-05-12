using System.Net;
using System.Text.RegularExpressions;
using WhenBusChernivtsi.Models;

namespace WhenBusChernivtsi.Services;

public static partial class ScheduleParser
{
    public static RouteSchedule ParseRoute(
        string html,
        string displayName,
        DateTimeOffset updatedAt,
        string directionFilter = "")
    {
        var lines = ExtractTextLines(html);
        var routeName = lines.FirstOrDefault(line => line.Contains(displayName, StringComparison.OrdinalIgnoreCase)) ?? displayName;
        var workdays = ParseDayBlock(lines, "Будні", directionFilter);
        var weekends = ParseDayBlock(lines, "Вихідні", directionFilter);

        return new RouteSchedule(
            displayName,
            workdays,
            weekends,
            updatedAt);
    }

    public static IReadOnlyList<RouteOption> ParseRouteCatalog(string html)
    {
        var result = new Dictionary<string, RouteOption>(StringComparer.OrdinalIgnoreCase);
        var sortOrder = 0;

        foreach (Match match in RouteLinkRegex().Matches(html))
        {
            var url = WebUtility.HtmlDecode(match.Groups["url"].Value);
            var type = WebUtility.HtmlDecode(match.Groups["type"].Value);
            var number = NormalizeRouteNumber(WebUtility.HtmlDecode(match.Groups["number"].Value));
            var id = BuildRouteId(type, number);

            if (result.ContainsKey(id))
            {
                continue;
            }

            result[id] = new RouteOption(
                id,
                number,
                $"{type} {number}",
                type,
                url,
                sortOrder++ * 100);
        }

        return result.Values.OrderBy(route => route.SortOrder).ToArray();
    }

    public static IReadOnlyList<RouteOption> DiscoverRouteVariants(string html, RouteOption baseRoute)
    {
        var variants = new Dictionary<string, RouteOption>(StringComparer.OrdinalIgnoreCase);
        var order = baseRoute.SortOrder + 1;
        var lines = ExtractTextLines(html);

        for (var lineIndex = 0; lineIndex < lines.Count; lineIndex++)
        {
            var line = lines[lineIndex];
            if (!line.Contains("Перелік зупинок маршруту", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var match = StopListRouteRegex().Match(line);
            if (!match.Success)
            {
                continue;
            }

            var number = NormalizeRouteNumber(WebUtility.HtmlDecode(match.Groups["number"].Value));
            if (number.Equals(baseRoute.Number, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var directionName = NormalizeDirection(WebUtility.HtmlDecode(match.Groups["direction"].Value));
            var filter = ExtractVariantFilter(lines, lineIndex) ?? ExtractVariantFilter(directionName);
            var id = BuildRouteId(baseRoute.VehicleType, number);

            variants[id] = baseRoute with
            {
                Id = id,
                Number = number,
                DisplayName = $"{baseRoute.VehicleType} {number}",
                SortOrder = order++,
                DirectionFilter = filter
            };
        }

        return variants.Values.ToArray();
    }

    private static IReadOnlyList<DirectionSchedule> ParseDayBlock(
        IReadOnlyList<string> lines,
        string header,
        string directionFilter)
    {
        var start = FindLine(lines, header);
        if (start < 0)
        {
            return [];
        }

        var end = lines.Count;
        for (var i = start + 1; i < lines.Count; i++)
        {
            if (lines[i].Contains("Будні", StringComparison.OrdinalIgnoreCase)
                || lines[i].Contains("Вихідні", StringComparison.OrdinalIgnoreCase)
                || lines[i].Contains("Перелік зупинок", StringComparison.OrdinalIgnoreCase))
            {
                end = i;
                break;
            }
        }

        var result = new List<DirectionSchedule>();
        string? currentName = null;
        var currentTimes = new List<TimeOnly>();

        for (var i = start + 1; i < end; i++)
        {
            var line = lines[i];

            if (TimeLineRegex().IsMatch(line))
            {
                foreach (Match timeMatch in TimeRegex().Matches(line))
                {
                    if (TimeOnly.TryParse(timeMatch.Value, out var time))
                    {
                        currentTimes.Add(time);
                    }
                }

                continue;
            }

            if (LooksLikeDirection(line) || LooksLikeScheduleDirection(line))
            {
                AddCurrent();
                currentName = NormalizeDirection(line);
            }
        }

        AddCurrent();
        return ApplyDirectionFilter(result, directionFilter);

        void AddCurrent()
        {
            if (!string.IsNullOrWhiteSpace(currentName) && currentTimes.Count > 0)
            {
                result.Add(new DirectionSchedule(currentName, currentTimes.Order().ToArray()));
            }

            currentTimes = [];
        }
    }

    private static int FindLine(IReadOnlyList<string> lines, string value)
    {
        for (var i = 0; i < lines.Count; i++)
        {
            if (lines[i].Contains(value, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return -1;
    }

    private static IReadOnlyList<string> ExtractTextLines(string html)
    {
        var text = ScriptStyleRegex().Replace(html, " ");
        text = BlockEndRegex().Replace(text, "\n");
        text = BreakRegex().Replace(text, "\n");
        text = TagRegex().Replace(text, " ");
        text = WebUtility.HtmlDecode(text);
        text = WhitespaceRegex().Replace(text, " ");

        return text
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(line => line.Trim())
            .Where(line => line.Length > 0)
            .ToArray();
    }

    private static bool LooksLikeDirection(string line)
    {
        return line.Contains("вул.", StringComparison.OrdinalIgnoreCase)
            || line.Contains("від", StringComparison.OrdinalIgnoreCase)
            || line.Contains('-')
            || line.Contains('—')
            || line.Contains('–');
    }

    private static bool LooksLikeScheduleDirection(string line)
    {
        return !line.Contains("Будні", StringComparison.OrdinalIgnoreCase)
            && !line.Contains("Вихідні", StringComparison.OrdinalIgnoreCase)
            && !line.Contains("Перелік зупинок", StringComparison.OrdinalIgnoreCase)
            && !line.Contains("Email:", StringComparison.OrdinalIgnoreCase)
            && !line.Contains("Служба контролю", StringComparison.OrdinalIgnoreCase)
            && !line.Contains("Звернення громадян", StringComparison.OrdinalIgnoreCase)
            && !line.Contains("Приймальня", StringComparison.OrdinalIgnoreCase)
            && line.Any(char.IsLetter);
    }

    private static string NormalizeDirection(string line)
    {
        return WhitespaceRegex().Replace(line.Replace("–", "—"), " ").Trim();
    }

    private static string NormalizeRouteNumber(string number)
    {
        return number.Replace("№", string.Empty).Replace(" ", string.Empty).Trim().ToUpperInvariant();
    }

    private static string BuildRouteId(string vehicleType, string number)
    {
        var prefix = vehicleType.Contains("Тролейбус", StringComparison.OrdinalIgnoreCase) ? "trolleybus" : "bus";
        return $"{prefix}-{number.ToLowerInvariant()}";
    }

    private static string ExtractVariantFilter(string directionName)
    {
        var parts = SplitDirectionTerminals(directionName);
        if (parts.Length >= 2)
        {
            return parts[0].Contains("Садова", StringComparison.OrdinalIgnoreCase) ? parts[1] : parts[0];
        }

        return directionName;
    }

    private static string[] SplitDirectionTerminals(string directionName)
    {
        var normalized = directionName.Replace("–", "—").Trim();
        if (normalized.Contains('—'))
        {
            return normalized
                .Split('—', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        }

        return normalized
            .Split(" - ", StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
    }

    private static string? ExtractVariantFilter(IReadOnlyList<string> lines, int stopListHeaderIndex)
    {
        for (var i = stopListHeaderIndex + 1; i < lines.Count; i++)
        {
            var line = NormalizeDirection(lines[i]);
            if (line.Contains("Перелік зупинок маршруту", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            if (LooksLikeDirection(line))
            {
                return ExtractVariantFilter(line);
            }
        }

        return null;
    }

    private static IReadOnlyList<DirectionSchedule> ApplyDirectionFilter(
        IReadOnlyList<DirectionSchedule> directions,
        string directionFilter)
    {
        if (string.IsNullOrWhiteSpace(directionFilter))
        {
            return directions;
        }

        return directions
            .Where(direction => direction.Name.Contains(directionFilter, StringComparison.OrdinalIgnoreCase))
            .ToArray();
    }

    [GeneratedRegex(@"<script\b[^>]*>.*?</script>|<style\b[^>]*>.*?</style>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex ScriptStyleRegex();

    [GeneratedRegex(@"</(p|div|li|h[1-6]|tr|table|section|article)>", RegexOptions.IgnoreCase)]
    private static partial Regex BlockEndRegex();

    [GeneratedRegex(@"<br\s*/?>", RegexOptions.IgnoreCase)]
    private static partial Regex BreakRegex();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex TagRegex();

    [GeneratedRegex(@"[ \t\r\f\v]+")]
    private static partial Regex WhitespaceRegex();

    [GeneratedRegex(@"\b\d{1,2}:\d{2}\b")]
    private static partial Regex TimeRegex();

    [GeneratedRegex(@"^\s*\d{1,2}:\d{2}")]
    private static partial Regex TimeLineRegex();

    [GeneratedRegex("""<a\b[^>]*href=["'](?<url>https://trolleybus\.cv\.ua/[^"']+)["'][^>]*>\s*(?<type>Автобус|Тролейбус)\s*№\s*(?<number>[0-9А-Яа-яA-Za-z]+)\s*</a>""", RegexOptions.IgnoreCase)]
    private static partial Regex RouteLinkRegex();

    [GeneratedRegex(@"Перелік\s+зупинок\s+маршруту\s+№?\s*(?<number>\d+\s*[А-ЯA-Z]?)\s*[“""](?<direction>[^”""]+)[”""]", RegexOptions.IgnoreCase)]
    private static partial Regex StopListRouteRegex();
}
