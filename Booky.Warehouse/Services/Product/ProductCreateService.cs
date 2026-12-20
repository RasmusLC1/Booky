using System.Net.Http;
using System.Net.Http.Json;
using Booky.Contracts;

namespace Booky.Warehouse.Services;

public sealed class ProductCreateService(HttpClient httpClient, TokenStore tokens)
{
    public async Task<string?> CreateProductAsync(
        CreateProductRequest body, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/warehouse/products")
        {
            Content = JsonContent.Create(body)
        };

        if (tokens.IsLoggedIn)
            request.Headers.Authorization = new("Bearer", tokens.AccessToken);

        using var response = await httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();

        var created = await response.Content.ReadFromJsonAsync<CreatedProductResponse>(cancellationToken: ct);
        return created?.Id;
    }
}