using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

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

    private async void SearchBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Return)
            return;

        e.Handled = true;
        await ExecuteSearchAsync();
    }

    private async void SearchButton_Click(object sender, RoutedEventArgs e)
    {
        await ExecuteSearchAsync();
    }

    private async Task ExecuteSearchAsync()
    {
        if (_bookSearch is null) return;

        try
        {
            var product = await _bookSearch.FindByNameAsync(SearchBox.Text);

            if (product is null)
            {
                ProductGrid.ItemsSource = null;
                ResultText.Text = $"No book found matching '{SearchBox.Text}'.";
                return;
            }

            ProductGrid.ItemsSource = new[] { product };
            ResultText.Text = $"Found: {product.Name} by {product.Author}";
            BookFound?.Invoke(this, product);
        }
        catch (HttpRequestException ex)
        {
            ProductGrid.ItemsSource = null;
            ResultText.Text = $"API request failed: {ex.Message}";
        }
    }
}