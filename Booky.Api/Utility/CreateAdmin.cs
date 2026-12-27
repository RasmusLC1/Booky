using System.Security.Cryptography;
using Booky.Contracts;

public sealed class CreateAdminCommand(EmployeeService employees)
{
    public async Task<int> RunAsync(string? email)
    {
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
        {
            Console.Error.WriteLine("A valid email is required. Usage: create-admin <email>");
            return 1;
        }

        var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(12));
        var req = new CreateEmployeeRequest("Admin", email, password, EmployeeRoles.Admin);

        var id = await employees.CreateAsync(req);

        if (id is null)
        {
            Console.Error.WriteLine("Email is already in use.");
            return 1;
    }

        Console.WriteLine($"Admin created. Temporary password: {password}");
        return 0;
    }
}