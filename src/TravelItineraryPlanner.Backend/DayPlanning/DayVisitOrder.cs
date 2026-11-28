namespace TravelItineraryPlanner.Backend.DayPlanning;

public static class DayVisitOrder
{
    private const int MaxVisits = 5;

    public static IReadOnlyList<string>? ForGeneration(
        IReadOnlyList<string> visitIds,
        IReadOnlyDictionary<(string From, string To), int?> travelSeconds)
    {
        ArgumentNullException.ThrowIfNull(travelSeconds);
        var ids = CopyVisitIds(visitIds);
        if (ids.Length < 2)
        {
            return ids;
        }

        Array.Sort(ids, StringComparer.Ordinal);
        CheckDurations(ids, travelSeconds);

        string[]? bestOrder = null;
        var bestSeconds = long.MaxValue;
        var currentOrder = new string[ids.Length];
        var visited = new bool[ids.Length];

        Search(0, 0);
        return bestOrder;

        void Search(int depth, long totalSeconds)
        {
            // Costs cannot decrease, and equal-cost orders arrive in ordinal order.
            if (totalSeconds >= bestSeconds)
            {
                return;
            }

            if (depth == ids.Length)
            {
                bestSeconds = totalSeconds;
                bestOrder = (string[])currentOrder.Clone();
                return;
            }

            for (var index = 0; index < ids.Length; index++)
            {
                if (visited[index])
                {
                    continue;
                }

                var next = ids[index];
                int? segmentSeconds = depth == 0 ? 0 : travelSeconds[(currentOrder[depth - 1], next)];
                if (segmentSeconds is not int seconds)
                {
                    continue;
                }

                visited[index] = true;
                currentOrder[depth] = next;
                Search(depth + 1, totalSeconds + seconds);
                visited[index] = false;
            }
        }
    }

    public static IReadOnlyList<string> ForEditing(IReadOnlyList<string> visitIds)
    {
        return CopyVisitIds(visitIds);
    }

    private static string[] CopyVisitIds(IReadOnlyList<string> visitIds)
    {
        ArgumentNullException.ThrowIfNull(visitIds);
        if (visitIds.Count > MaxVisits)
        {
            throw new ArgumentException("A day can contain at most five visits.", nameof(visitIds));
        }

        var copy = new string[visitIds.Count];
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index < copy.Length; index++)
        {
            var id = visitIds[index];
            if (string.IsNullOrEmpty(id) || !seen.Add(id))
            {
                throw new ArgumentException("Visit identifiers must be non-empty and unique.", nameof(visitIds));
            }

            copy[index] = id;
        }

        return copy;
    }

    private static void CheckDurations(
        IReadOnlyList<string> ids,
        IReadOnlyDictionary<(string From, string To), int?> travelSeconds)
    {
        foreach (var from in ids)
        {
            foreach (var to in ids)
            {
                if (from != to && (!travelSeconds.TryGetValue((from, to), out var seconds) || seconds is < 0))
                {
                    throw new ArgumentException("Each directed pair must have a non-negative duration or null.",
                        nameof(travelSeconds));
                }
            }
        }
    }
}
