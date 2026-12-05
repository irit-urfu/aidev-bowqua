using NUnit.Framework;
using TravelItineraryPlanner.Backend.RouteSettings;

namespace TravelItineraryPlanner.Backend.Tests;

public class RouteSettingsValidatorTests
{
    private static readonly decimal[] InvalidDayCounts =
        [0m, 15m, 1.5m, 1.0000000000000000000000000001m];

    [Test]
    public void AcceptsThreeDaysWithTwoCategories()
    {
        var errors = RouteSettingsValidator.Validate(3m, ["museum", "park"]);

        Assert.That(errors, Is.Empty);
    }

    [TestCase(1)]
    [TestCase(14)]
    public void AcceptsBoundaryDayCount(int dayCount)
    {
        var errors = RouteSettingsValidator.Validate(dayCount, ["museum"]);

        Assert.That(errors, Is.Empty);
    }

    [TestCaseSource(nameof(InvalidDayCounts))]
    public void RejectsInvalidDayCount(decimal dayCount)
    {
        var errors = RouteSettingsValidator.Validate(dayCount, ["museum"]);

        Assert.That(errors, Is.EqualTo(new[] { RouteSettingsError.InvalidDayCount }));
    }

    [Test]
    public void RejectsEmptyCategories()
    {
        var errors = RouteSettingsValidator.Validate(3m, []);

        Assert.That(errors, Is.EqualTo(new[] { RouteSettingsError.MissingCategories }));
    }

    [Test]
    public void ReportsBothErrorsInFieldOrder()
    {
        var errors = RouteSettingsValidator.Validate(0m, []);

        RouteSettingsError[] expected =
            [RouteSettingsError.InvalidDayCount, RouteSettingsError.MissingCategories];
        Assert.That(errors, Is.EqualTo(expected));
    }
}
