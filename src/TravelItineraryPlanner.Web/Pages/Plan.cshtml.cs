using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Caching.Memory;
using TravelItineraryPlanner.Backend.Trips;

namespace TravelItineraryPlanner.Web.Pages;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PlanModel(TripStore store, IMemoryCache cache, ILogger<PlanModel> logger,
    Func<string,bool> available) : PageModel
{
    private sealed class Workspace
    {
        public Trip? Current;
        public Trip? Original;
    }

    private const string Missing = "Маршрут не найден или недоступен";
    private const string PathError = "Не удалось рассчитать путь";
    private string Owner => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public IActionResult OnPostTrip()
    {
        var session = User.FindFirstValue(ClaimTypes.Sid);
        if (session == null) return Challenge();
        var tab = Request.Form["tab"].ToString();
        if (tab.Length > 0 && !Guid.TryParseExact(tab,"D",out _)) return BadRequest();
        Workspace state;
        lock (cache)
        {
            state = cache.GetOrCreate("trip:"+session+":"+tab, entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(8);
                return new Workspace();
            })!;
        }
        lock (state) return new JsonResult(Execute(state,Request.Form));
    }

    private void Record(string type, string? id = null)
    {
        try { store.Log(Owner,type,id); }
        catch (SqliteException)
        {
            logger.LogWarning("{event_type} {occurred_at_utc} {user_id} {route_id}",type,DateTime.UtcNow.ToString("O"),Owner,id);
        }
    }

    private object Execute(Workspace state, IFormCollection form)
    {
        string Field(string key) => form[key].ToString();
        string[] Values(string key) => Field(key).Split(',',StringSplitOptions.RemoveEmptyEntries);
        object ViewTrip(string? error = null) => new { trip = state.Current, editing = state.Original != null, error };
        var current = state.Current;
        var op = Field("op");
        switch (op)
        {
            case "new":
                state.Original = state.Current = null;
                Record("planning_started");
                return ViewTrip();
            case "generate":
                if (current?.Id != null || state.Original != null) return ViewTrip("Начните новый маршрут");
                var settings = new Settings(Field("city"),Field("mode"),Values("categories").Distinct().ToArray(),
                    Field("times").Split(','),Field("days"));
                var fields = settings.Errors();
                if (fields.Count != 0) return new { fields };
                if (!available("catalog"))
                {
                    Record("generation_failed");
                    return new { error = "Не удалось построить маршрут" };
                }
                var result = Planner.Generate(settings,available("paths"));
                if (result.Days.All(d => d.Places.Length == 0))
                {
                    state.Current = null;
                    Record("generation_failed");
                    return ViewTrip("По выбранным параметрам достопримечательности не найдены");
                }
                state.Current = result;
                Record(result.Complete ? "generation_succeeded" : "generation_failed");
                Record("route_viewed");
                return ViewTrip(result.Complete ? null : PathError);
            case "list":
            case "preview":
            case "open":
                try
                {
                    if (op == "list") return new { items = store.Read(Owner).Select(t =>
                        new { t.Id, t.Name, t.City, t.Categories, count = t.Days.Length }) };
                    var found = store.Read(Owner,Field("id")).SingleOrDefault();
                    if (found == null) return new { error = Missing };
                    if (op == "preview")
                    {
                        var days = found.Days.Select(d => new
                        {
                            d.Start, places = d.Places.Select(p => p.Name), d.Minutes
                        });
                        return new { preview = new { found.Mode, days } };
                    }
                    state.Current = found;
                    state.Original = null;
                    Record("route_reopened",found.Id);
                    return ViewTrip();
                }
                catch (Exception ex) when (ex is SqliteException or System.Text.Json.JsonException)
                {
                    var message = op switch
                    {
                        "list" => "Не удалось загрузить маршруты",
                        "preview" => "Не удалось загрузить предпросмотр",
                        _ => Missing
                    };
                    return new { error = message };
                }
        }
        if (current == null) return new { error = Missing };
        switch (op)
        {
            case "edit":
                state.Original ??= current;
                break;
            case "cancel":
                state.Current = state.Original ?? current;
                state.Original = null;
                break;
            case "retry":
                if (current.Complete) return ViewTrip();
                state.Current = current with { Days = current.Days.Select(d =>
                    d.Paths == null ? Network.Calculate(d,current.Mode,available("paths")) : d).ToArray() };
                if (state.Original == null && state.Current.Complete)
                {
                    Record("generation_succeeded");
                    Record("route_viewed");
                }
                break;
            case "search" when state.Original != null:
                return new { items = Catalog.Search(current.City,Field("q").Trim()) };
            case "add" or "remove" or "up" or "down" when state.Original != null:
                int.TryParse(Field("day"),out var day);
                var (updated,error) = Planner.Change(current,day-1,op,Field("place"),available("paths"));
                state.Current = updated;
                if (error != null) return ViewTrip(error);
                break;
            case "save":
                if (!current.Complete) return ViewTrip(PathError);
                if (current.Days.All(d => d.Places.Length == 0)) return ViewTrip("Добавьте хотя бы одно место");
                if (current.Id != null && state.Original == null) return ViewTrip("Сначала откройте редактирование");
                try
                {
                    state.Current = store.Save(Owner,current);
                    state.Original = null;
                }
                catch (Exception ex) when (ex is SqliteException or InvalidOperationException)
                {
                    Record("route_save_failed",current.Id);
                    return ViewTrip("Не удалось сохранить маршрут. Попробуйте ещё раз");
                }
                break;
            default: return ViewTrip("Недоступное действие");
        }
        return ViewTrip(state.Current!.Complete ? null : PathError);
    }
}
