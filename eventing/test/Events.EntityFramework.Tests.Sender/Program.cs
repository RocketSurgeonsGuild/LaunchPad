using Events.EntityFramework.Tests.Sender;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using Rocket.Surgery.LaunchPad.Events;

// The database, how long the lease is, and the send after which this process hangs until it is killed.
var (database, connectionString, lease, hangAfter) = (Enum.Parse<DatabaseKind>(args[0]), args[1], TimeSpan.Parse(args[2], System.Globalization.CultureInfo.InvariantCulture), int.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture));
var builder = Application.CreateBuilder(database, connectionString, _ => new RecordingSender(database, connectionString, hangAfter));
builder.Services.ConfigureDbContext<LaunchContext>(options => options.AddInterceptors(new LeaseWatch()));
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
// The first query builds the context's model and connects.
await using (var scope = host.Services.CreateAsyncScope()) await scope.ServiceProvider.GetRequiredService<LaunchContext>().Launches.AnyAsync();
Console.WriteLine($"{DateTime.UtcNow:HH:mm:ss.fff} {SenderOutput.Ready}");
// The test says when to send. There is nothing to send for when the test is gone.
if (await Console.In.ReadLineAsync() is null) return;
await host.RunAsync();
