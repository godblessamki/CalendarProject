namespace CalendarApp.Infrastructure.Data;

/// <summary>Startup database initialization, bound from the "Database" section of appsettings.json.</summary>
public class DatabaseInitializationOptions
{
    public const string SectionName = "Database";

    /// <summary>Apply pending EF Core migrations at startup (creates the database when missing).</summary>
    public bool ApplyMigrations { get; set; } = true;

    /// <summary>Seed demo accounts, default categories and sample data (each part only when missing).</summary>
    public bool SeedDemoData { get; set; } = true;
}
