using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Booky.Contracts;
using Microsoft.Extensions.DependencyInjection;

public class WarehouseApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Password = "correct-horse";

    private async Task<(string Id, string Email)> SeedEmployeeAsync(string role, bool mustChangePassword = false)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var employee = new Employee
        {
            Email = $"{Guid.NewGuid():N}@example.com",
            Name = role,
            Role = role,
            Password = new CredentialService().Hash(Password),
            MustChangePassword = mustChangePassword
        };
        db.Employees.Add(employee);
        await db.SaveChangesAsync();
        return (employee.Id, employee.Email);
    }

    private async Task<HttpClient> LoginAsync(string email, string password = Password)
    {
        var client = factory.CreateClient();
        var res = await client.PostAsJsonAsync("/api/warehouse/auth/login", new EmployeeLoginRequest(email, password));
        res.EnsureSuccessStatusCode();
        var login = await res.Content.ReadFromJsonAsync<EmployeeLoginResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.Token);
        return client;
    }

    private async Task<HttpClient> LoginAsRoleAsync(string role) =>
        await LoginAsync((await SeedEmployeeAsync(role)).Email);

    private static CreateEmployeeRequest NewEmployee(string role) =>
        new("New", $"{Guid.NewGuid():N}@example.com", "some-password", role);

    [Fact]
    public async Task Products_WithoutToken_IsUnauthorized()
    {
        var res = await factory.CreateClient().GetAsync("/api/warehouse/products/all");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task TemporaryPassword_BlocksAccessUntilChanged()
    {
        var (_, email) = await SeedEmployeeAsync(EmployeeRoles.Sales, mustChangePassword: true);
        var client = await LoginAsync(email);

        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/warehouse/products/all")).StatusCode);

        var change = await client.PostAsJsonAsync("/api/warehouse/employees/change-password",
            new ChangePasswordRequest(Password, "a-new-password"));
        Assert.Equal(HttpStatusCode.NoContent, change.StatusCode);

        client = await LoginAsync(email, "a-new-password");
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/warehouse/products/all")).StatusCode);
    }

    [Theory]
    [InlineData(EmployeeRoles.Admin, EmployeeRoles.Admin, HttpStatusCode.Created)]
    [InlineData(EmployeeRoles.HR, EmployeeRoles.Sales, HttpStatusCode.Created)]
    [InlineData(EmployeeRoles.HR, EmployeeRoles.Admin, HttpStatusCode.Forbidden)]
    [InlineData(EmployeeRoles.Sales, EmployeeRoles.Sales, HttpStatusCode.Forbidden)]
    public async Task CreateEmployee_DependsOnRole(string caller, string created, HttpStatusCode expected)
    {
        var client = await LoginAsRoleAsync(caller);
        var res = await client.PostAsJsonAsync("/api/warehouse/employees", NewEmployee(created));
        Assert.Equal(expected, res.StatusCode);
    }

    [Theory]
    [InlineData(EmployeeRoles.Admin, EmployeeRoles.Admin, HttpStatusCode.OK)]
    [InlineData(EmployeeRoles.IT, EmployeeRoles.Sales, HttpStatusCode.OK)]
    [InlineData(EmployeeRoles.IT, EmployeeRoles.Admin, HttpStatusCode.Forbidden)]
    [InlineData(EmployeeRoles.HR, EmployeeRoles.Sales, HttpStatusCode.Forbidden)]
    public async Task ResetPassword_DependsOnRole(string caller, string target, HttpStatusCode expected)
    {
        var client = await LoginAsRoleAsync(caller);
        var (id, _) = await SeedEmployeeAsync(target);
        var res = await client.PostAsync($"/api/warehouse/employees/{id}/must-reset-password", null);
        Assert.Equal(expected, res.StatusCode);
    }

    [Fact]
    public async Task Login_TooManyAttempts_IsBlocked()
    {
        var (_, email) = await SeedEmployeeAsync(EmployeeRoles.Sales);
        var client = factory.CreateClient();

        for (int i = 0; i < 5; i++)
        {
            var wrong = await client.PostAsJsonAsync("/api/warehouse/auth/login",
                new EmployeeLoginRequest(email, "wrong"));
            Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        }

        // Even the correct password is blocked now
        var blocked = await client.PostAsJsonAsync("/api/warehouse/auth/login",
            new EmployeeLoginRequest(email, Password));
        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
    }
}
