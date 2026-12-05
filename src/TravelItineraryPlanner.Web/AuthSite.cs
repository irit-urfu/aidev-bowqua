namespace TravelItineraryPlanner.Web;

public static class AuthSite
{
    public static WebApplication Build(string[] args, Action<WebApplicationBuilder>? configure = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            Args = args,
            ApplicationName = typeof(AuthSite).Assembly.GetName().Name
        });
        configure?.Invoke(builder);

        var app = builder.Build();
        app.MapFallback(() => Results.StatusCode(StatusCodes.Status501NotImplemented));
        return app;
    }
}
