
using System.Net;
using Booky.Contracts;

namespace Booky.Warehouse.Services;

public sealed class EmployeePasswordResetService(HttpClient httpClient, TokenStore tokens)
{
    // Returns the temporary password, or null if no employee has that email.
    public async Task<string?> ResetPasswordAsync(string id, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/warehouse/employees/{Uri.EscapeDataString(id)}/must-reset-password");

        if (tokens.IsLoggedIn)
            request.Headers.Authorization = new("Bearer", tokens.AccessToken);

        using var response = await httpClient.SendAsync(request, ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<ResetPasswordResponse>(cancellationToken: ct);
        return result?.TemporaryPassword;
    }

    public async Task<bool> ChangePasswordAsync(ChangePasswordRequest body, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post, "/api/warehouse/employees/change-password")
        {
            Content = JsonContent.Create(body)
        };

        if (tokens.IsLoggedIn)
            request.Headers.Authorization = new("Bearer", tokens.AccessToken);

        using var response = await httpClient.SendAsync(request, ct);

        if (response.StatusCode == HttpStatusCode.BadRequest)
            return false;

        response.EnsureSuccessStatusCode();
        return true;
    }
}