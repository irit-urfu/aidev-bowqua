namespace TravelItineraryPlanner.Backend.RouteSettings;

public static class RouteSettingsValidator
{
    public static IReadOnlyList<RouteSettingsError> Validate(
        decimal dayCount,
        IReadOnlyCollection<string> categoryIds)
    {
        var errors = new List<RouteSettingsError>(2);

        if (dayCount < 1m || dayCount > 14m || dayCount != decimal.Truncate(dayCount))
        {
            errors.Add(RouteSettingsError.InvalidDayCount);
        }

        if (categoryIds.Count == 0)
        {
            errors.Add(RouteSettingsError.MissingCategories);
        }

        return errors;
    }
}
