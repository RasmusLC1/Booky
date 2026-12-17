using System.Net;
using System.Net.Http;
using System.Net.Http.Json;

namespace Warehouse;

public sealed class ProductSearchService(HttpClient httpClient)
{
    private readonly ApiResponseReader _reader = new(httpClient);

    public async Task<ProductDto?> FindByNameAsync(string name, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(name))
            return null;

        var encodedName = Uri.EscapeDataString(name.Trim());
        var requestUri = $"/api/warehouse/products/byname?name={encodedName}";

        return await _reader.GetJsonAsync<ProductDto>(requestUri, ct);
    }
}