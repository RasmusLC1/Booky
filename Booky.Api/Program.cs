using Microsoft.EntityFrameworkCore;
using Backend.Api.Utility;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("Default") ?? "Data Source=booky.db";

builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlite(connectionString));
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<ProductService>();
builder.Services.AddScoped<DownloadService>();
builder.Services.AddScoped<PasswordResetService>();
builder.Services.AddScoped<AdminService>();
builder.Services.AddHttpClient();
builder.Services.AddControllers();
builder.Services.AddSingleton<ValidateFrontend>();
builder.Services.AddSingleton<ValidateWarehouse>();
builder.Services.AddSingleton<CredentialService>();


var app = builder.Build();

app.UseMiddleware<ApiAccessMiddleware>();

app.MapControllers();
app.Run();

public partial class Program { } // Test access