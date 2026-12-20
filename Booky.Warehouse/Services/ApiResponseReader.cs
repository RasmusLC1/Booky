using System.Net;
using System.Net.Http;
using System.Net.Http.Json;

namespace Booky.Warehouse.Services;

public sealed class ApiResponseReader(HttpClient httpClient, TokenStore tokens)
{
    public async Task<T?> GetJsonAsync<T>(string requestUri, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, requestUri);

        if (tokens.IsLoggedIn)
            request.Headers.Authorization = new("Bearer", tokens.AccessToken);

        using var response = await httpClient.SendAsync(request, ct);

        if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.NoContent)
            return default;

        response.EnsureSuccessStatusCode();

        if (response.Content.Headers.ContentLength == 0)
            return default;

        return await response.Content.ReadFromJsonAsync<T>(cancellationToken: ct);
    }
}