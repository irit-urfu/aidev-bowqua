using TravelItineraryPlanner.Backend.RouteSettings;
using System.Globalization;

namespace TravelItineraryPlanner.Backend.Trips;

public record Trip(string? Id, string Name, string City, string Mode, string[] Categories, Day[] Days)
{
    public bool Complete => Days.All(day => day.Paths != null);
}

public record Settings(string City, string Mode, string[] Categories, string[] Times, string Days)
{
    public Dictionary<string,string> Errors()
    {
        var fields = new Dictionary<string,string>();
        if (!Catalog.Cities.ContainsKey(City)) fields["city"] = "Выберите город из списка";
        decimal.TryParse(Days,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var number);
        var errors = RouteSettingsValidator.Validate(number,Categories);
        if (errors.Contains(RouteSettingsError.InvalidDayCount) || Days.Contains('.'))
            fields["days"] = "Количество дней должно быть от 1 до 14";
        if (errors.Contains(RouteSettingsError.MissingCategories) || Categories.Any(c => !Catalog.Categories.ContainsKey(c)))
            fields["categories"] = "Выберите хотя бы одну категорию";
        if (Mode is not ("walk" or "car")) fields["mode"] = "Выберите способ передвижения";
        if (Times.Length != number || Times.Any(t => !TimeOnly.TryParseExact(t,"HH:mm",CultureInfo.InvariantCulture,
            DateTimeStyles.None,out _))) fields["times"] = "Укажите время каждого дня в формате ЧЧ:ММ";
        return fields;
    }
}

public static class Planner
{
    public static Trip Generate(Settings settings, bool available)
    {
        var count = settings.Times.Length;
        var places = Catalog.Places.Where(p => p.City == settings.City && p.Categories.Intersect(settings.Categories).Any())
            .OrderBy(p => p.Id,StringComparer.Ordinal).Take(5*count).ToArray();
        var days = new Day[count];
        var offset = 0;
        for (var i = 0; i < count; i++)
        {
            var size = places.Length/count + (i < places.Length%count ? 1 : 0);
            days[i] = Network.Calculate(new(settings.Times[i],places[offset..(offset+size)],null,true),settings.Mode,available);
            offset += size;
        }
        return new(null,Catalog.Cities[settings.City].Split(',')[0]+" · "+string.Join(", ",
            settings.Categories.Select(c => Catalog.Categories[c])),settings.City,settings.Mode,settings.Categories,days);
    }

    public static (Trip Trip, string? Error) Change(Trip trip, int index, string op, string id, bool available)
    {
        if ((uint)index >= trip.Days.Length) return (trip,"Выберите день");
        var day = trip.Days[index];
        var places = day.Places.ToList();
        var position = places.FindIndex(x => x.Id == id);
        if (op == "add")
        {
            var place = Catalog.Places.FirstOrDefault(p => p.City == trip.City && p.Id == id);
            if (place == null) return (trip,"Достопримечательность не относится к выбранному городу");
            if (trip.Days.Any(d => d.Places.Any(p => p.Id == id))) return (trip,"Достопримечательность уже добавлена");
            if (places.Count >= 5) return (trip,"В одном дне может быть не более 5 достопримечательностей");
            places.Add(place);
        }
        else
        {
            if (position < 0) return (trip,"Выберите посещение");
            if (op == "remove") places.RemoveAt(position);
            else
            {
                var next = position + (op == "up" ? -1 : 1);
                if ((uint)next >= places.Count) return (trip,"Нельзя переместить дальше");
                (places[position],places[next]) = (places[next],places[position]);
            }
        }
        var days = trip.Days.ToArray();
        days[index] = Network.Calculate(new(day.Start,places.ToArray(),null),trip.Mode,available);
        return (trip with { Days = days },null);
    }
}
