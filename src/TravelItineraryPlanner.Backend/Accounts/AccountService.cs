using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;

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
    private readonly string connectionString;
    private readonly PasswordHasher<string> hasher = new();

    public AccountService(string databasePath)
    {
        var fullPath = Path.GetFullPath(databasePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = fullPath,
            Pooling = false
        }.ToString();

        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS accounts (
                id TEXT NOT NULL PRIMARY KEY,
                normalized_email TEXT NOT NULL UNIQUE,
                password_hash TEXT NOT NULL
            );
            """;
        command.ExecuteNonQuery();
    }

    public RegistrationErrors Register(string email, string password)
    {
        var address = email.Trim();
        var errors = RegistrationErrors.None;
        if (!IsValidEmail(address))
        {
            errors |= RegistrationErrors.InvalidEmail;
        }

        if (CountCharacters(password) is < 12 or > 72)
        {
            errors |= RegistrationErrors.InvalidPasswordLength;
        }

        if (errors != RegistrationErrors.None)
        {
            return errors;
        }

        var normalized = address.ToUpperInvariant();
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO accounts (id, normalized_email, password_hash)
            VALUES ($id, $email, $hash)
            ON CONFLICT(normalized_email) DO NOTHING;
            """;
        command.Parameters.AddWithValue("$id", Guid.NewGuid().ToString("D"));
        command.Parameters.AddWithValue("$email", normalized);
        command.Parameters.AddWithValue("$hash", hasher.HashPassword(normalized, password));
        return command.ExecuteNonQuery() == 1 ? RegistrationErrors.None : RegistrationErrors.EmailAlreadyExists;
    }

    public Guid? Authenticate(string email, string password)
    {
        var address = email.Trim();
        if (!IsValidEmail(address) || CountCharacters(password) is < 12 or > 72)
        {
            return null;
        }

        var normalized = address.ToUpperInvariant();
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, password_hash FROM accounts WHERE normalized_email = $email;
            """;
        command.Parameters.AddWithValue("$email", normalized);
        using var result = command.ExecuteReader();
        if (!result.Read())
        {
            return null;
        }

        var verification = hasher.VerifyHashedPassword(normalized, result.GetString(1), password);
        return verification == PasswordVerificationResult.Failed ? null : Guid.Parse(result.GetString(0));
    }

    private static bool IsValidEmail(string address)
    {
        var separator = address.IndexOf('@');
        return separator > 0 && separator < address.Length - 1 &&
               separator == address.LastIndexOf('@') && address.IndexOf('.', separator + 1) >= 0 &&
               CountCharacters(address) <= 254;
    }

    private static int CountCharacters(string value)
    {
        var count = 0;
        foreach (var character in value.EnumerateRunes())
        {
            count++;
        }

        return count;
    }
}
