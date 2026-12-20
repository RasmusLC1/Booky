using System.Net.Http.Headers;
using Booky.Warehouse.Components;
using Warehouse;
using Booky.Warehouse.Services;
using Booky.Warehouse.Components.Shared;


var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var apiBaseUrl = builder.Configuration["Api:BaseUrl"]
    ?? throw new InvalidOperationException("Api:BaseUrl is missing.");

void ConfigureApi(HttpClient client)
{
    client.BaseAddress = new Uri(apiBaseUrl);
    AddHeaderFromEnv(client, "X-Internal-Key", "BOOKY_INTERNAL_API_KEY");
    AddHeaderFromEnv(client, "X-Warehouse-Key", "BOOKY_WAREHOUSE_API_KEY");
}

builder.Services.AddScoped<TokenStore>();
builder.Services.AddTransient<BearerTokenHandler>();
builder.Services.AddHttpClient<ProductSearchService>(ConfigureApi);
builder.Services.AddHttpClient<ProductUpdateService>(ConfigureApi);
builder.Services.AddHttpClient<ProductCreateService>(ConfigureApi);
builder.Services.AddHttpClient<WarehouseAuthService>(ConfigureApi);
builder.Services.AddHttpClient<EmployeeCreateService>(ConfigureApi);
builder.Services.AddHttpClient<GetEmployeeByEmailService>(ConfigureApi);
builder.Services.AddHttpClient<EmployeePasswordResetService>(ConfigureApi);

builder.Services.AddHttpClient<ApiResponseReader>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
    AddHeaderFromEnv(client, "X-Internal-Key", "BOOKY_INTERNAL_API_KEY");
    AddHeaderFromEnv(client, "X-Warehouse-Key", "BOOKY_WAREHOUSE_API_KEY");
})
.AddHttpMessageHandler<BearerTokenHandler>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

static void AddHeaderFromEnv(HttpClient client, string header, string envVar)
{
    var value = Environment.GetEnvironmentVariable(envVar);
    if (!string.IsNullOrWhiteSpace(value))
    {
        client.DefaultRequestHeaders.TryAddWithoutValidation(header, value);
    }
}