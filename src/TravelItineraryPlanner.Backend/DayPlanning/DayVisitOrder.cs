namespace TravelItineraryPlanner.Backend.DayPlanning;

public static class DayVisitOrder
{
    public static IReadOnlyList<string>? ForGeneration(
        IReadOnlyList<string> visitIds,
        IReadOnlyDictionary<(string From, string To), int?> travelSeconds)
    {
        throw new NotImplementedException();
    }

    public static IReadOnlyList<string> ForEditing(IReadOnlyList<string> visitIds)
    {
        throw new NotImplementedException();
    }
}
