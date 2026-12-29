using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http.Headers;
using Booky.Contracts;
using Microsoft.Extensions.Configuration;

// The routes the shop's /admin area and Stripe webhook depend on
public class ShopAdminApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Password = "correct-horse";

    private HttpClient AdminClient(string role = EmployeeRoles.Admin, bool mustChangePassword = false)
    {
        // Same settings as the test API, so it accepts the token
        var config = factory.Services.GetRequiredService<IConfiguration>();
        var token = CreateJWTToken.CreateJwt("admin@example.com", role, config, mustChangePassword);

        var client = Client(); // already has the shop key
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private HttpClient Client()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Internal-Key", ApiFactory.Key);
        return client;
    }

    private async Task<string> SeedEmployeeAsync(string role)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var employee = new Employee
        {
            Email = $"{Guid.NewGuid():N}@example.com",
            Name = role,
            Role = role,
            Password = new CredentialService().Hash(Password),
            MustChangePassword = false
        };
        db.Employees.Add(employee);
        await db.SaveChangesAsync();
        return employee.Email;
    }

    private async Task<(User User, Product Product)> SeedAsync()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var key = Guid.NewGuid().ToString("N");
        var user = new User { Email = $"{key}@example.com", Username = key };
        var product = new Product { Name = "Old name", FilePath = "https://files.example.com/book.pdf" };
        db.AddRange(user, product);
        await db.SaveChangesAsync();
        return (user, product);
    }

    [Fact]
    public async Task UpdateProduct_ChangesProduct_AndKeepsFileWhenNotReplaced()
    {
        var (_, product) = await SeedAsync();

        var res = await AdminClient().PutAsJsonAsync($"/api/products/{product.Id}", new
        {
            name = "New name", author = "A", description = "D", category = "C",
            priceInCents = 500, filePath = (string?)null, imagePath = (string?)null
        });

        Assert.Equal(HttpStatusCode.NoContent, res.StatusCode);
        using var scope = factory.Services.CreateScope();
        var saved = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Products.FindAsync(product.Id);
        Assert.Equal("New name", saved!.Name);
        Assert.Equal(product.FilePath, saved.FilePath);
    }

    [Fact]
    public async Task DeleteUser_WithPendingPasswordReset_DeletesUser()
    {
        var (user, _) = await SeedAsync();
        var client = AdminClient();
        var reset = await client.PostAsJsonAsync("/api/password-reset/request", new { email = user.Email });
        reset.EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/users/{user.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync($"/api/users/{user.Id}")).StatusCode);
    }

    [Fact]
    public async Task Fulfill_SamePaymentTwice_CreatesOneOrder()
    {
        var (user, product) = await SeedAsync();
        var client = Client();
        var request = new FulfillOrderRequest(product.Id, user.Email, 500, $"pi_{Guid.NewGuid():N}");

        var first = await client.PostAsJsonAsync("/api/orders/fulfill", request);
        var second = await client.PostAsJsonAsync("/api/orders/fulfill", request);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        var a = await first.Content.ReadFromJsonAsync<FulfillOrderResponse>();
        var b = await second.Content.ReadFromJsonAsync<FulfillOrderResponse>();
        Assert.Equal(a!.OrderId, b!.OrderId);

        using var scope = factory.Services.CreateScope();
        Assert.Equal(1, scope.ServiceProvider.GetRequiredService<AppDbContext>().Orders.Count(o => o.UserId == user.Id));
    }

    [Fact]
    public async Task AdminArea_WithOnlyShopKey_IsUnauthorized()
    {
        var res = await Client().GetAsync("/api/admin/me");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Theory]
    [InlineData(EmployeeRoles.Admin, false, HttpStatusCode.NoContent)]
    [InlineData(EmployeeRoles.Admin, true, HttpStatusCode.Forbidden)] // temporary password
    [InlineData(EmployeeRoles.Sales, false, HttpStatusCode.Forbidden)]
    public async Task AdminArea_DependsOnRoleAndPassword(
        string role, bool mustChangePassword, HttpStatusCode expected)
    {
        var res = await AdminClient(role, mustChangePassword).GetAsync("/api/admin/me");
        Assert.Equal(expected, res.StatusCode);
    }

    // These are outside AdminController, so each one needs its own [Authorize]
    [Theory]
    [InlineData("POST", "/api/products")]
    [InlineData("PUT", "/api/products/some-id")]
    [InlineData("PATCH", "/api/products/some-id/availability")]
    [InlineData("DELETE", "/api/products/some-id")]
    [InlineData("GET", "/api/products/some-id/download")]
    [InlineData("DELETE", "/api/users/some-id")]
    public async Task AdminActions_WithOnlyShopKey_AreUnauthorized(string method, string path)
    {
        var res = await Client().SendAsync(new HttpRequestMessage(new HttpMethod(method), path));
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Warehouse_SalesCanStillCreateProducts()
    {
        var res = await AdminClient(EmployeeRoles.Sales).PostAsJsonAsync("/api/warehouse/products", new
        {
            name = "New book", author = "A", description = "D", category = "C", priceInCents = 500,
            filePath = "https://files.example.com/book.pdf", imagePath = "https://files.example.com/book.png"
        });

        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
    }

    [Fact]
    public async Task VerifyLogin_Admin_GetsWorkingToken()
    {
        var email = await SeedEmployeeAsync(EmployeeRoles.Admin);
        var client = Client();

        var res = await client.PostAsJsonAsync("/api/admin/verify-login", new EmployeeLoginRequest(email, Password));

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var login = await res.Content.ReadFromJsonAsync<EmployeeLoginResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.Token);
        Assert.Equal(HttpStatusCode.NoContent, (await client.GetAsync("/api/admin/me")).StatusCode);
    }

    [Fact]
    public async Task VerifyLogin_NonAdmin_GetsSameAnswerAsWrongPassword()
    {
        var email = await SeedEmployeeAsync(EmployeeRoles.Sales);
        var client = Client();

        var nonAdmin = await client.PostAsJsonAsync("/api/admin/verify-login", new EmployeeLoginRequest(email, Password));
        var wrong = await client.PostAsJsonAsync("/api/admin/verify-login", new EmployeeLoginRequest(email, "wrong"));

        Assert.Equal(HttpStatusCode.Unauthorized, nonAdmin.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        Assert.Equal(await wrong.Content.ReadAsStringAsync(), await nonAdmin.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task VerifyLogin_TooManyAttempts_IsBlocked()
    {
        var email = await SeedEmployeeAsync(EmployeeRoles.Admin);
        var client = Client();

        for (int i = 0; i < 5; i++)
        {
            var wrong = await client.PostAsJsonAsync("/api/admin/verify-login", new EmployeeLoginRequest(email, "wrong"));
            Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        }

        // Even the correct password is blocked now
        var blocked = await client.PostAsJsonAsync("/api/admin/verify-login", new EmployeeLoginRequest(email, Password));
        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
    }
}
