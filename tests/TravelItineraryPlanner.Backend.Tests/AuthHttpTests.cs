using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.DataProtection;
using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using NUnit.Framework;
using TravelItineraryPlanner.Web;

namespace TravelItineraryPlanner.Backend.Tests;

public sealed partial class AuthHttpTests
{
    private const string Email = "guest@example.com";
    private const string Password = "First phrase!";
    private DirectoryInfo folder = null!;
    private WebApplication app = null!;

    [SetUp]
    public async Task SetUp()
    {
        folder = Directory.CreateTempSubdirectory("bowqua-auth-http-");
        await StartHost();
    }

    private async Task StartHost()
    {
        app = AuthSite.Build([], builder =>
        {
            builder.WebHost.UseTestServer();
            builder.Services.AddSingleton<Func<string, bool>>(source => name => name != unavailable);
            builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
            builder.Logging.ClearProviders();
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Accounts:DatabasePath"] = Path.Combine(folder.FullName, "accounts.db")
            });
        });
        await app.StartAsync();
    }

    [TearDown]
    public async Task TearDown()
    {
        await app.DisposeAsync();
        folder.Delete(recursive: true);
    }

    [Test]
    public async Task GuestRegistersSignsInAndReachesProtectedPage()
    {
        using var browser = NewBrowser();
        using var root = await browser.Get("/");
        AssertRedirect(root, "/login");
        var login = await browser.GetForm("/login");
        Assert.That(login.Html, Does.Contain("href=\"/register\"").And.Contain("Зарегистрироваться"));

        using var registered = await Register(browser);
        AssertRedirect(registered, "/login");
        Assert.That(SessionCookies(registered), Is.Empty);
        using var guest = await browser.Get("/plan");
        AssertRedirect(guest, "/login");

        login = await browser.GetForm("/login");
        using var signedIn = await browser.Submit("/login", " GUEST@EXAMPLE.COM ", Password, login.Token);
        AssertRedirect(signedIn, "/plan");
        var cookie = SessionCookies(signedIn).Single().ToLowerInvariant();
        Assert.That(cookie, Does.Contain("; secure").And.Contain("; httponly").And.Contain("; samesite=lax"));

        using var page = await browser.Get("/plan");
        Assert.That(page.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(WebUtility.HtmlDecode(await page.Content.ReadAsStringAsync()), Does.Contain("Вход выполнен"));
    }

    [TestCase("guest@example.com", "Other phrase!")]
    [TestCase("unknown@example.com", Password)]
    public async Task InvalidCredentialsShowSameErrorAndGrantNoSession(string email, string password)
    {
        using var registering = NewBrowser();
        using var registered = await Register(registering);
        AssertRedirect(registered, "/login");

        using var visitor = NewBrowser();
        var form = await visitor.GetForm("/login");
        using var rejected = await visitor.Submit("/login", email, password, form.Token);
        Assert.That(rejected.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var html = WebUtility.HtmlDecode(await rejected.Content.ReadAsStringAsync());
        Assert.That(html, Does.Contain("Неверный email или пароль").And.Not.Contain(password));
        Assert.That(SessionCookies(rejected), Is.Empty);
        using var forbidden = await visitor.Get("/plan");
        AssertRedirect(forbidden, "/login");
    }

    [Test]
    public async Task SuccessfulRegistrationShowsConfirmationOnlyOnce()
    {
        using var browser = NewBrowser();
        using var registered = await Register(browser);
        AssertRedirect(registered, "/login");

        var first = await browser.GetForm("/login");
        var second = await browser.GetForm("/login");
        Assert.That(first.Html, Does.Contain("Учётная запись создана"));
        Assert.That(second.Html, Does.Not.Contain("Учётная запись создана"));
    }

    [Test]
    public async Task DuplicateRegistrationShowsConflictOnEmailField()
    {
        using var browser = NewBrowser();
        using var registered = await Register(browser);
        AssertRedirect(registered, "/login");

        var form = await browser.GetForm("/register");
        using var duplicate = await browser.Submit("/register", " GUEST@example.com ", "Second phrase!", form.Token);
        Assert.That(duplicate.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var html = WebUtility.HtmlDecode(await duplicate.Content.ReadAsStringAsync());
        Assert.That(html, Does.Contain("id=\"email-error\">Учётная запись с таким email уже существует"));
    }

    [Test]
    public async Task InvalidFieldsShowBothErrorsAndPasswordIsNotEchoed()
    {
        using var browser = NewBrowser();
        var form = await browser.GetForm("/register");
        using var rejected = await browser.Submit("/register", "abc", "bad-pass", form.Token);
        Assert.That(rejected.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var html = WebUtility.HtmlDecode(await rejected.Content.ReadAsStringAsync());
        Assert.That(html, Does.Contain("id=\"email-error\">Введите корректный email")
            .And.Contain("id=\"password-error\">Пароль должен содержать от 12 до 72 символов")
            .And.Not.Contain("bad-pass"));
    }

    [TestCase("/register")]
    [TestCase("/login")]
    public async Task PostWithoutAntiforgeryTokenIsRejected(string path)
    {
        using var browser = NewBrowser();
        await browser.GetForm(path);
        using var rejected = await browser.Submit(path, Email, Password, null);
        Assert.That(rejected.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(SessionCookies(rejected), Is.Empty);
    }

    private FakeBrowser NewBrowser()
    {
        return new FakeBrowser(app.GetTestServer().CreateHandler());
    }

    private static async Task<HttpResponseMessage> Register(FakeBrowser browser)
    {
        var form = await browser.GetForm("/register");
        return await browser.Submit("/register", Email, Password, form.Token);
    }

    private static string[] SessionCookies(HttpResponseMessage response)
    {
        return response.Headers.TryGetValues("Set-Cookie", out var values)
            ? values.Where(value => value.StartsWith("bowqua.session=", StringComparison.Ordinal)).ToArray()
            : [];
    }

    private static void AssertRedirect(HttpResponseMessage response, string path)
    {
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        var uri = new Uri(new Uri("https://localhost"), response.Headers.Location!);
        Assert.That(uri.AbsolutePath, Is.EqualTo(path));
    }

    private sealed class FakeBrowser(HttpMessageHandler handler) : IDisposable
    {
        private static readonly Uri Origin = new("https://localhost");
        private readonly HttpClient client = new(handler);
        private readonly CookieContainer cookies = new();

        public Task<HttpResponseMessage> Get(string path)
        {
            return Send(HttpMethod.Get, path);
        }

        public async Task<(string Html, string Token)> GetForm(string path)
        {
            using var response = await Get(path);
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
            var token = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
            Assert.That(token.Success, Is.True, "The form must contain an antiforgery token.");
            return (html, token.Groups[1].Value);
        }

        public Task<HttpResponseMessage> Submit(string path, string email, string password, string? token)
        {
            var fields = new Dictionary<string, string> { ["email"] = email, ["password"] = password };
            if (token is not null)
            {
                fields["__RequestVerificationToken"] = token;
            }

            return Send(HttpMethod.Post, path, new FormUrlEncodedContent(fields));
        }

        public async Task<HttpResponseMessage> Send(HttpMethod method, string path, HttpContent? body = null)
        {
            var uri = new Uri(Origin, path);
            using var request = new HttpRequestMessage(method, uri) { Content = body };
            request.Headers.TryAddWithoutValidation("Cookie", cookies.GetCookieHeader(uri));
            var response = await client.SendAsync(request);
            if (response.Headers.TryGetValues("Set-Cookie", out var incoming))
            {
                foreach (var value in incoming)
                {
                    cookies.SetCookies(uri, value);
                }
            }

            return response;
        }

        public void Dispose()
        {
            client.Dispose();
        }
    }
}
