using Microsoft.AspNetCore.Authentication.Cookies;
using TravelItineraryPlanner.Backend.Accounts;
using TravelItineraryPlanner.Backend.Trips;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection.Extensions;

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
        builder.WebHost.ConfigureKestrel(server => server.ConfigureHttpsDefaults(https =>
            https.SslProtocols = System.Security.Authentication.SslProtocols.Tls12 |
                System.Security.Authentication.SslProtocols.Tls13));

        var databasePath = builder.Configuration["Accounts:DatabasePath"] ?? ".local/accounts.db";
        var fullPath = Path.Combine(builder.Environment.ContentRootPath, databasePath);
        builder.Services.AddSingleton(_ => new AccountService(fullPath));
        builder.Services.AddSingleton(_ => new TripStore(fullPath));
        builder.Services.AddMemoryCache();
        builder.Services.TryAddSingleton<Func<string,bool>>(_ => _ => true);
        if (builder.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("LocalKeys"))
            builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
        builder.Services.AddRazorPages(options => options.Conventions.AuthorizePage("/Plan"))
            .AddCookieTempDataProvider(options => options.Cookie.SecurePolicy = CookieSecurePolicy.Always);
        builder.Services.AddAntiforgery(options => options.Cookie.SecurePolicy = CookieSecurePolicy.Always);
        builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.LoginPath = "/login";
                options.Cookie.Name = "bowqua.session";
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.ExpireTimeSpan = TimeSpan.FromHours(8);
                options.SlidingExpiration = false;
            });

        var app = builder.Build();
        app.UseHttpsRedirection();
        app.UseStaticFiles();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapGet("/", () => Results.Redirect("/login"));
        app.MapRazorPages();
        return app;
    }
}
