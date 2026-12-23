using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;

// The routes the shop's /admin area and Stripe webhook depend on
public class ShopAdminApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private HttpClient Client()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Internal-Key", ApiFactory.Key);
        return client;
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

        var res = await Client().PutAsJsonAsync($"/api/products/{product.Id}", new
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
        var client = Client();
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
}
