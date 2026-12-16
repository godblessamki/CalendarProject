namespace CalendarApp.Tests.TestHelpers;

using CalendarApp.Infrastructure.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

/// <summary>
/// A throw-away SQL Server database with its own name, dropped on dispose. The server comes from the environment
/// variable <see cref="EnvironmentVariable"/> (a connection string without a database, e.g.
/// <c>Server=localhost,14330;User Id=sa;Password=...;TrustServerCertificate=True</c>). The database itself is created by
/// the test (<c>EnsureCreated</c>), so the full model, including its foreign keys and cascade paths, is checked on SQL Server.
/// </summary>
public sealed class SqlServerTestDatabase : IDisposable
{
    public const string EnvironmentVariable = "CALENDAR_TEST_SQL";

    public SqlServerTestDatabase()
    {
        var server = Environment.GetEnvironmentVariable(EnvironmentVariable);
        if (string.IsNullOrWhiteSpace(server))
        {
            throw new InvalidOperationException(
                $"Set the environment variable {EnvironmentVariable} to a SQL Server connection string without a database (see README, Tests).");
        }

        ConnectionString = new SqlConnectionStringBuilder(server)
        {
            InitialCatalog = $"CalendarTests_{Guid.NewGuid():N}"
        }.ConnectionString;
    }

    public string ConnectionString { get; }

    public DbContextOptions<ApplicationDbContext> Options =>
        Configure(new DbContextOptionsBuilder<ApplicationDbContext>()).Options;

    /// <summary>Points the context at this database, with the test model (see <see cref="TestModelCustomizer"/>).</summary>
    public DbContextOptionsBuilder<ApplicationDbContext> Configure(DbContextOptionsBuilder<ApplicationDbContext> builder)
    {
        Configure((DbContextOptionsBuilder)builder);
        return builder;
    }

    public DbContextOptionsBuilder Configure(DbContextOptionsBuilder builder) =>
        builder.UseSqlServer(ConnectionString).ReplaceService<IModelCustomizer, TestModelCustomizer>();

    public void Dispose()
    {
        using var context = new ApplicationDbContext(Options);
        context.Database.EnsureDeleted();
    }
}
