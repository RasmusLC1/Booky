using Microsoft.EntityFrameworkCore;

public class EmployeeService(AppDbContext db, CredentialService credentials)
{
    public async Task<LoginResult> VerifyLoginAsync(string email, string password)
    {
        email = CredentialService.NormalizeEmail(email);

        var hash = await db.Employees
            .Where(e => e.Email == email)
            .Select(e => e.Password)
            .SingleOrDefaultAsync();

        return credentials.Verify(hash, password);
    }
    // UpdateAsync as before
}