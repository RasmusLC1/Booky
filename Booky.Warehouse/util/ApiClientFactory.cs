using System.Net.Http;

namespace Warehouse;

public static class ApiClientFactory
{
    private const string BaseUrl = "http://localhost:5042";

    public static HttpClient Create()
    {
        var client = new HttpClient { BaseAddress = new Uri(BaseUrl) };

        AddHeaderFromEnv(client, "X-Internal-Key", "BOOKY_INTERNAL_API_KEY");
        AddHeaderFromEnv(client, "X-Warehouse-Key", "BOOKY_WAREHOUSE_API_KEY");

        return client;
    }

    private static void AddHeaderFromEnv(HttpClient client, string header, string envVar)
    {
        var value = Environment.GetEnvironmentVariable(envVar);
        if (!string.IsNullOrWhiteSpace(value))
            client.DefaultRequestHeaders.Add(header, value);
    }
}