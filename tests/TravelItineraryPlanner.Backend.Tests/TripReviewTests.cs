using NUnit.Framework;

namespace TravelItineraryPlanner.Backend.Tests;

public sealed partial class AuthHttpTests
{
    [Test]
    public async Task TwoTabsSaveOnlyTheirOwnDraft()
    {
        using var browser = await Enter();
        var a = "tab="+Guid.NewGuid();
        var b = "tab="+Guid.NewGuid();
        const string settings = "&days=1&times=09:00&mode=walk&categories=museum&city=";
        await Call(browser,"generate",a+settings+"spb");
        await Call(browser,"generate",b+settings+"ekb");
        Assert.That((await Call(browser,"save",a))["trip"]!["city"]!.ToString(),Is.EqualTo("spb"));
        Assert.That((await Call(browser,"save",b))["trip"]!["city"]!.ToString(),Is.EqualTo("ekb"));
    }

    [Test]
    public async Task FifthPlaceAndGeometryAfterMove()
    {
        using var browser = await Enter();
        await Make(browser,1);
        await Call(browser,"edit");
        await Call(browser,"remove","day=1&place=s5");
        var added = await Call(browser,"add","day=1&place=s7");
        Assert.That(Ids(added), Has.Length.EqualTo(5));
        Assert.That(Ids(added).Last(),Is.EqualTo("s7"));
        var moved = await Call(browser,"up","day=1&place=s7");
        var day = Days(moved)[0]!;
        Assert.That(Ids(moved)[3],Is.EqualTo("s7"));
        for (var i=0; i<4; i++)
        {
            var points = day["paths"]![i]!["points"]!.AsArray();
            foreach (var coord in new[]{"lat","lon"})
            {
                Assert.That(points.First()![coord]!.ToString(),Is.EqualTo(day["places"]![i]![coord]!.ToString()));
                Assert.That(points.Last()![coord]!.ToString(),Is.EqualTo(day["places"]![i+1]![coord]!.ToString()));
            }
        }
    }
}
