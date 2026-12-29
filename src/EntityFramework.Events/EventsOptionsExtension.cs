using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using Microsoft.EntityFrameworkCore.Metadata.Conventions.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

/// <summary>
///     Puts the outbox and the inbox in the model of a DbContext and watches its commits, from outside the context. A convention adds the model, as Entity Framework Core's own finds the
///     DbSets of a context: it needs no service an application may have replaced itself, and <c>OnModelCreating</c> comes after it.
/// </summary>
internal sealed class EventsOptionsExtension : IDbContextOptionsExtension
{
    public DbContextOptionsExtensionInfo Info => field ??= new ExtensionInfo(this);

    public void ApplyServices(IServiceCollection services) =>
        new EntityFrameworkServicesBuilder(services)
           .TryAdd<IConventionSetPlugin, ConventionSetPlugin>()
           .TryAdd<IInterceptor, CommitInterceptor>(provider => provider.GetRequiredService<CommitInterceptor>())
           .TryAdd<IResettableService, CommitInterceptor>(provider => provider.GetRequiredService<CommitInterceptor>())
           .TryAddProviderSpecificServices(map => map.TryAddScoped<CommitInterceptor, CommitInterceptor>());

    public void Validate(IDbContextOptions options) { }

    private sealed class ExtensionInfo(IDbContextOptionsExtension extension) : DbContextOptionsExtensionInfo(extension)
    {
        public override bool IsDatabaseProvider => false;

        public override string LogFragment => "using LaunchPad events ";

        public override int GetServiceProviderHashCode() => 0;

        public override bool ShouldUseSameServiceProvider(DbContextOptionsExtensionInfo other) => other is ExtensionInfo;

        public override void PopulateDebugInfo(IDictionary<string, string> debugInfo) => debugInfo["LaunchPad:Events"] = "1";
    }

    private sealed class ConventionSetPlugin : IConventionSetPlugin
    {
        public ConventionSet ModifyConventions(ConventionSet conventionSet)
        {
            var convention = new EventsConvention(conventionSet);
            conventionSet.Add(convention);
            // Before the convention that gives every property its type, after everything the application says.
            conventionSet.ModelFinalizingConventions.Insert(0, convention);
            return conventionSet;
        }
    }

    private sealed class EventsConvention(ConventionSet conventions) : IModelInitializedConvention, IModelFinalizingConvention
    {
        public void ProcessModelInitialized(IConventionModelBuilder modelBuilder, IConventionContext<IConventionModelBuilder> context) => EventsModel.Configure(modelBuilder);

        public void ProcessModelFinalizing(IConventionModelBuilder modelBuilder, IConventionContext<IConventionModelBuilder> context)
        {
            if (IsOfHistory(modelBuilder.Metadata)) EventsModel.Remove(modelBuilder);
            else EventsModel.KeepTimes((IMutableModel)modelBuilder.Metadata);
        }

        // Entity Framework Core makes the table of its migrations from a model of its own, which it builds with the conventions of the context but
        // the one that finds the DbSets. With LaunchPad's tables in it, it would make them before the application's first migration does, which
        // then fails. An application can have either of the two in its own model, but hardly both.
        private bool IsOfHistory(IConventionModel model) =>
            model.FindEntityType(typeof(HistoryRow)) is { } && !conventions.ModelInitializedConventions.Any(convention => convention is DbSetFindingConvention);
    }
}
