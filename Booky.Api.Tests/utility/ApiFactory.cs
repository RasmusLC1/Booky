using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

// Called through web requests
public class ApiFactory : WebApplicationFactory<Program>
{
    public const string Key = "test-key";

    private static readonly string? SqlServer = Environment.GetEnvironmentVariable("BOOKY_TEST_SQLSERVER");
    private static bool UseSqlServer => !string.IsNullOrWhiteSpace(SqlServer);

    private readonly string _db = CreateConnectionString();

    private static string CreateConnectionString()
    {
        if (!UseSqlServer)
            return $"Data Source=test-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";

        return new SqlConnectionStringBuilder(SqlServer)
        {
            InitialCatalog = $"BookyTest_{Guid.NewGuid():N}"
        }.ConnectionString;
    }

    private readonly object _schemaLock = new();
    private bool _schemaCreated;
    private SqliteConnection? _keepAlive;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("InternalApiKey", Key);
        builder.UseSetting("Jwt:Key", "test-signing-key-of-at-least-32-characters");
        builder.UseSetting("ConnectionStrings:Default", _db);

        if (UseSqlServer)
        {
            return;
        }

        ConfigureTestDb(builder);
        OpenSqliteConnection();
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        lock (_schemaLock)
        {
            if (!_schemaCreated)
            {
                using var scope = host.Services.CreateScope();

                var database = scope.ServiceProvider.GetRequiredService<AppDbContext>().Database;

                if (UseSqlServer)
                    database.Migrate();
                else
                    database.EnsureCreated();

                _schemaCreated = true;
            }
        }

        return host;
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _keepAlive?.Dispose();
            _keepAlive = null;
        }

        base.Dispose(disposing);

        DeleteTestDatabase(disposing);

        
    }

    private void DeleteTestDatabase(bool disposing)
    {
        if (disposing && UseSqlServer && _schemaCreated)
        {
            _schemaCreated = false;   // Dispose can run more than once

            var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(_db).Options;
            using var context = new AppDbContext(options);
            context.Database.EnsureDeleted();
        }
    }

    
    private void ConfigureTestDb(IWebHostBuilder builder)
    {
        // For Tests
        builder.ConfigureTestServices(services =>
        {
            // Remove the API's SQL Server setup
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            
            // Use the in-memory SQLite database instead
            services.AddDbContext<AppDbContext>(options =>
                options.UseSqlite(_db)
            );
            
        });
    }

    private void OpenSqliteConnection()
    {
        lock (_schemaLock)
        {
            if (_keepAlive is null)
            {
                _keepAlive = new SqliteConnection(_db);
                _keepAlive.Open();
            }
        }
    }

}