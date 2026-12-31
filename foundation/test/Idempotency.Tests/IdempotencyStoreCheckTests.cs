using Autofac;
using Autofac.Extensions.DependencyInjection;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using Rocket.Surgery.LaunchPad.Foundation;

using static Idempotency.Tests.IdempotencyBehaviorTests;

namespace Idempotency.Tests;

/// <summary>An application that stores no answers runs a request each time it is sent, whatever its key: its log says so when it starts.</summary>
public class IdempotencyStoreCheckTests
{
    [Test]
    public async Task Should_Warn_When_Nothing_Stores_The_Answers_Of_Requests_With_A_Key()
    {
        var line = await ( await Warnings(static services => services.RemoveAll<IIdempotencyStore>()) ).Should().HaveSingleItem();

        await line.Should().Contain("Idempotency.Tests.LaunchRocket.Request");
        await line.Should().Contain("Microsoft.Extensions.Caching.Hybrid");
        await line.Should().Contain("IIdempotencyStore");
    }

    [Test]
    public async Task Should_Say_Nothing_With_The_Default_Store() => await ( await Warnings(static _ => { }) ).Should().BeEmpty();

    [Test]
    public async Task Should_Say_Nothing_With_A_Store_Of_The_Application() =>
        await ( await Warnings(static services => services.RemoveAll<IIdempotencyStore>().AddScoped<IIdempotencyStore, RecordingStore>()) ).Should().BeEmpty();

    [Test]
    public async Task Should_Say_Nothing_With_A_Store_Only_Another_Container_Knows()
    {
        var log = new LogLines();
        var services = new ServiceCollection().AddLogging(logging => logging.AddProvider(log));
        services.AddSingleton<IIdempotentRequest<LaunchRocket.Request, LaunchRocket.Result>>(static _ => throw new InvalidOperationException("Nobody asks for it."));
        IdempotencyStoreCheck.Register(services);
        var factory = new AutofacServiceProviderFactory(static container => container.RegisterType<RecordingStore>().As<IIdempotencyStore>());
        await using var provider = (AutofacServiceProvider)factory.CreateServiceProvider(factory.CreateBuilder(services));

        foreach (var service in provider.GetServices<IHostedService>()) await service.StartAsync(TestContext.Current!.Execution.CancellationToken);

        await log.Of(LogLevel.Warning).Should().BeEmpty();
    }

    [Test]
    public async Task Should_Say_Nothing_Without_Requests_With_A_Key() =>
        await ( await Warnings(
                  static services =>
                  {
                      services.RemoveAll<IIdempotencyStore>();
                      foreach (var request in services.Where(static it => it.ServiceType.Name.StartsWith("IIdempotentRequest", StringComparison.Ordinal)).ToArray()) services.Remove(request);
                  }
              ) ).Should().BeEmpty();

    private static async Task<string[]> Warnings(Action<IServiceCollection> configure)
    {
        var log = new LogLines();
        await using var services = await Services(
            s =>
            {
                s.AddLogging(logging => logging.AddProvider(log));
                configure(s);
            }
        );
        var cancellationToken = TestContext.Current!.Execution.CancellationToken;
        foreach (var service in services.GetServices<IHostedService>()) await service.StartAsync(cancellationToken);
        return log.Of(LogLevel.Warning);
    }
}
