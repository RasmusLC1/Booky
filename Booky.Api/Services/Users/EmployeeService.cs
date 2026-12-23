using System.Linq.Expressions;
using System.Security.Cryptography;
using Booky.Contracts;
using Microsoft.EntityFrameworkCore;

public class EmployeeService(AppDbContext db, CredentialService credentials)
{
    public sealed record EmployeeLoginResponse(
    bool Success, string? Token = null, string? Error = null, bool MustChangePassword = false);
    private static readonly Expression<Func<Employee, EmployeeDto>> ToDto = e => new EmployeeDto
    {
        Id = e.Id,
        Name = e.Name,
        Email = e.Email,
        Role = e.Role,
        MustChangePassword = e.MustChangePassword,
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

    public async Task<string?> GetRoleAsync(string id, CancellationToken ct = default) =>
        await db.Employees.Where(e => e.Id == id).Select(e => e.Role).FirstOrDefaultAsync(ct);

    public async Task<string?> ResetPasswordAsync(string id, CancellationToken ct = default)
    {
        var employee = await db.Employees.FirstOrDefaultAsync(e => e.Id == id, ct);
        if (employee is null)
            return null;

        var temporary = Convert.ToHexString(RandomNumberGenerator.GetBytes(12));
        employee.Password = credentials.Hash(temporary);
        employee.MustChangePassword = true;
        await db.SaveChangesAsync(ct);

        return temporary;   // returned once for the admin to hand over; never log it
    }

    public enum ChangePasswordStatus { Ok, NotFound, WrongPassword }

    public async Task<ChangePasswordStatus> ChangePasswordAsync(
        string email, string currentPassword, string newPassword, CancellationToken ct = default)
    {
        email = CredentialService.NormalizeEmail(email);

        var employee = await db.Employees.FirstOrDefaultAsync(e => e.Email == email, ct);
        if (employee is null){
            return ChangePasswordStatus.NotFound;
        }

        if (!credentials.Verify(employee.Password, currentPassword).Success){
            return ChangePasswordStatus.WrongPassword;
        }

        employee.Password = credentials.Hash(newPassword);
        employee.MustChangePassword = false;
        await db.SaveChangesAsync(ct);
        return ChangePasswordStatus.Ok;
    }

    public async Task<EmployeeDto?> GetByEmailAsync(string email, CancellationToken ct = default)
    {
        var normalizedEmail = CredentialService.NormalizeEmail(email);
        if (string.IsNullOrEmpty(normalizedEmail))
            return null;

        return await db.Employees
            .AsNoTracking()
            .Where(e => e.Email == normalizedEmail)
            .Select(ToDto)
            .FirstOrDefaultAsync(ct);
    }
}