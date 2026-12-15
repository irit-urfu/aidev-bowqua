using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TravelItineraryPlanner.Backend.Accounts;

namespace TravelItineraryPlanner.Web.Pages;

public sealed class RegisterModel(AccountService accounts) : PageModel
{
    public string Email { get; private set; } = "";
    public string? EmailError { get; private set; }
    public string? PasswordError { get; private set; }

    public async Task<IActionResult> OnPostAsync()
    {
        var form = await Request.ReadFormAsync(HttpContext.RequestAborted);
        Email = form["email"].ToString();
        var errors = accounts.Register(Email, form["password"].ToString());
        if (errors == RegistrationErrors.None)
        {
            TempData["AccountCreated"] = true;
            return RedirectToPage("/Login");
        }

        if (errors.HasFlag(RegistrationErrors.InvalidEmail))
        {
            EmailError = "Введите корректный email";
        }
        else if (errors.HasFlag(RegistrationErrors.EmailAlreadyExists))
        {
            EmailError = "Учётная запись с таким email уже существует";
        }

        if (errors.HasFlag(RegistrationErrors.InvalidPasswordLength))
        {
            PasswordError = "Пароль должен содержать от 12 до 72 символов";
        }

        return Page();
    }
}
