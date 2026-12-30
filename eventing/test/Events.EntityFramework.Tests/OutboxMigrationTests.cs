using Events.EntityFramework.Tests.Sender;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Design.Internal;
using Microsoft.EntityFrameworkCore.Migrations.Design;
using Microsoft.EntityFrameworkCore.Sqlite.Design.Internal;
using Microsoft.EntityFrameworkCore.SqlServer.Design.Internal;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql.EntityFrameworkCore.PostgreSQL.Design.Internal;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework;
using Rocket.Surgery.LaunchPad.Events.EntityFramework;
using Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework;

namespace Events.EntityFramework.Tests;

/// <summary>
///     The outbox, its lease and the inbox are part of the application's own model, so its migrations make their tables.
/// </summary>
public class OutboxMigrationTests
{
    // The trace columns are there from the first migration: a column added later would be a migration in every application.
    [Test]
    public async Task Should_Be_In_The_Applications_First_Migration()
    {
        using var host = Application.CreateBuilder(DatabaseKind.PostgreSql, "Host=nowhere", _ => new FakeSender()).Build();
        await using var scope = host.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<LaunchContext>();

        await Verify(Migration(context), "cs");
    }

    [Test]
    public async Task Should_Be_In_The_First_Migration_On_SqlServer()
    {
        using var host = Application.CreateBuilder(DatabaseKind.SqlServer, "Server=nowhere", _ => new FakeSender()).Build();
        await using var scope = host.Services.CreateAsyncScope();

        await Verify(Migration(scope.ServiceProvider.GetRequiredService<LaunchContext>()), "cs");
    }

    [Test]
    public async Task Should_Be_In_The_First_Migration_On_Sqlite()
    {
        using var host = Application.CreateBuilder(DatabaseKind.Sqlite, "Data Source=nowhere", _ => new FakeSender()).Build();
        await using var scope = host.Services.CreateAsyncScope();

        await Verify(Migration(scope.ServiceProvider.GetRequiredService<LaunchContext>()), "cs");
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

        await model.GetEntityTypes().Select(entity => entity.GetSchemaQualifiedTableName()!).Should().BeEquivalentTo(["events.outbox", "events.LaunchPadOutboxLease", "events.LaunchPadInbox"]);
    }

    // One table or all: an application that only receives has the same migrations as one that only sends, whichever of the two adds them.
    [Test]
    public async Task Should_Be_The_Same_For_An_Application_That_Only_Receives()
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        builder.Services.AddDbContext<ConfiguredContext>(options => options.UseNpgsql("Host=nowhere"));
        builder.Services.AddInboxEvent<ConfiguredContext, Launched>("crew", nameof(Launched));
        using var host = builder.Build();
        await using var scope = host.Services.CreateAsyncScope();
        await using var made = new ConfiguredContextFactory().CreateDbContext([]);

        await Migration(scope.ServiceProvider.GetRequiredService<ConfiguredContext>()).Should().BeEqualTo(Migration(made));
    }

    // The tables are the same whichever of the packages puts them in the model, or both, or the application itself.
    [Test]
    public async Task Should_Be_The_Same_Whichever_Package_Adds_Them()
    {
        var sends = await Added(services => services.AddOutboxEvent<BareContext, Launched>(Application.EventHost, nameof(Launched), _ => new FakeSender()));
        var receives = await Added(services => services.AddInboxEvent<BareContext, Launched>("crew", nameof(Launched)));
        var both = await Added(
            services => services.AddOutboxEvent<BareContext, Launched>(Application.EventHost, nameof(Launched), _ => new FakeSender())
                                .AddInboxEvent<BareContext, Launched>("crew", nameof(Launched))
        );
        await using var byHand = new BareContext(new DbContextOptionsBuilder<BareContext>().UseNpgsql("Host=nowhere").Options, model => model.AddLaunchPadEvents());

        await sends.Split("CreateTable(").Length.Should().BeEqualTo(4);
        await receives.Should().BeEqualTo(sends);
        await both.Should().BeEqualTo(sends);
        await Migration(byHand).Should().BeEqualTo(sends);

        static async Task<string> Added(Action<IServiceCollection> add)
        {
            var builder = Host.CreateEmptyApplicationBuilder(new());
            builder.Services.AddDbContext<BareContext>(options => options.UseNpgsql("Host=nowhere"));
            add(builder.Services);
            using var host = builder.Build();
            await using var scope = host.Services.CreateAsyncScope();
            return Migration(scope.ServiceProvider.GetRequiredService<BareContext>());
        }
    }

    // Without the application's services, as an IDesignTimeDbContextFactory makes a context.
    [Test]
    public async Task Should_Be_In_The_Model_Without_The_Joint()
    {
        await using var context = new ConfiguredContext(new DbContextOptionsBuilder<ConfiguredContext>().UseNpgsql("Host=nowhere").Options);

        await context.Model.GetEntityTypes().Select(entity => entity.ClrType).Should().BeEquivalentTo([typeof(OutboxMessage), typeof(OutboxLease), typeof(InboxMessage)]);
    }

    // A factory makes the context without the joint, so its own OnModelCreating has the tables (LPAD5001). With the joint too they are added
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

        await migration.Split("CreateTable(").Length.Should().BeEqualTo(4);
        await migration.Should().Contain("name: \"outbox\"");
        await migration.Should().Contain("name: \"LaunchPadOutboxLease\"");
        await migration.Should().Contain("name: \"LaunchPadInbox\"");
        await migration.Should().BeEqualTo(Migration(scope.ServiceProvider.GetRequiredService<ConfiguredContext>()));
    }

    // What dotnet ef migrations add does.
    private static string Migration(DbContext context)
    {
#pragma warning disable EF1001 // Internal EF Core API usage: the only way to it but the tool itself.
        var services = new ServiceCollection();
        services.AddEntityFrameworkDesignTimeServices(new OperationReporter(null)).AddDbContextDesignTimeServices(context);
        IDesignTimeServices provider = context.Database.IsSqlServer() ? new SqlServerDesignTimeServices() : context.Database.IsSqlite() ? new SqliteDesignTimeServices() : new NpgsqlDesignTimeServices();
        provider.ConfigureDesignTimeServices(services);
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

    private sealed class BareContext(DbContextOptions<BareContext> options, Action<ModelBuilder>? configure = null) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder) => configure?.Invoke(modelBuilder);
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
