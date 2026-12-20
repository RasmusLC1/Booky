using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using Booky.Contracts;

namespace Booky.Warehouse.Services;

public sealed class ProductSearchService(HttpClient httpClient, TokenStore tokens)
{
    private readonly ApiResponseReader _reader = new(httpClient, tokens);

    public async Task<ProductDto?> FindByNameAsync(string name, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(name))
            return null;

        var encodedName = Uri.EscapeDataString(name.Trim());
        var requestUri = $"/api/warehouse/products/byname?name={encodedName}";

        return await _reader.GetJsonAsync<ProductDto>(requestUri, ct);
    }
}