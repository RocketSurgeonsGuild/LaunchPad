using EntityFramework.Events.Tests.Sender;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using Rocket.Surgery.LaunchPad.Events;

// The database, how long the lease is, and the send after which this process hangs until it is killed.
var (connectionString, lease, hangAfter) = (args[0], TimeSpan.Parse(args[1], System.Globalization.CultureInfo.InvariantCulture), int.Parse(args[2], System.Globalization.CultureInfo.InvariantCulture));
var builder = Application.CreateBuilder(connectionString, _ => new RecordingSender(connectionString, hangAfter));
// The test shows it when it waits for this process in vain.
builder.Logging.AddSimpleConsole(
    options =>
    {
        options.TimestampFormat = "HH:mm:ss.fff ";
        options.UseUtcTimestamp = true;
    }
);
builder.Services.Configure<OutboxOptions>(
    options =>
    {
        options.LeaseDuration = lease;
        options.PollingInterval = TimeSpan.FromMilliseconds(50);
    }
);
using var host = builder.Build();
await host.RunAsync();
