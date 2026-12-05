namespace TravelItineraryPlanner.Backend.Accounts;

[Flags]
public enum RegistrationErrors
{
    None = 0,
    InvalidEmail = 1,
    InvalidPasswordLength = 2,
    EmailAlreadyExists = 4
}

public sealed class AccountService
{
    public AccountService(string databasePath)
    {
    }

    public RegistrationErrors Register(string email, string password)
    {
        throw new NotImplementedException();
    }

    public Guid? Authenticate(string email, string password)
    {
        throw new NotImplementedException();
    }
}
