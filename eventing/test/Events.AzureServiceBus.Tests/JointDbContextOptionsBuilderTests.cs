using Joinery.Dovetail;
using Joinery.Dovetail.Attributes;
using Joinery.Dovetail.Joints;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Rocket.Surgery.LaunchPad.EntityFramework;
using Rocket.Surgery.LaunchPad.Events;

namespace Events.AzureServiceBus.Tests;

/// <summary>
///     The options builder of an <c>IDesignTimeDbContextFactory</c>, which has what the application's joints configure. <c>SdkEventTests</c> runs
///     <c>dotnet ef</c> with it.
/// </summary>
public class JointDbContextOptionsBuilderTests
{
    [Test]
    public async Task Should_Have_The_Outbox_The_Event_Host_Adds()
    {
        await using var context = new LaunchContext(new JointDbContextOptionsBuilder<LaunchContext>([]).UseNpgsql("Host=factory").Options);

        await context.Model.GetEntityTypes().Select(entity => entity.ClrType).Should().Contain(typeof(OutboxMessage));
    }

    // Or dotnet ef database update would change the database of the joint.
    [Test]
    public async Task Should_Let_The_Factory_Decide_About_The_Database()
    {
        var options = new JointDbContextOptionsBuilder<RegisteredContext>([]).UseNpgsql("Host=factory").Options;

        await Provider(options).ConnectionString.Should().BeEqualTo("Host=factory");
        await Provider(options).MigrationsHistoryTableName.Should().BeEqualTo("history");
    }

    [Test]
    public async Task Should_Have_The_Database_Of_The_Joint_When_The_Factory_Names_None()
    {
        var options = new JointDbContextOptionsBuilder<RegisteredContext>([]).EnableDetailedErrors().Options;

        await Provider(options).ConnectionString.Should().BeEqualTo("Host=joint");
    }

    // Entity Framework Core doesn't take two providers.
    [Test]
    public async Task Should_Leave_Out_The_Provider_Of_The_Joint_When_The_Factory_Uses_Another()
    {
        await using var context = new RegisteredContext(new JointDbContextOptionsBuilder<RegisteredContext>([]).UseSqlite("Data Source=factory").Options);

        await context.Database.ProviderName.Should().BeEqualTo("Microsoft.EntityFrameworkCore.Sqlite");
        await context.Database.GetConnectionString().Should().BeEqualTo("Data Source=factory");
    }

    [Test]
    public async Task Should_Run_An_Async_Joint_With_The_Configuration_And_The_Services_Of_The_Application()
    {
        await using var context = new ConfiguredContext(new JointDbContextOptionsBuilder<ConfiguredContext>(["--pad=39A"]).Options);

        await context.Database.GetConnectionString().Should().BeEqualTo("Host=39A");
    }

    [Test]
    public async Task Should_Not_Start_Anything()
    {
        var options = new JointDbContextOptionsBuilder<ConfiguredContext>(["--pad=nothing-starts"]).Options;

        await options.FindExtension<CoreOptionsExtension>()!.ApplicationServiceProvider!.GetRequiredService<Started>().Value.Should().BeFalse();
    }

    // What dotnet ef database update does. The outbox watches the commits of its DbContext, which must change nothing here.
    [Test]
    [ClassDataSource<PostgreSql>(Shared = SharedType.PerTestSession)]
    public async Task Should_Update_A_Database(PostgreSql postgreSql)
    {
        await using var context = new LaunchContext(new JointDbContextOptionsBuilder<LaunchContext>([]).UseNpgsql(postgreSql.NewDatabase).Options);
        var cancellationToken = TestContext.Current!.Execution.CancellationToken;

        await context.Database.MigrateAsync(cancellationToken);

        await ( await context.Database.GetAppliedMigrationsAsync(cancellationToken) ).Should().BeEquivalentTo([AddLaunches.Id]);
        await ( await context.Launches.CountAsync(cancellationToken) ).Should().BeEqualTo(0);
    }

    private static RelationalOptionsExtension Provider(DbContextOptions options) => options.Extensions.OfType<RelationalOptionsExtension>().Single();
}

/// <summary>A migration as an application has one. The other tests make their databases without it.</summary>
[DbContext(typeof(LaunchContext))]
[Migration(Id)]
public sealed class AddLaunches : Migration
{
    public const string Id = "20260101000000_AddLaunches";

    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.CreateTable("Launches", table => new { Id = table.Column<Guid>(), Pad = table.Column<string>() }, constraints: table => table.PrimaryKey("PK_Launches", launch => launch.Id));
}

public sealed class RegisteredContext(DbContextOptions<RegisteredContext> options) : DbContext(options);

public sealed class ConfiguredContext(DbContextOptions<ConfiguredContext> options) : DbContext(options);

/// <summary>Registers a DbContext as an application's joint does, with a database.</summary>
[DovetailExport]
internal sealed class RegisteredContextJoint : IServiceJoint
{
    public void Register(IDovetailContext context, IServiceCollection services) =>
        services.AddDbContext<RegisteredContext>(options => options.UseNpgsql("Host=joint", npgsql => npgsql.MigrationsHistoryTable("history")));
}

/// <summary>Needs the configuration and the environment, takes its time, and has the DbContext use a service.</summary>
[DovetailExport]
internal sealed class ConfiguredContextJoint : IServiceAsyncJoint
{
    public async ValueTask Register(IDovetailContext context, IServiceCollection services, CancellationToken cancellationToken)
    {
        await Task.Yield();
        ArgumentException.ThrowIfNullOrEmpty(context.Environment.EnvironmentName);
        var pad = context.Configuration["pad"];
        services.AddSingleton<Started>();
        services.AddHostedService(provider => provider.GetRequiredService<Started>());
        services.AddSingleton(new Pad($"Host={pad}"));
        services.ConfigureDbContext<ConfiguredContext>((provider, options) => options.UseNpgsql(provider.GetRequiredService<Pad>().ConnectionString));
    }
}

internal sealed record Pad(string ConnectionString);

internal sealed class Started : IHostedService
{
    public bool Value { get; private set; }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        Value = true;
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
