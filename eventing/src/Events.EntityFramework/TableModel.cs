using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Rocket.Surgery.LaunchPad.Events.EntityFramework;

/// <summary>
///     Tables LaunchPad adds to an application's model, and so to its migrations: those of the outbox, or that of the inbox.
/// </summary>
/// <remarks>
///     It says as much as the attributes of an entity would and no more, whenever it runs: the application's <c>OnModelCreating</c> can change any
///     of it but the times, such as a table's name, before or after. The tables are the same whether an event host or a call in
///     <c>OnModelCreating</c> adds them.
/// </remarks>
internal abstract class TableModel
{
    /// <summary>The type of each table, with the properties that hold a time.</summary>
    protected abstract IReadOnlyList<(Type Entity, string[] Times)> Entities { get; }

    protected abstract void Configure(IConventionModelBuilder model);

    /// <summary>Adds the tables in <c>OnModelCreating</c>.</summary>
    public void AddTo(ModelBuilder model)
    {
        Configure(model.GetInfrastructure());
        KeepTimes(model.Model);
    }

    /// <summary>Adds the tables to every model that is built with the conventions, but that of the migrations' own table.</summary>
    public ConventionSet AddTo(ConventionSet conventions)
    {
        var convention = new Convention(this, conventions);
        conventions.Add(convention);
        // Before the convention that gives every property its type, after everything the application says.
        conventions.ModelFinalizingConventions.Insert(0, convention);
        return conventions;
    }

    protected static void Key(IConventionEntityTypeBuilder entity, string name, ValueGenerated valueGenerated)
    {
        if (Property(entity, name) is not { } property) return;
        entity.PrimaryKey([property.Metadata], fromDataAnnotation: true);
        property.ValueGenerated(valueGenerated, fromDataAnnotation: true);
    }

    protected static void MaxLength(IConventionEntityTypeBuilder entity, string name, int length) => Property(entity, name)?.HasMaxLength(length, fromDataAnnotation: true);

    protected static IConventionPropertyBuilder? Property(IConventionEntityTypeBuilder entity, string name) =>
        entity.Property(entity.Metadata.ClrType.GetProperty(name)!, fromDataAnnotation: true);

    private void Remove(IConventionModelBuilder model)
    {
        foreach (var (type, _) in Entities)
        {
            if (model.Metadata.FindEntityType(type) is { } entity) model.HasNoEntityType(entity, fromDataAnnotation: true);
        }
    }

    // Makes the times what the outbox and the inbox compare with the database's clock: UTC, as exact as the database can be. A rule the
    // application has for its own times, such as a converter to a number or a precision of seconds, would stop the sender or end its lease
    // early, so it doesn't reach these.
    private void KeepTimes(IMutableModel model)
    {
        foreach (var (entity, times) in Entities)
        {
            foreach (var name in times)
            {
                if (model.FindEntityType(entity)?.FindProperty(name) is not { } property) continue;
                property.SetProviderClrType(null);
                property.SetValueComparer((ValueComparer?)null);
                property.SetColumnType(null);
                property.SetPrecision(null);
                property.SetValueConverter(new UtcConverter());
            }
        }
    }

    /// <summary>
    ///     Keeps a time as a <see cref="DateTime" /> in UTC, as SQLite can't compare a <see cref="DateTimeOffset" />. Most databases give it back
    ///     without saying that it is UTC, and PostgreSQL takes no other.
    /// </summary>
    private sealed class UtcConverter() : ValueConverter<DateTimeOffset, DateTime>(
        time => time.UtcDateTime,
        time => new(DateTime.SpecifyKind(time, DateTimeKind.Utc))
    );

    private sealed class Convention(TableModel tables, ConventionSet conventions) : IModelInitializedConvention, IModelFinalizingConvention
    {
        public void ProcessModelInitialized(IConventionModelBuilder modelBuilder, IConventionContext<IConventionModelBuilder> context) => tables.Configure(modelBuilder);

        public void ProcessModelFinalizing(IConventionModelBuilder modelBuilder, IConventionContext<IConventionModelBuilder> context)
        {
            if (IsOfHistory(modelBuilder.Metadata)) tables.Remove(modelBuilder);
            else tables.KeepTimes((IMutableModel)modelBuilder.Metadata);
        }

        // Entity Framework Core makes the table of its migrations from a model of its own, which it builds with the conventions of the context but
        // the one that finds the DbSets. With LaunchPad's tables in it, it would make them before the application's first migration does, which
        // then fails. An application can have either of the two in its own model, but hardly both.
        private bool IsOfHistory(IConventionModel model) =>
            model.FindEntityType(typeof(HistoryRow)) is { } && !conventions.ModelInitializedConventions.Any(convention => convention is DbSetFindingConvention);
    }
}
