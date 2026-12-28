public record LoginResult(bool Success, string? Field = null, string? Error = null);
public sealed class CredentialService
{
    private const int WorkFactor = 12;

    // Checked when no account matches, so both cases take about the same time    
    private static readonly string DummyHash =
        BCrypt.Net.BCrypt.HashPassword("no-such-account", WorkFactor);

    private static readonly LoginResult Failed =
        new(false, "password", "Wrong email or password");
    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public string Hash(string password) =>
        BCrypt.Net.BCrypt.HashPassword(password, WorkFactor);

    // storedHash is null when no account matched the email
    public LoginResult Verify(string? storedHash, string password)
    {
        var accountExists = !string.IsNullOrWhiteSpace(storedHash);

        try
        {
            // Always run BCrypt, even when there is no account to run in same time
            var matches = BCrypt.Net.BCrypt.Verify(
                password, accountExists ? storedHash : DummyHash);

            return accountExists && matches ? new(true) : Failed;
        }
        catch (BCrypt.Net.SaltParseException)
        {
            return Failed;
        }
    }
}