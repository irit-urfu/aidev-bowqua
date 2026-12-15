using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TravelItineraryPlanner.Backend.Accounts;

namespace TravelItineraryPlanner.Web.Pages;

public sealed class LoginModel(AccountService accounts) : PageModel
{
    public string Email { get; private set; } = "";
    public string? Error { get; private set; }
    public bool AccountCreated { get; private set; }

    public void OnGet()
    {
        AccountCreated = TempData["AccountCreated"] is true;
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var form = await Request.ReadFormAsync(HttpContext.RequestAborted);
        Email = form["email"].ToString();
        var password = form["password"].ToString();
        if (accounts.Authenticate(Email, password) is not Guid id)
        {
            Error = "Неверный email или пароль";
            return Page();
        }

        const string scheme = CookieAuthenticationDefaults.AuthenticationScheme;
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id.ToString("D")), new Claim(ClaimTypes.Sid, Guid.NewGuid().ToString())], scheme);
        await HttpContext.SignInAsync(scheme, new ClaimsPrincipal(identity));
        return RedirectToPage("/Plan");
    }
}
