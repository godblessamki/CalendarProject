namespace CalendarApp.Tests.TestHelpers;

using CalendarApp.Infrastructure.Data;
using CalendarApp.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

/// <summary>SQL Server database with the full model (see <see cref="SqlServerTestDatabase"/>); dropped on dispose.</summary>
public sealed class TestDatabase : IDisposable
{
    public const string AliceId = "alice";
    public const string BobId = "bob";
    public const string CarolId = "carol";

    private readonly SqlServerTestDatabase _database = new();

    public TestDatabase()
    {
        Options = _database.Options;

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
            NewUser(AliceId, "alice@test.com", "Alice", "Novak"),
            NewUser(BobId, "bob@test.com", "Bob", "Kovac"),
            NewUser(CarolId, "carol@test.com", "Carol", "Horvath"));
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

    public void Dispose() => _database.Dispose();
}
