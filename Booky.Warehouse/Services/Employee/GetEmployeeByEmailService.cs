


using System.Net;
namespace Booky.Warehouse.Services;

public sealed class GetEmployeeByEmailService(HttpClient httpClient, TokenStore tokens)
{
    // Returns the temporary password, or null if no employee has that email.
    public async Task<EmployeeDto?> GetEmployeeByEmailAsync(
        string email, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(email))
            return null;

        var requestUrl =
            $"/api/warehouse/employees/get-by-email?email={Uri.EscapeDataString(email.Trim())}";

        using var request = new HttpRequestMessage(HttpMethod.Get, requestUrl);

        if (tokens.IsLoggedIn)
            request.Headers.Authorization = new("Bearer", tokens.AccessToken);

        using var response = await httpClient.SendAsync(request, ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<EmployeeDto>(cancellationToken: ct);
    }
}