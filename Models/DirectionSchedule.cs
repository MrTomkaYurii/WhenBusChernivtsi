namespace WhenBusChernivtsi.Models;

public sealed record DirectionSchedule(string Name, IReadOnlyList<TimeOnly> Departures)
{
    public string StartName => SplitTerminals(Name).Start;

    public string EndName => SplitTerminals(Name).End;

    public string ShortName => StartName;

    public static bool TrySplitTerminals(string name, out string start, out string end)
    {
        var terminals = SplitTerminals(name);
        start = terminals.Start;
        end = terminals.End;

        return !string.Equals(start, end, StringComparison.OrdinalIgnoreCase);
    }

    private static (string Start, string End) SplitTerminals(string name)
    {
        var normalized = name.Replace("–", "—").Trim();
        var emDashIndex = normalized.IndexOf('—');
        if (emDashIndex >= 0)
        {
            return (
                CleanupTerminal(normalized[..emDashIndex]),
                CleanupTerminal(normalized[(emDashIndex + 1)..]));
        }

        var spacedHyphenIndex = FindSpacedHyphen(normalized);
        if (spacedHyphenIndex >= 0)
        {
            return (
                CleanupTerminal(normalized[..spacedHyphenIndex]),
                CleanupTerminal(normalized[(spacedHyphenIndex + 1)..]));
        }

        return (CleanupTerminal(normalized), CleanupTerminal(normalized));
    }

    private static int FindSpacedHyphen(string value)
    {
        for (var i = 0; i < value.Length; i++)
        {
            if (value[i] != '-')
            {
                continue;
            }

            var hasSpaceBefore = i > 0 && char.IsWhiteSpace(value[i - 1]);
            var hasSpaceAfter = i + 1 < value.Length && char.IsWhiteSpace(value[i + 1]);
            if (hasSpaceBefore || hasSpaceAfter)
            {
                return i;
            }
        }

        return -1;
    }

    private static string CleanupTerminal(string value)
    {
        return value.Trim().Trim('-', '—').Trim();
    }
}
