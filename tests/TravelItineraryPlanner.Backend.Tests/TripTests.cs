using System.Net;
using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;
using NUnit.Framework;

namespace TravelItineraryPlanner.Backend.Tests;

public sealed partial class AuthHttpTests
{
    private string? unavailable;
    private const string TripUrl = "/plan?handler=Trip";

    private async Task<FakeBrowser> Enter(string email = Email, bool register = true)
    {
        var client = NewBrowser();
        if (register)
        {
            var form = await client.GetForm("/register");
            AssertRedirect(await client.Submit("/register", email, Password, form.Token), "/login");
        }
        var login = await client.GetForm("/login");
        AssertRedirect(await client.Submit("/login", email, Password, login.Token), "/plan");
        return client;
    }

    private static async Task<JsonNode> Call(FakeBrowser client, string op, string args = "")
    {
        var form = await client.GetForm("/plan");
        var fields = args.Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Split('=', 2)).ToDictionary(x => x[0], x => x[1]);
        fields.Add("op", op);
        fields.Add("__RequestVerificationToken", form.Token);
        using var response = await client.Send(HttpMethod.Post, TripUrl, new FormUrlEncodedContent(fields));
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/json"));
        return JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
    }

    private static Task<JsonNode> Make(FakeBrowser client, int count = 3, string cats = "museum,arch",
        string mode = "walk", string city = "spb", string time = "09:00") =>
        Call(client, "generate", $"city={city}&categories={cats}&mode={mode}&days={count}&times=" +
            string.Join(",", Enumerable.Repeat(time, count)));

    private static JsonArray Days(JsonNode result) => result["trip"]!["days"]!.AsArray();
    private static string[] Ids(JsonNode result, int day = 0) =>
        Days(result)[day]!["places"]!.AsArray().Select(p => p!["id"]!.ToString()).ToArray();

    [Test]
    public async Task Settings()
    {
        using var guest = NewBrowser();
        AssertRedirect(await guest.Send(HttpMethod.Post, TripUrl), "/login");
        using var client = await Enter();
        Assert.That((await client.Send(HttpMethod.Post, TripUrl, new FormUrlEncodedContent(
            new Dictionary<string,string>{{"op","save"}}))).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var errors = (await Call(client,"generate","city=Петербург&days=1.5&categories=&mode=walk"))["fields"]!;
        foreach (var key in new[]{"city","days","categories"}) Assert.That(errors[key], Is.Not.Null);
        Assert.That((await Make(client,time:"24:00"))["fields"]!["times"], Is.Not.Null);
        Assert.That((await Make(client,mode:"bus"))["fields"]!["mode"], Is.Not.Null);
        Assert.That(Days(await Make(client,14,time:"23:59"))[13]!["start"]!.ToString(), Is.EqualTo("23:59"));
        Assert.That(Days(await Make(client,1,time:"00:00")), Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Generate()
    {
        using var client = await Enter();
        var result = await Make(client);
        Assert.That(Days(result), Has.Count.EqualTo(3));
        for (var i=0; i<3; i++)
        {
            Assert.That(Ids(result,i), Is.EqualTo(new[] { $"s{2*i+1}", $"s{2*i+2}" }));
            var day = Days(result)[i]!;
            Assert.That(day["start"]!.ToString(), Is.EqualTo("09:00"));
            Assert.That(day["paths"]!.AsArray(), Has.Count.EqualTo(1));
            Assert.That(day["minutes"]!.GetValue<int>(), Is.EqualTo(day["paths"]![0]!["minutes"]!.GetValue<int>()));
            Assert.That(day["paths"]![0]!["points"]!.AsArray().Count, Is.GreaterThanOrEqualTo(2));
        }
        Assert.That(Days(result)[0]!["minutes"]!.GetValue<int>(), Is.EqualTo(12));
        Assert.That(Days(await Make(client,mode:"car"))[0]!["minutes"]!.GetValue<int>(), Is.EqualTo(5));
        Assert.That(Ids(await Make(client,1)), Is.EquivalentTo(new[]{"s1","s2","s3","s4","s5"}));
    }

    [Test]
    public async Task Sparse()
    {
        using var client = await Enter();
        await Make(client);
        var sparse = await Make(client,3,"park");
        Assert.That(Ids(sparse), Is.EqualTo(new[]{"s7"}));
        Assert.That(Ids(sparse,1), Is.Empty);
        Assert.That(Ids(sparse,2), Is.Empty);
        Assert.That((await Make(client,1,"park",city:"ekb"))["error"]!.ToString(),
            Is.EqualTo("По выбранным параметрам достопримечательности не найдены"));
        Assert.That((await Call(client,"save"))["error"], Is.Not.Null);
        await Make(client,3,"park");
        Assert.That((await Call(client,"save"))["trip"]!["id"], Is.Not.Null);
    }

    [Test]
    public async Task Edit()
    {
        using var client = await Enter();
        var before = await Make(client);
        await Call(client,"edit");
        Assert.That((await Call(client,"search","q=с"))["items"]!.AsArray(), Is.Empty);
        var matches = (await Call(client,"search","q=Са"))["items"]!.AsArray();
        Assert.That(matches.Select(p => p!["id"]!.ToString()), Is.EqualTo(new[]{"s2","s7"}));
        var added = await Call(client,"add","day=1&place=s7");
        Assert.That(Ids(added), Is.EqualTo(new[]{"s1","s2","s7"}));
        Assert.That(Days(added)[0]!["minutes"]!.GetValue<int>(), Is.GreaterThan(12));
        Assert.That(Ids(await Call(client,"up","day=1&place=s7")), Is.EqualTo(new[]{"s1","s7","s2"}));
        var removed = await Call(client,"remove","day=1&place=s1");
        Assert.That(Ids(removed), Is.EqualTo(new[]{"s7","s2"}));
        Assert.That(Days(removed)[0]!["paths"]!.AsArray(), Has.Count.EqualTo(1));
        Assert.That(JsonNode.DeepEquals((await Call(client,"cancel"))["trip"],before["trip"]), Is.True);
    }

    [Test]
    public async Task Limits()
    {
        using var client = await Enter();
        await Make(client);
        await Call(client,"edit");
        async Task<string> Add(string id) => (await Call(client,"add","day=1&place="+id))["error"]!.ToString();
        Assert.That(await Add("s4"), Is.EqualTo("Достопримечательность уже добавлена"));
        Assert.That(await Add("e1"), Is.EqualTo("Достопримечательность не относится к выбранному городу"));
        await Call(client,"cancel");
        await Make(client,1);
        await Call(client,"edit");
        Assert.That(await Add("s6"), Is.EqualTo("В одном дне может быть не более 5 достопримечательностей"));
    }

    [Test]
    public async Task Ownership()
    {
        using var owner = await Enter();
        await Make(owner);
        Assert.That((await Call(owner,"list"))["items"]!.AsArray(), Is.Empty);
        var saved = (await Call(owner,"save"))["trip"]!;
        var id = "id="+saved["id"]!;
        Assert.That((await Make(owner))["error"], Is.Not.Null);
        await app.DisposeAsync();
        await StartHost();
        using var other = await Enter("other@example.org");
        Assert.That((await Call(other,"list"))["items"]!.AsArray(), Is.Empty);
        foreach (var key in new[]{id,"id="+Guid.NewGuid()})
        {
            var reply = await Call(other,"open",key);
            Assert.That(reply["error"]!.ToString(), Is.EqualTo("Маршрут не найден или недоступен"));
            Assert.That(reply["trip"], Is.Null);
        }
        using var again = await Enter(register:false);
        Assert.That((await Call(again,"list"))["items"]!.AsArray(), Has.Count.EqualTo(1));
        Assert.That(JsonNode.DeepEquals((await Call(again,"open",id))["trip"],saved), Is.True);
        await Call(again,"edit");
        await Call(again,"remove","day=1&place=s1");
        Assert.That(JsonNode.DeepEquals((await Call(again,"cancel"))["trip"],saved), Is.True);
        await Call(again,"edit");
        await Call(again,"remove","day=1&place=s1");
        await Call(again,"save");
        Assert.That(Ids(await Call(again,"open",id)), Is.EqualTo(new[]{"s2"}));
    }

    [Test]
    public async Task Failures()
    {
        using var client = await Enter();
        await Call(client,"new");
        unavailable = "catalog";
        Assert.That((await Make(client))["error"]!.ToString(), Is.EqualTo("Не удалось построить маршрут"));
        unavailable = "paths";
        var failed = await Make(client);
        Assert.That(failed["error"]!.ToString(), Is.EqualTo("Не удалось рассчитать путь"));
        Assert.That(Ids(failed), Has.Length.EqualTo(2));
        Assert.That(Days(failed)[0]!["minutes"], Is.Null);
        unavailable = null;
        Assert.That(Days(await Call(client,"retry"))[0]!["minutes"]!.GetValue<int>(), Is.EqualTo(12));
        await Call(client,"edit");
        await Call(client,"remove","day=1&place=s1");
        using var db = new SqliteConnection($"Data Source={folder.FullName}/accounts.db;Pooling=False");
        db.Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "ALTER TABLE routes RENAME TO offline";
        cmd.ExecuteNonQuery();
        Assert.That((await Call(client,"list"))["error"]!.ToString(), Is.EqualTo("Не удалось загрузить маршруты"));
        Assert.That((await Call(client,"save"))["error"]!.ToString(), Is.EqualTo("Не удалось сохранить маршрут. Попробуйте ещё раз"));
        cmd.CommandText = "ALTER TABLE offline RENAME TO routes";
        cmd.ExecuteNonQuery();
        var saved = await Call(client,"save");
        Assert.That(Ids(saved), Is.EqualTo(new[]{"s2"}));
        await Call(client,"open","id="+saved["trip"]!["id"]);
        cmd.CommandText = "SELECT event_type, occurred_at_utc, user_id, route_id FROM events";
        using var reader = cmd.ExecuteReader();
        var types = new List<string>();
        while (reader.Read())
        {
            types.Add(reader.GetString(0));
            Assert.That(reader.GetString(1), Does.EndWith("Z"));
            Assert.That(Guid.TryParse(reader.GetString(2),out _), Is.True);
            if (types.Last() is "route_saved" or "route_reopened")
                Assert.That(reader.GetString(3), Is.EqualTo(saved["trip"]!["id"]!.ToString()));
        }
        Assert.That(types.Distinct(), Is.EquivalentTo(new[]{"planning_started","generation_failed","generation_succeeded",
            "route_viewed","route_saved","route_save_failed","route_reopened"}));
        Assert.That(types.Count(x=>x=="route_saved"), Is.EqualTo(1));
    }
}
