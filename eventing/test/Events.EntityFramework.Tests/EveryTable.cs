using Events.EntityFramework.Tests.Sender;
using Microsoft.Extensions.Hosting;
using Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework;

namespace Events.EntityFramework.Tests;

/// <summary>
///     The application of the tests as one that sends and receives, whose model has the outbox, its lease and the inbox. One that only sends has
///     no inbox, and works on the same database.
/// </summary>
internal static class EveryTable
{
    public static HostApplicationBuilder CreateBuilder(DatabaseKind database, string connectionString)
    {
        var builder = Application.CreateBuilder(database, connectionString, _ => new FakeSender());
        builder.Services.AddInboxEvent<LaunchContext, Launched>("crew", nameof(Launched));
        return builder;
    }
}
