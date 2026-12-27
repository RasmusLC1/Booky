using Backend.Api.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddBookyDatabase(builder.Configuration);
builder.Services.AddBookyServices();
builder.Services.AddBookyJwtAuthentication(builder.Configuration);
builder.Services.AddHttpClient();
builder.Services.AddControllers();

var app = builder.Build();

if (args.FirstOrDefault() == "create-admin")
{
    using var scope = app.Services.CreateScope();
    var employees = scope.ServiceProvider.GetRequiredService<EmployeeService>();

    return await new CreateAdminCommand(employees).RunAsync(args.ElementAtOrDefault(1));
}

app.UseBookyPipeline();
app.Run();
return 0;

public partial class Program { } // Test access