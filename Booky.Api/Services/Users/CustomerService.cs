using System.Linq.Expressions;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;

public class UserService(AppDbContext db, CredentialService credentials)
{
    private static readonly Expression<Func<User, UserDto>> ToDto = c => new UserDto
    {
        Id = c.Id,
        Email = c.Email,
        Username = c.Username,
        CreatedAt = c.CreatedAt
    };

    public async Task<LoginResult> VerifyLoginAsync(string email, string password)
    {
        email = CredentialService.NormalizeEmail(email);

        var hash = await db.Users
            .Where(u => u.Email == email)
            .Select(u => u.Password)
            .SingleOrDefaultAsync();

        return credentials.Verify(hash, password);
    }

    public async Task EnsureUserAsync(string email, string? name)
    {
        email = CredentialService.NormalizeEmail(email);
        if (await db.Users.AnyAsync(u => u.Email == email)) return;

        var baseName = string.IsNullOrWhiteSpace(name) ? email.Split('@')[0] : name.Trim();
        var username = baseName;
        while (await db.Users.AnyAsync(u => u.Username == username))
            username = $"{baseName}{Random.Shared.Next(1000, 9999)}";

        var randomPassword = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

        db.Users.Add(new User
        {
            Email = email,
            Username = username,
            Password = credentials.Hash(randomPassword)
        });
        await db.SaveChangesAsync();
    }

    public record RegisterResult(bool Success, Dictionary<string, string>? Errors = null);

    public async Task<RegisterResult> RegisterAsync(string email, string username, string password)
    {
        email = CredentialService.NormalizeEmail(email);
        username = username.Trim().ToLowerInvariant();

        var errors = new Dictionary<string, string>();
        if (await db.Users.AnyAsync(u => u.Email == email))
            errors["email"] = "Email is already in use";
        if (await db.Users.AnyAsync(u => u.Username == username))
            errors["username"] = "Username is already in use";
        if (errors.Count > 0)
            return new(false, errors);

        db.Users.Add(new User
        {
            Email = email,
            Username = username,
            Password = credentials.Hash(password)
        });

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException) // racing signups; the unique index catches it
        {
            return new(false, new() { ["email"] = "Email or username is already in use" });
        }

        return new(true);
    }

    public async Task<UserDto?> GetByEmailAsync(string email, CancellationToken ct = default)
    {
        var normalizedEmail = CredentialService.NormalizeEmail(email);
        if (string.IsNullOrEmpty(normalizedEmail))
            return null;

        return await db.Users
            .AsNoTracking()
            .Where(u => u.Email == normalizedEmail)
            .Select(ToDto)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<bool> DeleteUser(string id, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return false;
        }

        var strategy = db.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);

            // Password resets don't cascade, so they would block deleting the user
            await db.PasswordResets
                .Where(p => p.UserId == id)
                .ExecuteDeleteAsync(ct);

            var deleted = await db.Users
                .Where(u => u.Id == id)
                .ExecuteDeleteAsync(ct);

            await tx.CommitAsync(ct);

            return deleted > 0;
        });
    }
}