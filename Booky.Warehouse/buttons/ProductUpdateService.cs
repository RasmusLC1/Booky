using System.Net;
using System.Net.Http;
using Booky.Contracts;

namespace Warehouse;


public sealed class ProductUpdateService(HttpClient httpClient)
{
    public async Task<bool> UpdateProductAsync(
        string id,
        UpdateProductRequest request,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(id))
            return false;

        var encodedId = Uri.EscapeDataString(id.Trim());
        var requestUri = $"/api/warehouse/products/{encodedId}";

        using var response = await httpClient.PutAsJsonAsync(requestUri, request, ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return false;

        response.EnsureSuccessStatusCode();
        return true;
    }
}