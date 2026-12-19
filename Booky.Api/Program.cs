using Backend.Api.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddBookyDatabase(builder.Configuration);
builder.Services.AddBookyServices();
builder.Services.AddBookyJwtAuthentication(builder.Configuration);
builder.Services.AddHttpClient();
builder.Services.AddControllers();

var app = builder.Build();

app.UseBookyPipeline();
app.Run();

public partial class Program { } // Test access