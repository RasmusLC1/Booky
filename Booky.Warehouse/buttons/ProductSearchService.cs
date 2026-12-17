using System.Net;
using System.Net.Http;
using System.Net.Http.Json;

namespace Warehouse;

public sealed class ProductSearchService(HttpClient httpClient)
{
    private readonly HttpClient _http = httpClient;

    public async Task<ProductDto?> FindByNameAsync(string name, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(name))
            return null;

        var encodedName = Uri.EscapeDataString(name.Trim());
        var requestUri = $"/api/warehouse/products/byname?name={encodedName}";

        using var response = await _http.GetAsync(requestUri, ct);

        System.Console.WriteLine(response);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<ProductDto>(cancellationToken: ct);
    }
}