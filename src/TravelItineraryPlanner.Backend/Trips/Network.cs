using TravelItineraryPlanner.Backend.DayPlanning;

namespace TravelItineraryPlanner.Backend.Trips;

public record Point(double Lat, double Lon);
public record Leg(int Minutes, Point[] Points);
public record Day(string Start, Place[] Places, Leg[]? Paths, bool Optimize = false)
{
    public int? Minutes => Paths?.Sum(p => p.Minutes);
}

public static class Network
{
    private record Edge(string A, string B, int Walk, int Car);

    // Адмиралтейский проспект, Невский и подходы к площади Искусств.
    // Ноль означает, что режим на этом участке недоступен.
    private static readonly Edge[] Streets =
    [
        new("s1","a",5,2), new("a","s2",7,3), new("a","b",6,3),
        new("b","s3",6,3), new("s3","s4",2,4), new("s4","c",3,2),
        new("c","s5",4,2), new("s5","s6",4,3), new("s6","s4",7,0),
        new("s1","s6",14,6), new("s6","s7",10,5), new("s5","s7",12,5),
        new("e1","d",2,1), new("d","e2",6,4)
    ];

    private static readonly Dictionary<string, Point> Nodes = new(
        Catalog.Places.ToDictionary(p => p.Id, p => new Point(p.Lat,p.Lon)))
    {
        ["a"] = new(59.9368,30.3096), ["b"] = new(59.9359,30.3164),
        ["c"] = new(59.9353,30.3303), ["d"] = new(56.8385,60.6032)
    };

    public static IEnumerable<Point[]> Roads(string city) => Streets
        .Where(e => city == "spb" ? e.A is not ("e1" or "d") : e.A is "e1" or "d")
        .Select(e => new[]{Nodes[e.A],Nodes[e.B]});

    private static Dictionary<string,Leg> From(string source, string mode)
    {
        var best = new Dictionary<string,Leg> { [source] = new(0,[Nodes[source]]) };
        var queue = new PriorityQueue<string,int>();
        queue.Enqueue(source,0);
        while (queue.TryDequeue(out var here, out var cost))
        {
            if (cost != best[here].Minutes) continue;
            foreach (var edge in Streets.Where(e => e.A == here || e.B == here))
            {
                var next = edge.A == here ? edge.B : edge.A;
                var minutes = mode == "walk" ? edge.Walk : edge.Car;
                if (minutes == 0 || best.TryGetValue(next,out var old) && old.Minutes <= cost + minutes)
                    continue;
                best[next] = new(cost + minutes,[..best[here].Points,Nodes[next]]);
                queue.Enqueue(next,cost + minutes);
            }
        }
        return best;
    }

    public static Day Calculate(Day day, string mode, bool available)
    {
        if (day.Places.Length < 2) return day with { Paths = [], Optimize = false };
        if (!available) return day with { Paths = null };

        var places = day.Places.ToDictionary(p => p.Id);
        var ids = places.Keys.ToArray();
        var paths = ids.ToDictionary(id => id, id => From(id,mode));
        var durations = (from a in ids from b in ids where a != b select (a,b))
            .ToDictionary(pair => pair, pair => paths[pair.a].GetValueOrDefault(pair.b)?.Minutes * 60);
        var order = day.Optimize ? DayVisitOrder.ForGeneration(ids,durations) : DayVisitOrder.ForEditing(ids);
        if (order == null) return day with { Paths = null };
        var legs = new List<Leg>();
        for (var i = 1; i < order.Count; i++)
        {
            if (!paths[order[i-1]].TryGetValue(order[i],out var leg)) return day with { Paths = null };
            legs.Add(leg);
        }
        return new(day.Start,order.Select(id => places[id]).ToArray(),legs.ToArray());
    }
}
