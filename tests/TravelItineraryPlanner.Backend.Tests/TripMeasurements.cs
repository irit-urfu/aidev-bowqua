using NUnit.Framework;
using System.Diagnostics;
using System.Text.Json.Nodes;

namespace TravelItineraryPlanner.Backend.Tests;

public sealed partial class AuthHttpTests
{
    [TearDown]
    public void RestoreSources() => unavailable = null;

    [Test]
    public async Task Measurements()
    {
        using var client = await Enter();
        async Task Measure(string name,int limit,Func<Task<JsonNode>> request,Func<JsonNode,bool> valid)
        {
            var samples = new List<double>();
            for (var i=0; i<20; i++)
            {
                var timer = Stopwatch.StartNew();
                var result = await request();
                samples.Add(Math.Round(timer.Elapsed.TotalMilliseconds,2));
                Assert.That(valid(result), Is.True);
            }
            var p95 = samples.Order().ElementAt(18);
            TestContext.Out.WriteLine($"{name} ms [{string.Join(", ",samples)}] p95={p95}");
            Assert.That(p95,Is.LessThanOrEqualTo(limit));
        }

        await Measure("generation",15000,()=>Make(client),r=>Days(r).Count==3);
        await Make(client,1);
        await Call(client,"edit");
        var down = true;
        await Measure("edit",5000,()=>Call(client,(down=!down)?"up":"down","day=1&place=s1"),
            r=>r["error"]==null && Ids(r).Length==5 && Days(r)[0]!["paths"]!.AsArray().Count==4);
        for (var i=0; i<10; i++)
        {
            await Call(client,"new");
            await Make(client);
            await Call(client,"save");
        }
        await Measure("list",2000,()=>Call(client,"list"),r=>r["items"]!.AsArray().Count==10);
        await Call(client,"new");
        unavailable = "catalog";
        await Measure("failure",10000,()=>Make(client),r=>r["error"]?.ToString()=="Не удалось построить маршрут");
    }
}
