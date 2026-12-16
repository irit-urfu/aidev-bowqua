using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;
using NUnit.Framework;

namespace TravelItineraryPlanner.Backend.Tests;

public sealed partial class AuthHttpTests
{
    static void ExpectPreviewResponse(JsonNode result, object expected)
    {
        Assert.That(JsonNode.DeepEquals(result, JsonSerializer.SerializeToNode(expected)), Is.True,
            $"Expected {JsonSerializer.Serialize(expected)}, got {result}");
    }

    static object PreviewDay(int minutes, params string[] places) => new { start = "09:00", places, minutes };

    async Task<string> SaveForPreview(FakeBrowser client)
    {
        return (await Call(client, "save"))["trip"]!["id"]!.GetValue<string>();
    }

    [TestCase("walk", 12, 2, 4)]
    [TestCase("car", 5, 4, 3)]
    public async Task PreviewBeforeOpeningAfterLogin(string mode, int first, int second, int third)
    {
        using var owner = await Enter();
        await Make(owner, mode: mode);
        var id = await SaveForPreview(owner);
        using var fresh = await Enter(register: false);
        var days = new[] {
            PreviewDay(first, "Эрмитаж", "Исаакиевский собор"),
            PreviewDay(second, "Казанский собор", "Дом Зингера"),
            PreviewDay(third, "Русский музей", "Спас на Крови")
        };
        ExpectPreviewResponse(await Call(fresh, "preview", $"id={id}"), new { preview = new { mode, days } });
    }

    [TestCase(1)]
    [TestCase(3)]
    [TestCase(14)]
    public async Task PreviewIncludesEveryDayEvenWhenEmpty(int count)
    {
        using var client = await Enter();
        await Make(client, count, cats: "park", time: "23:59");
        var id = await SaveForPreview(client);
        var days = Enumerable.Range(1, count).Select(i => new
        {
            start = "23:59",
            places = i == 1 ? new[] { "Летний сад" } : Array.Empty<string>(),
            minutes = 0
        });
        ExpectPreviewResponse(await Call(client, "preview", $"id={id}"), new { preview = new { mode = "walk", days } });
    }

    [Test]
    public async Task PreviewHidesOtherOwnersRoutesAndMissingIds()
    {
        using var owner = await Enter();
        await Make(owner);
        var id = await SaveForPreview(owner);
        using var other = await Enter($"{Guid.NewGuid():N}@example.test");
        var expected = new { error = "Маршрут не найден или недоступен" };
        foreach (var args in new[] { $"id={id}", $"id={Guid.NewGuid()}" })
            ExpectPreviewResponse(await Call(other, "preview", args), expected);
        foreach (var args in new[] { "id=", "" })
            ExpectPreviewResponse(await Call(owner, "preview", args), expected);
    }

    [Test]
    public async Task PreviewRequiresLoginAndToken()
    {
        using var owner = await Enter();
        await Make(owner);
        var id = await SaveForPreview(owner);
        var fields = new Dictionary<string, string> { ["op"] = "preview", ["id"] = id };
        using var guest = NewBrowser();
        using var redirect = await guest.Send(HttpMethod.Post, TripUrl, new FormUrlEncodedContent(fields));
        AssertRedirect(redirect, "/login");
        using var denied = await owner.Send(HttpMethod.Post, TripUrl, new FormUrlEncodedContent(fields));
        Assert.That((int)denied.StatusCode, Is.EqualTo(400));
    }

    object? PreviewSql(string sql)
    {
        using var db = new SqliteConnection($"Data Source={Path.Combine(folder.FullName, "accounts.db")};Pooling=False");
        db.Open();
        using var command = db.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteScalar();
    }

    [Test]
    public async Task PreviewCanBeRetriedAfterReadFailure()
    {
        using var owner = await Enter();
        await Make(owner, 1, cats: "park");
        var id = await SaveForPreview(owner);
        PreviewSql("ALTER TABLE routes RENAME TO offline");
        try
        {
            ExpectPreviewResponse(await Call(owner, "preview", $"id={id}"),
                new { error = "Не удалось загрузить предпросмотр" });
        }
        finally
        {
            PreviewSql("ALTER TABLE offline RENAME TO routes");
        }
        var days = new[] { PreviewDay(0, "Летний сад") };
        ExpectPreviewResponse(await Call(owner, "preview", $"id={id}"), new { preview = new { mode = "walk", days } });
    }

    [Test]
    public async Task PreviewLeavesEditorCancelAndEventsIntact()
    {
        using var owner = await Enter();
        await Make(owner, 1, cats: "park");
        var b = await SaveForPreview(owner);
        await Call(owner, "new");
        await Make(owner);
        var a = await SaveForPreview(owner);
        await Call(owner, "edit");
        await Call(owner, "down", "day=1&place=s1");
        var events = PreviewSql("SELECT count(*) FROM events");
        var days = new[] { PreviewDay(0, "Летний сад") };
        ExpectPreviewResponse(await Call(owner, "preview", $"id={b}"), new { preview = new { mode = "walk", days } });
        Assert.That(PreviewSql("SELECT count(*) FROM events"), Is.EqualTo(events));
        Assert.That(Ids(await Call(owner, "edit")), Is.EqualTo(new[] { "s2", "s1" }));
        var restored = await Call(owner, "cancel");
        Assert.That(restored["trip"]!["id"]!.GetValue<string>(), Is.EqualTo(a));
        Assert.That(Ids(restored), Is.EqualTo(new[] { "s1", "s2" }));
        const string reopened = "SELECT count(*) FROM events WHERE event_type='route_reopened'";
        Assert.That(PreviewSql(reopened), Is.EqualTo(0));
        await Call(owner, "open", $"id={b}");
        Assert.That(PreviewSql(reopened), Is.EqualTo(1));
        Assert.That(PreviewSql("SELECT route_id FROM events WHERE event_type='route_reopened'"), Is.EqualTo(b));
    }

    [Test]
    public async Task PreviewReadsOnlyCommittedChangesFromAnotherTab()
    {
        using var owner = await Enter();
        await Make(owner);
        var id = await SaveForPreview(owner);
        var tab = $"tab={Guid.NewGuid()}";
        await Call(owner, "open", $"{tab}&id={id}");
        await Call(owner, "edit", tab);
        await Call(owner, "up", $"{tab}&day=1&place=s2");
        async Task<string[]> Places()
        {
            var result = await Call(owner, "preview", $"id={id}");
            Assert.That(result["preview"], Is.Not.Null, result.ToJsonString());
            return result["preview"]!["days"]![0]!["places"]!.Deserialize<string[]>()!;
        }
        Assert.That(await Places(), Is.EqualTo(new[] { "Эрмитаж", "Исаакиевский собор" }));
        await Call(owner, "save", tab);
        Assert.That(await Places(), Is.EqualTo(new[] { "Исаакиевский собор", "Эрмитаж" }));
    }
}
