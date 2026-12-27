// TestDb.cs
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

// Called directly for tests
public sealed class TestDb : IDisposable
{
    private readonly SqliteConnection? _connection;   // only used for SQLite
    public AppDbContext Context { get; }

    public TestDb()
    {
        var server = Environment.GetEnvironmentVariable("BOOKY_TEST_SQLSERVER");

        if (!string.IsNullOrWhiteSpace(server))
        {
            // SQL Server: a new database with a unique name for each test
            var connectionString = new SqlConnectionStringBuilder(server)
            {
                InitialCatalog = $"BookyTest_{Guid.NewGuid():N}"
            }.ConnectionString;

            var sqlOptions = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure())
                .Options;

            Context = new AppDbContext(sqlOptions);
            Context.Database.Migrate();   // creates the database and its tables
            return;
        }

        // SQLite: the in-memory database lives as long as this connection
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new AppDbContext(options);
        Context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        if (Context.Database.IsSqlServer())
            Context.Database.EnsureDeleted();

        Context.Dispose();
        _connection?.Dispose();
    }
}