using EntityFramework.Events.Tests.Sender;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Design.Internal;
using Microsoft.EntityFrameworkCore.Migrations.Design;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Npgsql.EntityFrameworkCore.PostgreSQL.Design.Internal;

using Rocket.Surgery.LaunchPad.EntityFramework.Events;
using Rocket.Surgery.LaunchPad.Events;

namespace EntityFramework.Events.Tests;

/// <summary>
///     The outbox and its lease are part of the application's own model, so its migrations make their tables.
/// </summary>
public class OutboxMigrationTests
{
    // The trace columns are there from the first migration: a column added later would be a migration in every application.
    [Test]
    public async Task Should_Be_In_The_Applications_First_Migration()
    {
        using var host = Application.CreateBuilder("Host=nowhere", _ => new FakeSender()).Build();
        await using var scope = host.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<LaunchContext>();

        // What dotnet ef migrations add does.
#pragma warning disable EF1001 // Internal EF Core API usage: the only way to it but the tool itself.
        var services = new ServiceCollection();
        services.AddEntityFrameworkDesignTimeServices(new OperationReporter(null)).AddDbContextDesignTimeServices(context);
        new NpgsqlDesignTimeServices().ConfigureDesignTimeServices(services);
#pragma warning restore EF1001
        await using var design = services.BuildServiceProvider();
        await using var designScope = design.CreateAsyncScope();
        var migration = designScope.ServiceProvider.GetRequiredService<IMigrationsScaffolder>().ScaffoldMigration("Initial", "Sample");

        // The class is named after the time.
        await Verify(migration.MigrationCode.Replace(migration.MigrationId, "Initial", StringComparison.Ordinal), "cs");
    }

    // The application's own configuration comes last, and asking for the tables twice is asking once.
    [Test]
    public async Task Should_Let_OnModelCreating_Decide()
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        builder.Services.AddDbContext<ConfiguredContext>(options => options.UseNpgsql("Host=nowhere"));
        builder.Services.AddOutboxEvent<ConfiguredContext, Launched>(Application.EventHost, nameof(Launched), _ => new FakeSender());
        using var host = builder.Build();
        await using var scope = host.Services.CreateAsyncScope();

        var model = scope.ServiceProvider.GetRequiredService<ConfiguredContext>().Model;

        await model.GetEntityTypes().Select(entity => entity.GetSchemaQualifiedTableName()!).Should().BeEquivalentTo(["events.outbox", "events.LaunchPadOutboxLease"]);
    }

    // Without the application's services, as an IDesignTimeDbContextFactory makes a context.
    [Test]
    public async Task Should_Be_In_The_Model_Without_The_Joint()
    {
        await using var context = new ConfiguredContext(new DbContextOptionsBuilder<ConfiguredContext>().UseNpgsql("Host=nowhere").Options);

        await context.Model.GetEntityTypes().Select(entity => entity.ClrType).Should().BeEquivalentTo([typeof(OutboxMessage), typeof(OutboxLease)]);
    }

    private sealed class ConfiguredContext(DbContextOptions<ConfiguredContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("events").AddLaunchPadEvents();
            modelBuilder.Entity<OutboxMessage>().ToTable("outbox");
        }
    }
}
