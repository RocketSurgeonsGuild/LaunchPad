using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using Microsoft.EntityFrameworkCore.Metadata.Conventions.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework;

/// <summary>
///     Puts the outbox in the model of a DbContext, from outside the context. A convention adds the model, as Entity Framework Core's own finds the
///     DbSets of a context: it needs no service an application may have replaced itself, and <c>OnModelCreating</c> comes after it.
/// </summary>
internal sealed class OutboxOptionsExtension : IDbContextOptionsExtension
{
    public DbContextOptionsExtensionInfo Info => field ??= new ExtensionInfo(this);

    public void ApplyServices(IServiceCollection services) => new EntityFrameworkServicesBuilder(services).TryAdd<IConventionSetPlugin, OutboxConventionSetPlugin>();

    public void Validate(IDbContextOptions options) { }

    private sealed class ExtensionInfo(IDbContextOptionsExtension extension) : DbContextOptionsExtensionInfo(extension)
    {
        public override bool IsDatabaseProvider => false;

        public override string LogFragment => "using LaunchPad outbox ";

        public override int GetServiceProviderHashCode() => 0;

        public override bool ShouldUseSameServiceProvider(DbContextOptionsExtensionInfo other) => other is ExtensionInfo;

        public override void PopulateDebugInfo(IDictionary<string, string> debugInfo) => debugInfo["LaunchPad:Outbox"] = "1";
    }

    private sealed class OutboxConventionSetPlugin : IConventionSetPlugin
    {
        public ConventionSet ModifyConventions(ConventionSet conventionSet) => OutboxModel.Tables.AddTo(conventionSet);
    }
}
