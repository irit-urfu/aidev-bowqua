namespace TravelItineraryPlanner.Backend.Trips;

public record Place(string Id, string City, string Name, string Address, string[] Categories,
    double Lat, double Lon, string? Description = null, string? Photo = null);

public static class Catalog
{
    public static readonly Dictionary<string,string> Cities = new()
    {
        ["spb"] = "Санкт-Петербург, Россия", ["ekb"] = "Екатеринбург, Россия"
    };

    public static readonly Dictionary<string,string> Categories = new()
    {
        ["museum"] = "Музеи", ["arch"] = "Архитектура", ["park"] = "Парки"
    };

    public static readonly Place[] Places =
    [
        new("s1","spb","Эрмитаж","Дворцовая площадь, 2",["museum","arch"],59.9404,30.3138,
            "Главный музейный комплекс на Дворцовой площади."),
        new("s2","spb","Исаакиевский собор","Исаакиевская площадь, 4",["arch","museum"],59.9341,30.3059),
        new("s3","spb","Казанский собор","Казанская площадь, 2",["arch"],59.9343,30.3245),
        new("s4","spb","Дом Зингера","Невский проспект, 28",["arch"],59.9354,30.3256),
        new("s5","spb","Русский музей","Инженерная улица, 4",["museum"],59.9387,30.3323),
        new("s6","spb","Спас на Крови","Набережная канала Грибоедова, 2Б",["arch"],59.9401,30.3289),
        new("s7","spb","Летний сад","Набережная Кутузова, 2",["park"],59.9455,30.3356),
        new("e1","ekb","Дом Севастьянова","Проспект Ленина, 35",["arch"],56.8391,60.6058),
        new("e2","ekb","Музей изобразительных искусств","Улица Воеводина, 5",["museum"],56.8355,60.6031)
    ];

    public static IEnumerable<Place> Search(string city, string query) =>
        Places.Where(p => query.Length >= 2 && p.City == city &&
            p.Name.Contains(query,StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => p.Name,StringComparer.OrdinalIgnoreCase).ThenBy(p => p.Id,StringComparer.Ordinal);
}
