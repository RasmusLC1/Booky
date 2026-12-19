using System.Net;
using System.Net.Http;
using System.Net.Http.Json;

namespace Booky.Warehouse.Services;

public sealed class ApiResponseReader(HttpClient httpClient)
{
    public async Task<T?> GetJsonAsync<T>(string requestUri, CancellationToken ct = default)
    {
        using var response = await httpClient.GetAsync(requestUri, ct);

        if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.NoContent)
            return default;

        response.EnsureSuccessStatusCode();

        if (response.Content.Headers.ContentLength == 0)
            return default;

        return await response.Content.ReadFromJsonAsync<T>(cancellationToken: ct);
    }
}