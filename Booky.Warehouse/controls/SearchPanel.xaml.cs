using System.Net.Http;
using System.Windows;
using System.Windows.Controls;

namespace Warehouse;

public partial class SearchPanel : UserControl
{
    private ProductSearchService? _bookSearch;

    public event EventHandler<ProductDto>? BookFound;

    public SearchPanel()
    {
        InitializeComponent();
    }

    public void Initialize(ProductSearchService bookSearch) => _bookSearch = bookSearch;

    private async void SearchButton_Click(object sender, RoutedEventArgs e)
    {
        if (_bookSearch is null) return;

        try
        {
            var product = await _bookSearch.FindByNameAsync(SearchBox.Text);

            if (product is null)
            {
                ResultText.Text = $"No book found matching '{SearchBox.Text}'.";
                return;
            }

            ResultText.Text = $"Found: {product.Name} by {product.Author} (ID: {product.Id})";
            BookFound?.Invoke(this, product);
        }
        catch (HttpRequestException ex)
        {
            ResultText.Text = $"API request failed: {ex.Message}";
        }
    }
}