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
        using var host = EveryTable.CreateBuilder(DatabaseKind.PostgreSql, "Host=nowhere").Build();
        await using var scope = host.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<LaunchContext>();

        await Verify(Migration(context), "cs");
    }

    [Test]
    public async Task Should_Be_In_The_First_Migration_On_SqlServer()
    {
        using var host = EveryTable.CreateBuilder(DatabaseKind.SqlServer, "Server=nowhere").Build();
        await using var scope = host.Services.CreateAsyncScope();

        await Verify(Migration(scope.ServiceProvider.GetRequiredService<LaunchContext>()), "cs");
    }

    [Test]
    public async Task Should_Be_In_The_First_Migration_On_Sqlite()
    {
        using var host = EveryTable.CreateBuilder(DatabaseKind.Sqlite, "Data Source=nowhere").Build();
        await using var scope = host.Services.CreateAsyncScope();

        await Verify(Migration(scope.ServiceProvider.GetRequiredService<LaunchContext>()), "cs");
    }

    // The application's own configuration comes last, and asking for the tables twice is asking once.
    [Test]
    public async Task Should_Let_OnModelCreating_Decide()
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        builder.Services.AddDbContext<ConfiguredContext>(options => options.UseDatabase(DatabaseKind.PostgreSql, "Host=nowhere"));
        builder.Services.AddOutboxEvents<ConfiguredContext>(Application.Describe(Application.Sends<Launched>()), (_, _) => new FakeSender());
        builder.Services.AddInboxEvent<ConfiguredContext, Launched>("crew", nameof(Launched));
        using var host = builder.Build();
        await using var scope = host.Services.CreateAsyncScope();

        var model = scope.ServiceProvider.GetRequiredService<ConfiguredContext>().Model;

        await model.GetEntityTypes().Select(entity => entity.GetSchemaQualifiedTableName()!).Should().BeEquivalentTo(["events.outbox", "events.LaunchPadOutboxLease", "events.LaunchPadInbox"]);
    }

    // An application that sends has the outbox and its lease, and one that receives the inbox. The tables are the same whether the event hosts
    // put them in the model or the application itself.
    [Test]
    public async Task Should_Have_Only_The_Tables_An_Application_Uses()
    {
        var sends = await Added(services => services.AddOutboxEvents<BareContext>(Application.Describe(Application.Sends<Launched>()), (_, _) => new FakeSender()));
        var receives = await Added(services => services.AddInboxEvent<BareContext, Launched>("crew", nameof(Launched)));
        var both = await Added(
            services => services.AddOutboxEvents<BareContext>(Application.Describe(Application.Sends<Launched>()), (_, _) => new FakeSender())
                                .AddInboxEvent<BareContext, Launched>("crew", nameof(Launched))
        );

        await sends.Split("CreateTable(").Length.Should().BeEqualTo(3);
        await sends.Should().NotContain("LaunchPadInbox");
        await receives.Split("CreateTable(").Length.Should().BeEqualTo(2);
        await receives.Should().Contain("LaunchPadInbox");
        await both.Split("CreateTable(").Length.Should().BeEqualTo(4);
        await ByHand(model => model.AddLaunchPadEvents()).Should().BeEqualTo(sends);
        await ByHand(model => model.AddLaunchPadInbox()).Should().BeEqualTo(receives);
        await ByHand(model => model.AddLaunchPadEvents().AddLaunchPadInbox().AddLaunchPadEvents()).Should().BeEqualTo(both);

        // A model is kept for the type of its context, so each of these needs one that Entity Framework Core hasn't seen.
        static string ByHand(Action<ModelBuilder> configure)
        {
            using var context = new BareContext(new DbContextOptionsBuilder<BareContext>().UseDatabase(DatabaseKind.PostgreSql, "Host=nowhere").EnableServiceProviderCaching(false).Options, configure);
            return Migration(context);
        }

        static async Task<string> Added(Action<IServiceCollection> add)
        {
            var builder = Host.CreateEmptyApplicationBuilder(new());
            builder.Services.AddDbContext<BareContext>(options => options.UseDatabase(DatabaseKind.PostgreSql, "Host=nowhere"));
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
        await using var context = new ConfiguredContext(new DbContextOptionsBuilder<ConfiguredContext>().UseDatabase(DatabaseKind.PostgreSql, "Host=nowhere").Options);

        await context.Model.GetEntityTypes().Select(entity => entity.ClrType).Should().BeEquivalentTo([typeof(OutboxMessage), typeof(OutboxLease), typeof(InboxMessage)]);
    }

    // A factory makes the context without the joint, so its own OnModelCreating has the tables (LPAD5001). With the joint too they are added
    // once: the application makes the same migration.
    [Test]
    public async Task Should_Be_In_A_Migration_Made_Through_A_Design_Time_Factory()
    {
        await using var made = new ConfiguredContextFactory().CreateDbContext([]);
        var builder = Host.CreateEmptyApplicationBuilder(new());
        builder.Services.AddDbContext<ConfiguredContext>(options => options.UseDatabase(DatabaseKind.PostgreSql, "Host=nowhere"));
        builder.Services.AddOutboxEvents<ConfiguredContext>(Application.Describe(Application.Sends<Launched>()), (_, _) => new FakeSender());
        builder.Services.AddInboxEvent<ConfiguredContext, Launched>("crew", nameof(Launched));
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
        public ConfiguredContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<ConfiguredContext>().UseDatabase(DatabaseKind.PostgreSql, "Host=nowhere").Options);
    }

    private sealed class BareContext(DbContextOptions<BareContext> options, Action<ModelBuilder>? configure = null) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder) => configure?.Invoke(modelBuilder);
    }

    private sealed class ConfiguredContext(DbContextOptions<ConfiguredContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("events").AddLaunchPadEvents().AddLaunchPadInbox();
            modelBuilder.Entity<OutboxMessage>().ToTable("outbox");
        }
    }
}
