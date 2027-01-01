using Events.EntityFramework.Tests.Sender;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework;
using Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework;

namespace Events.EntityFramework.Tests;

/// <summary>
///     An application's first migration makes the tables of the outbox and the inbox in a database that has nothing yet. Entity Framework Core
///     makes the table of its migrations before that, from a model it builds with the conventions of the application's DbContext.
/// </summary>
[ClassDataSource<PostgreSql>(Shared = SharedType.PerTestSession)]
[ClassDataSource<SqlServer>(Shared = SharedType.PerTestSession)]
[ClassDataSource<Sqlite>(Shared = SharedType.PerTestSession)]
public class FirstMigrationTests(TestDatabase database) : OutboxTest(database)
{
    [Test]
    public async Task Should_Make_The_Tables_In_An_Empty_Database()
    {
        await Empty();
        using var host = Build(services => services.AddInboxEvent<MigratedContext, Launched>("crew", nameof(Launched)));
        await using var scope = host.Services.CreateAsyncScope();
        var context = Declare(scope);

        await context.Database.MigrateAsync(Cancellation);

        await ( await context.Database.GetAppliedMigrationsAsync(Cancellation) ).Should().BeEquivalentTo([First.Id]);
        await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(new Launched("39A"), cancellationToken: Cancellation);
        await context.SaveChangesAsync(Cancellation);
        await ( await context.Set<OutboxMessage>().CountAsync(Cancellation) ).Should().BeEqualTo(1);
        await ( await context.Set<OutboxLease>().CountAsync(Cancellation) ).Should().BeEqualTo(0);
        await ( await context.Set<InboxMessage>().CountAsync(Cancellation) ).Should().BeEqualTo(0);
        // A second start has nothing to do.
        await context.Database.MigrateAsync(Cancellation);
    }

    // What dotnet ef migrations script writes, for a database somebody else updates.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Make_Each_Table_Once_In_A_Script(bool isIdempotent)
    {
        if (isIdempotent) SkipSqlite("has no idempotent scripts");
        using var host = Build(services => services.AddInboxEvent<MigratedContext, Launched>("crew", nameof(Launched)));
        await using var scope = host.Services.CreateAsyncScope();
        var context = Declare(scope);

        var script = context.GetService<IMigrator>().GenerateScript(options: isIdempotent ? MigrationsSqlGenerationOptions.Idempotent : MigrationsSqlGenerationOptions.Default);

        foreach (var table in new[] { "LaunchPadOutbox", "LaunchPadOutboxLease", "LaunchPadInbox" })
        {
            var made = script.Split('\n').Count(line => line.Contains("CREATE TABLE", StringComparison.Ordinal) && ( line.Contains($"\"{table}\"", StringComparison.Ordinal) || line.Contains($"[{table}]", StringComparison.Ordinal) ));
            await made.Should().BeEqualTo(1);
        }

        await context.GetService<IHistoryRepository>().GetCreateScript().Should().NotContain("LaunchPad");
    }

    // Either alone can be an application's own model.
    [Test]
    [Arguments("the history")]
    [Arguments("no DbSets")]
    public async Task Should_Stay_In_A_Model_That_Looks_Like_That_Of_The_History(string how)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        if (how == "the history") Add<HistoryContext>(builder.Services);
        else Add<BareContext>(builder.Services);
        using var host = builder.Build();
        await using var scope = host.Services.CreateAsyncScope();
        DbContext context = how == "the history" ? scope.ServiceProvider.GetRequiredService<HistoryContext>() : scope.ServiceProvider.GetRequiredService<BareContext>();

        await context.Model.FindEntityType(typeof(OutboxMessage)).Should().NotBeNull();
        await context.Model.FindEntityType(typeof(InboxMessage)).Should().NotBeNull();

        void Add<TContext>(IServiceCollection services)
            where TContext : DbContext =>
            services.AddDbContext<TContext>(options => options.UseDatabase(Database.Kind, ConnectionString))
                    .AddOutboxEvents<TContext>(Application.Describe(Application.Sends<Launched>()), (_, _) => new FakeSender())
                    .AddInboxEvent<TContext, Launched>("crew", nameof(Launched));
    }

    private IHost Build(Action<IServiceCollection> configure)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        builder.Services.AddDbContext<MigratedContext>(options => options.UseDatabase(Database.Kind, ConnectionString));
        Application.ConfigureJson(builder.Services);
        builder.Services.AddOutboxEvents<MigratedContext>(Application.Describe(Application.Sends<Launched>()), (_, _) => new FakeSender());
        configure(builder.Services);
        return builder.Build();
    }

    /// <summary>Drops what a test's database has.</summary>
    private async Task Empty()
    {
        using var host = Build(new FakeSender(), services: services => services.AddInboxEvent<LaunchContext, Launched>("crew", nameof(Launched)));
        await host.WithContext(
            async context =>
            {
                var model = context.GetService<IDesignTimeModel>().Model;
                var operations = context.GetService<IMigrationsModelDiffer>().GetDifferences(model.GetRelationalModel(), null);
                foreach (var command in context.GetService<IMigrationsSqlGenerator>().Generate(operations, model))
                {
                    await context.Database.ExecuteSqlRawAsync(command.CommandText, Cancellation);
                }

                return operations.Count;
            }
        );
    }

    /// <summary>Has the migration make what dotnet ef migrations add would write into it.</summary>
    private static MigratedContext Declare(AsyncServiceScope scope)
    {
        var context = scope.ServiceProvider.GetRequiredService<MigratedContext>();
        First.Operations.Value = context.GetService<IMigrationsModelDiffer>().GetDifferences(null, context.GetService<IDesignTimeModel>().Model.GetRelationalModel());
        return context;
    }

    /// <summary>Maps the table of the migrations itself.</summary>
    private sealed class HistoryContext(DbContextOptions<HistoryContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder) =>
            modelBuilder.Entity<HistoryRow>(
                history =>
                {
                    history.HasKey(row => row.MigrationId);
                    history.Property(row => row.ProductVersion);
                }
            );
    }

    /// <summary>Doesn't have its DbSets looked for.</summary>
    private sealed class BareContext(DbContextOptions<BareContext> options) : DbContext(options)
    {
        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) => configurationBuilder.Conventions.Remove<DbSetFindingConvention>();
    }
}

public sealed class MigratedContext(DbContextOptions<MigratedContext> options) : DbContext(options)
{
    public DbSet<Launch> Launches => Set<Launch>();
}

[DbContext(typeof(MigratedContext))]
[Migration(Id)]
public sealed class First : Migration
{
    public const string Id = "20260101000000_First";

    /// <summary>What the migration makes, for each test its own: SQLite's generator changes the operations it writes, and tests run at once.</summary>
    public static AsyncLocal<IReadOnlyList<MigrationOperation>> Operations { get; } = new();

    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Operations.AddRange(Operations.Value!);
}
