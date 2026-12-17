using System.Net.Http;
using System.Windows;

namespace Warehouse;

public partial class MainWindow : Window
{
    private static readonly HttpClient SharedHttpClient = ApiClientFactory.Create();

    public MainWindow()
    {
        InitializeComponent();
        Search.Initialize(
            new ProductSearchService(SharedHttpClient),
            new ProductUpdateService(SharedHttpClient));
    }
}