using System.Collections.ObjectModel;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Booky.Contracts;

namespace Warehouse;

public sealed class EditableProductRow
{
    public required string Id { get; init; }
    public required string Name { get; set; }
    public required string Author { get; set; }
    public required string Description { get; set; }
    public required string Category { get; set; }
    public required int PriceInCents { get; set; }
    public string? FilePath { get; set; }
    public string? ImagePath { get; set; }
    public required int Length { get; set; }
    public required bool IsAvailableForPurchase { get; set; }

    public static EditableProductRow FromDto(ProductDto dto) => new()
    {
        Id = dto.Id,
        Name = dto.Name,
        Author = dto.Author,
        Description = dto.Description,
        Category = dto.Category,
        PriceInCents = dto.PriceInCents,
        FilePath = null,
        ImagePath = dto.ImagePath,
        Length = dto.Length,
        IsAvailableForPurchase = dto.IsAvailableForPurchase
    };

    public UpdateProductRequest ToUpdateRequest() => new(
        Name,
        Author,
        Description,
        Category,
        PriceInCents,
        FilePath,
        ImagePath
    );
}

public partial class SearchPanel : UserControl
{
    private readonly ObservableCollection<EditableProductRow> _rows = [];
    private ProductSearchService? _bookSearch;
    private ProductUpdateService? _productUpdate;

    public event EventHandler<ProductDto>? BookFound;

    public SearchPanel()
    {
        InitializeComponent();
        ProductGrid.ItemsSource = _rows;
    }

    public void Initialize(ProductSearchService bookSearch, ProductUpdateService? productUpdate = null)
    {
        _bookSearch = bookSearch;
        _productUpdate = productUpdate;
        UpdateButton.IsEnabled = _productUpdate is not null && _rows.Count > 0;
    }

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
            _rows.Clear();

            if (product is null)
            {
                UpdateButton.IsEnabled = false;
                ResultText.Text = $"No book found matching '{SearchBox.Text}'.";
                return;
            }

            _rows.Add(EditableProductRow.FromDto(product));
            ProductGrid.SelectedIndex = 0;
            UpdateButton.IsEnabled = _productUpdate is not null;
            ResultText.Text = $"Found: {product.Name} by {product.Author}";
            BookFound?.Invoke(this, product);
        }
        catch (HttpRequestException ex)
        {
            _rows.Clear();
            UpdateButton.IsEnabled = false;
            ResultText.Text = $"API request failed: {ex.Message}";
        }
    }

    private async void UpdateButton_Click(object sender, RoutedEventArgs e)
    {
        if (_productUpdate is null) return;

        // Commit any active cell/row edit before reading the row values
        ProductGrid.CommitEdit(DataGridEditingUnit.Cell, true);
        ProductGrid.CommitEdit(DataGridEditingUnit.Row, true);

        var row = ProductGrid.SelectedItem as EditableProductRow ?? _rows.FirstOrDefault();
        if (row is null) return;

        UpdateButton.IsEnabled = false;
        SearchButton.IsEnabled = false;

        try
        {
            var success = await _productUpdate.UpdateProductAsync(row.Id, row.ToUpdateRequest());
            ResultText.Text = success
                ? $"Updated '{row.Name}' (ID: {row.Id})."
                : $"Could not update '{row.Name}' (not found or invalid input).";
        }
        catch (HttpRequestException ex)
        {
            ResultText.Text = $"Update failed: {ex.Message}";
        }
        finally
        {
            SearchButton.IsEnabled = true;
            UpdateButton.IsEnabled = _productUpdate is not null && _rows.Count > 0;
        }
    }
}