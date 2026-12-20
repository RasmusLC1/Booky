using System.Linq.Expressions;
using Booky.Contracts;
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

    public async Task<string?> CreateAsync(CreateEmployeeRequest req, CancellationToken ct = default)
    {
        var email = CredentialService.NormalizeEmail(req.Email);

        if (await db.Employees.AnyAsync(e => e.Email == email, ct))
            return null;   // email already in use

        var employee = new Employee
        {
            Id = Guid.NewGuid().ToString(),
            Name = req.Name.Trim(),
            Email = email,
            Password = credentials.Hash(req.Password),   // the hash, never the plain text
            Role = req.Role.Trim()
        };

        db.Employees.Add(employee);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)   // two requests racing; the unique email index catches it
        {
            return null;
        }

        return employee.Id;
    }
}