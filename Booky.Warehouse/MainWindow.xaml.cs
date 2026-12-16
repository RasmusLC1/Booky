using System.Net.Http;
using System.Windows;


namespace Warehouse;

public partial class MainWindow : Window
{
    private static readonly HttpClient SharedHttpClient = CreateHttpClient();
    private readonly BookSearchService _bookSearch = new(SharedHttpClient);

    public MainWindow()
    {
        InitializeComponent();
    }

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient
        {
            BaseAddress = new Uri("http://localhost:5042")
        };

        var apiKey = Environment.GetEnvironmentVariable("BOOKY_INTERNAL_API_KEY");
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            client.DefaultRequestHeaders.Remove("X-Internal-Key");
            client.DefaultRequestHeaders.Add("X-Internal-Key", apiKey);
        }

        var warehouseKey = Environment.GetEnvironmentVariable("BOOKY_WAREHOUSE_API_KEY");
        if (!string.IsNullOrWhiteSpace(warehouseKey))
        {
            client.DefaultRequestHeaders.Remove("X-Warehouse-Key");
            client.DefaultRequestHeaders.Add("X-Warehouse-Key", warehouseKey);
        }

        return client;
    }

    private async void SearchButton_Click(object sender, RoutedEventArgs e)
    {
        var query = SearchBox.Text;

        try
        {
            var product = await _bookSearch.FindByNameAsync(query);

            if (product is null)
            {
                Console.WriteLine($"No book found matching '{query}'.");
                return;
            }

            Console.WriteLine($"Found: {product.Name} by {product.Author} (ID: {product.Id})");
        }
        catch (HttpRequestException ex)
        {
            Console.WriteLine($"API request failed: {ex.Message}");
        }
    }
}