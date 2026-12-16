namespace CalendarApp.Tests.TestHelpers;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.ValueGeneration;

/// <summary>
/// Tests create entities with explicit ids (<c>new Calendar { Id = 1 }</c>), which SQL Server refuses for IDENTITY columns.
/// In the test model the integer keys are therefore not identity columns: an explicit id is kept and a missing one
/// comes from a counter. Tables, foreign keys and cascade paths stay those of the real model.
/// </summary>
public sealed class TestModelCustomizer : ModelCustomizer
{
    public TestModelCustomizer(ModelCustomizerDependencies dependencies) : base(dependencies)
    {
    }

    public override void Customize(ModelBuilder modelBuilder, DbContext context)
    {
        base.Customize(modelBuilder, context);

        var generatedKeys = modelBuilder.Model.GetEntityTypes()
            .SelectMany(entityType => entityType.GetProperties())
            .Where(property => property.ClrType == typeof(int) && property.IsPrimaryKey() && property.ValueGenerated == ValueGenerated.OnAdd);

        foreach (var property in generatedKeys)
        {
            property.ValueGenerated = ValueGenerated.Never;
            property.SetValueGeneratorFactory((_, _) => new CounterValueGenerator());
        }
    }

    private sealed class CounterValueGenerator : ValueGenerator<int>
    {
        private static int _next = 100_000;

        public override bool GeneratesTemporaryValues => false;

        public override int Next(Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry entry) => Interlocked.Increment(ref _next);
    }
}
