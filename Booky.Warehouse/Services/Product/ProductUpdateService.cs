using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using Booky.Contracts;

namespace Booky.Warehouse.Services;

public sealed class ProductUpdateService(HttpClient httpClient, TokenStore tokens)
{
    public async Task<bool> UpdateProductAsync(
        string id, UpdateProductRequest body, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(id))
            return false;

        using var request = new HttpRequestMessage(
            HttpMethod.Put, $"/api/warehouse/products/{Uri.EscapeDataString(id.Trim())}")
        {
            Content = JsonContent.Create(body)
        };

        if (tokens.IsLoggedIn)
            request.Headers.Authorization = new("Bearer", tokens.AccessToken);

        using var response = await httpClient.SendAsync(request, ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return false;

        response.EnsureSuccessStatusCode();
        return true;
    }
}