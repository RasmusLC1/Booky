using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using Booky.Contracts;

namespace Booky.Warehouse.Services;
public sealed class BearerTokenHandler(TokenStore tokens) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(tokens.AccessToken))
        {
            request.Headers.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", tokens.AccessToken);
        }

        return base.SendAsync(request, cancellationToken);
    }
}

public sealed class WarehouseAuthService(HttpClient httpClient, TokenStore tokens)
{
    public async Task<EmployeeLoginResponse> LoginAsync(
    string email,
    string password,
    CancellationToken ct = default)
    {
        var response = await httpClient.PostAsJsonAsync(
            "/api/warehouse/auth/login",
            new EmployeeLoginRequest(email, password),
            ct);

        var rawBody = await response.Content.ReadAsStringAsync(ct);
        if (string.IsNullOrWhiteSpace(rawBody))
        {
            return new EmployeeLoginResponse(
                Success: false,
                Error: $"Empty response from server (HTTP {(int)response.StatusCode}).");
        }

        var mediaType = response.Content.Headers.ContentType?.MediaType;
        var looksLikeJson =
            string.Equals(mediaType, "application/json", StringComparison.OrdinalIgnoreCase) ||
            mediaType?.EndsWith("+json", StringComparison.OrdinalIgnoreCase) == true;

        if (!looksLikeJson)
        {
            return new EmployeeLoginResponse(
                Success: false,
                Error: rawBody.Trim());
        }

        var payload = JsonSerializer.Deserialize<EmployeeLoginResponse>(
            rawBody,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (payload is null)
        {
            return new EmployeeLoginResponse(
                Success: false,
                Error: $"Invalid JSON response (HTTP {(int)response.StatusCode}).");
        }

        if (response.IsSuccessStatusCode && payload.Success && !string.IsNullOrWhiteSpace(payload.Token))
        {
            tokens.Email = email.Trim();
            tokens.MustChangePassword = payload.MustChangePassword;
            tokens.AccessToken = payload.Token;
        }

        return payload;
    }
}