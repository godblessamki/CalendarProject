namespace CalendarApp.Tests.TestHelpers;

using CalendarApp.Infrastructure.Data;
using CalendarApp.Infrastructure.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

/// <summary>SQLite in-memory database with the full model; lives as long as the instance.</summary>
public sealed class TestDatabase : IDisposable
{
    public const string AliceId = "alice";
    public const string BobId = "bob";
    public const string CarolId = "carol";

    private readonly SqliteConnection _connection;

    public TestDatabase()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        Options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection)
            .Options;

        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    public DbContextOptions<ApplicationDbContext> Options { get; }

    public ApplicationDbContext CreateContext() => new(Options);

    /// <summary>Adds Alice, Bob and Carol (needed for the user foreign keys).</summary>
    public async Task SeedUsersAsync()
    {
        await using var context = CreateContext();
        context.Users.AddRange(
            NewUser(AliceId, "alice@test.sk", "Alice", "Nováková"),
            NewUser(BobId, "bob@test.sk", "Bob", "Kováč"),
            NewUser(CarolId, "carol@test.sk", "Carol", "Horváthová"));
        await context.SaveChangesAsync();
    }

    private static ApplicationUser NewUser(string id, string email, string firstName, string lastName) => new()
    {
        Id = id,
        UserName = email,
        NormalizedUserName = email.ToUpperInvariant(),
        Email = email,
        NormalizedEmail = email.ToUpperInvariant(),
        FirstName = firstName,
        LastName = lastName
    };

    public void Dispose() => _connection.Dispose();
}
