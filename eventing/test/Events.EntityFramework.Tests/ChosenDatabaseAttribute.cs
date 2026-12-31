using Events.EntityFramework.Tests.Sender;

[assembly: Events.EntityFramework.Tests.ChosenDatabase]

namespace Events.EntityFramework.Tests;

/// <summary>
///     Runs the tests on one database only where <c>LAUNCHPAD_TEST_DATABASE</c> names it, <c>Sqlite</c> for example, which needs no container. The
///     mutation tests run the suite again for each change, so they do. Tests without a database always run.
/// </summary>
[AttributeUsage(AttributeTargets.Assembly)]
public sealed class ChosenDatabaseAttribute() : SkipAttribute($"{Variable} names another database")
{
    private const string Variable = "LAUNCHPAD_TEST_DATABASE";

    private static readonly DatabaseKind? _chosen = Environment.GetEnvironmentVariable(Variable) is { Length: > 0 } name ? Enum.Parse<DatabaseKind>(name) : null;

    public override Task<bool> ShouldSkip(TestRegisteredContext context) =>
        Task.FromResult(_chosen is { } chosen && context.TestDetails.TestClassArguments.OfType<TestDatabase>().Any(database => database.Kind != chosen));
}
