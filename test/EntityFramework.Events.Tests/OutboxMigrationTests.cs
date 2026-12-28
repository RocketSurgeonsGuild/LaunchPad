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

        await Verify(Migration(context), "cs");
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

    // A factory makes the context without the joint, so its own OnModelCreating has the tables (LPAD4035). With the joint too they are added
    // once: the application makes the same migration.
    [Test]
    public async Task Should_Be_In_A_Migration_Made_Through_A_Design_Time_Factory()
    {
        await using var made = new ConfiguredContextFactory().CreateDbContext([]);
        var builder = Host.CreateEmptyApplicationBuilder(new());
        builder.Services.AddDbContext<ConfiguredContext>(options => options.UseNpgsql("Host=nowhere"));
        builder.Services.AddOutboxEvent<ConfiguredContext, Launched>(Application.EventHost, nameof(Launched), _ => new FakeSender());
        using var host = builder.Build();
        await using var scope = host.Services.CreateAsyncScope();

        var migration = Migration(made);

        await migration.Split("CreateTable(").Length.Should().BeEqualTo(3);
        await migration.Should().Contain("name: \"outbox\"");
        await migration.Should().Contain("name: \"LaunchPadOutboxLease\"");
        await migration.Should().BeEqualTo(Migration(scope.ServiceProvider.GetRequiredService<ConfiguredContext>()));
    }

    // What dotnet ef migrations add does.
    private static string Migration(DbContext context)
    {
#pragma warning disable EF1001 // Internal EF Core API usage: the only way to it but the tool itself.
        var services = new ServiceCollection();
        services.AddEntityFrameworkDesignTimeServices(new OperationReporter(null)).AddDbContextDesignTimeServices(context);
        new NpgsqlDesignTimeServices().ConfigureDesignTimeServices(services);
#pragma warning restore EF1001
        using var design = services.BuildServiceProvider();
        using var designScope = design.CreateScope();
        var migration = designScope.ServiceProvider.GetRequiredService<IMigrationsScaffolder>().ScaffoldMigration("Initial", "Sample");

        // The class is named after the time.
        return migration.MigrationCode.Replace(migration.MigrationId, "Initial", StringComparison.Ordinal);
    }

    private sealed class ConfiguredContextFactory : IDesignTimeDbContextFactory<ConfiguredContext>
    {
        public ConfiguredContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<ConfiguredContext>().UseNpgsql("Host=nowhere").Options);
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
