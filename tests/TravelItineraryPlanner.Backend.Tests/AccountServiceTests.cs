using Microsoft.Data.Sqlite;
using NUnit.Framework;
using TravelItineraryPlanner.Backend.Accounts;

namespace TravelItineraryPlanner.Backend.Tests;

public sealed class AccountServiceTests
{
    private const string Password = "First phrase!";
    private DirectoryInfo folder = null!;
    private string databasePath = null!;
    private AccountService accounts = null!;

    [SetUp]
    public void SetUp()
    {
        folder = Directory.CreateTempSubdirectory("bowqua-account-");
        databasePath = Path.Combine(folder.FullName, "accounts.db");
        accounts = new AccountService(databasePath);
    }

    [TearDown]
    public void TearDown()
    {
        folder.Delete(recursive: true);
    }

    [Test]
    public void RegistrationSavesOnlyVerifierAndAllowsLoginAfterReopening()
    {
        Assert.That(accounts.Register("  Guest@Example.com  ", Password), Is.EqualTo(RegistrationErrors.None));
        var firstId = accounts.Authenticate("  guest@example.COM ", Password);
        var reopened = new AccountService(databasePath);
        Assert.That(firstId, Is.Not.Null);
        Assert.That(reopened.Authenticate("GUEST@example.com", Password), Is.EqualTo(firstId));

        var connectionString = new SqliteConnectionStringBuilder { DataSource = databasePath, Pooling = false };
        using var connection = new SqliteConnection(connectionString.ToString());
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT normalized_email, password_hash FROM accounts";
        using var result = command.ExecuteReader();
        Assert.That(result.Read(), Is.True);
        Assert.That(result.GetString(0), Is.EqualTo("GUEST@EXAMPLE.COM"));
        Assert.That(result.GetString(1), Is.Not.Empty.And.Not.EqualTo(Password));
        Assert.That(result.Read(), Is.False);
    }

    [Test]
    public void DuplicateRegistrationDoesNotOverwritePassword()
    {
        const string replacement = "Second phrase!";
        Assert.That(accounts.Register("guest@example.com", Password), Is.EqualTo(RegistrationErrors.None));
        Assert.That(accounts.Register(" GUEST@example.COM ", replacement),
            Is.EqualTo(RegistrationErrors.EmailAlreadyExists));
        Assert.That(accounts.Authenticate("guest@example.com", replacement), Is.Null);
        Assert.That(accounts.Authenticate("guest@example.com", Password), Is.Not.Null);
        Assert.That(accounts.Authenticate("unknown@example.com", Password), Is.Null);
    }

    [Test]
    public async Task SimultaneousRegistrationAcceptsOnlyOneAccount()
    {
        var second = new AccountService(databasePath);
        var firstRequest = Task.Run(() => accounts.Register("guest@example.com", Password));
        var secondRequest = Task.Run(() => second.Register("GUEST@example.com", Password));

        var results = await Task.WhenAll(firstRequest, secondRequest);

        Assert.That(results, Is.EquivalentTo(new[] { RegistrationErrors.None, RegistrationErrors.EmailAlreadyExists }));
    }

    [TestCase("a@@b.co")]
    [TestCase("@b.co")]
    [TestCase("a@")]
    [TestCase("a@b")]
    public void InvalidEmailIsRejected(string email)
    {
        Assert.That(accounts.Register(email, Password), Is.EqualTo(RegistrationErrors.InvalidEmail));
    }

    [TestCase(254, RegistrationErrors.None)]
    [TestCase(255, RegistrationErrors.InvalidEmail)]
    public void EmailLengthIsMeasuredAfterTrimming(int length, RegistrationErrors expected)
    {
        const string domain = "@x.co";
        var email = new string('a', length - domain.Length) + domain;
        Assert.That(accounts.Register($"  {email}  ", Password), Is.EqualTo(expected));
    }

    [TestCase(11, RegistrationErrors.InvalidPasswordLength)]
    [TestCase(12, RegistrationErrors.None)]
    [TestCase(72, RegistrationErrors.None)]
    [TestCase(73, RegistrationErrors.InvalidPasswordLength)]
    public void PasswordLengthUsesUnicodeCharacters(int length, RegistrationErrors expected)
    {
        var password = string.Concat(Enumerable.Repeat("🙂", length - 1)) + " ";
        Assert.That(accounts.Register("guest@example.com", password), Is.EqualTo(expected));
        if (expected == RegistrationErrors.None)
        {
            Assert.That(accounts.Authenticate("guest@example.com", password), Is.Not.Null);
            Assert.That(accounts.Authenticate("guest@example.com", password.Trim()), Is.Null);
        }
    }

    [Test]
    public void BothInvalidFieldsAreReportedAndNoAccountIsCreated()
    {
        var errors = accounts.Register("broken", "short");
        Assert.That(errors, Is.EqualTo(RegistrationErrors.InvalidEmail | RegistrationErrors.InvalidPasswordLength));
        Assert.That(accounts.Authenticate("broken", "short"), Is.Null);
        Assert.That(accounts.Register("guest@example.com", "short"), Is.EqualTo(RegistrationErrors.InvalidPasswordLength));
        Assert.That(accounts.Register("guest@example.com", Password), Is.EqualTo(RegistrationErrors.None));
    }
}
