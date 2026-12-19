public record LoginResult(bool Success, string? Field = null, string? Error = null);
public sealed class CredentialService
{
    private const int WorkFactor = 12;

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public string Hash(string password) =>
        BCrypt.Net.BCrypt.HashPassword(password, WorkFactor);

    // storedHash is null when no account matched the email
    public LoginResult Verify(string? storedHash, string password)
    {
        if (string.IsNullOrWhiteSpace(storedHash))
            return new(false, "email", "Email does not exist");

        try
        {
            if (!BCrypt.Net.BCrypt.Verify(password, storedHash))
                return new(false, "password", "Invalid password");

            return new(true);
        }
        catch (BCrypt.Net.SaltParseException)
        {
            return new(false, "password", "Invalid password");
        }
    }
}