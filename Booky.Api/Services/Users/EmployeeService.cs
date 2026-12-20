using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

public class EmployeeService(AppDbContext db, CredentialService credentials)
{
    private static readonly Expression<Func<Employee, EmployeeDto>> ToDto = e => new EmployeeDto
    {
        Id = e.Id,
        Name = e.Name,
        Email = e.Email,
        Role = e.Role,
        CreatedAt = e.CreatedAt,
    };
    public async Task<LoginResult> VerifyLoginAsync(string email, string password)
    {
        email = CredentialService.NormalizeEmail(email);

        var hash = await db.Employees
            .Where(e => e.Email == email)
            .Select(e => e.Password)
            .SingleOrDefaultAsync();

        return credentials.Verify(hash, password);
    }

    public async Task<EmployeeDto?> GetEmployeeByEmail(string email, CancellationToken ct = default)
    {
        email = CredentialService.NormalizeEmail(email);

        return await db.Employees
            .AsNoTracking()
            .Where(e => e.Email == email)
            .Select(ToDto)
            .FirstOrDefaultAsync(ct);
    }
}