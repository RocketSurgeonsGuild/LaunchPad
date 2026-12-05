using Keryx;

using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Validation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

using Validation.Tests.Contracts;
using Validation.Tests.Types;

namespace Validation.Tests;

/// <summary>
///     Notifications in the mediator: Foundation's <c>LaunchPadNotificationValidatorBehavior</c> template validates a notification before any
///     of its handlers runs. A publish has no response to carry the failures, so one with errors throws.
/// </summary>
public class NotificationBehaviorTests
{
    private static ServiceProvider Services() =>
        new ServiceCollection()
           .AddSingleton<ICatalog, Catalog>()
           .AddSingleton<IPostCodes, PostCodes>()
           .AddSingleton(TimeProvider.System)
           .AddSingleton<Deliveries>()
           .AddValidationTestsValidators()
           .AddKeryx()
           .BuildServiceProvider(true);

    private static async Task<(Deliveries Deliveries, ValidationFailedException? Failure)> Publish<T>(T notification)
        where T : INotification
    {
        await using var services = Services();
        await using var scope = services.CreateAsyncScope();
        ValidationFailedException? failure = null;
        try
        {
            await scope.ServiceProvider.GetRequiredService<IPublisher>().Publish(notification, TestContext.Current!.Execution.CancellationToken);
        }
        catch (ValidationFailedException exception)
        {
            failure = exception;
        }

        return (services.GetRequiredService<Deliveries>(), failure);
    }

    [Test]
    public async Task Should_Deliver_A_Valid_Notification()
    {
        var (deliveries, failure) = await Publish(new LaunchScheduled("Falcon", 9));

        await failure.Should().BeNull();
        await deliveries.Count.Should().BeEqualTo(2);
    }

    [Test]
    public async Task Should_Not_Deliver_A_Notification_With_Errors()
    {
        var (deliveries, failure) = await Publish(new LaunchScheduled("", 9));

        await failure.Should().NotBeNull();
        await failure!.Result.Failures.Select(z => z.Path).Should().BeEquivalentTo([nameof(LaunchScheduled.Name),]);
        await deliveries.Count.Should().BeEqualTo(0);
    }

    [Test]
    public async Task Should_Deliver_A_Notification_That_Only_Has_Warnings()
    {
        var (deliveries, failure) = await Publish(new LaunchScheduled("Falcon", 40));

        await failure.Should().BeNull();
        await deliveries.Count.Should().BeEqualTo(2);
    }

    [Test]
    public async Task Should_Deliver_A_Valid_Notification_Whose_Rules_Wait()
    {
        var (deliveries, failure) = await Publish(new PadBooked("FREE"));

        await failure.Should().BeNull();
        await deliveries.Count.Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Not_Deliver_A_Notification_Whose_Waiting_Rule_Fails()
    {
        var (deliveries, failure) = await Publish(new PadBooked("TAKEN"));

        await failure.Should().NotBeNull();
        await failure!.Result.Failures.Select(z => z.Code).Should().BeEquivalentTo(["Taken",]);
        await deliveries.Count.Should().BeEqualTo(0);
    }

    [Test]
    public async Task Should_Deliver_A_Notification_Without_Rules()
    {
        var (deliveries, failure) = await Publish(new LaunchScrubbed(""));

        await failure.Should().BeNull();
        await deliveries.Count.Should().BeEqualTo(1);
    }
}

/// <summary>What the handlers were given.</summary>
public sealed class Deliveries
{
    private int _count;
    public int Count => _count;
    public void Add() => Interlocked.Increment(ref _count);
}

/// <summary>A notification with rule attributes, none of which waits, and two handlers.</summary>
public sealed record LaunchScheduled(
    [property: NotEmpty] string Name,
    [property: InclusiveBetween(1, 33, Severity = ValidationSeverity.Warning)]
    int Engines
) : INotification;

public static partial class AnnounceLaunch
{
    private static ValueTask Handle(LaunchScheduled notification, Deliveries deliveries)
    {
        deliveries.Add();
        return ValueTask.CompletedTask;
    }
}

public static partial class LogLaunch
{
    private static ValueTask Handle(LaunchScheduled notification, Deliveries deliveries)
    {
        deliveries.Add();
        return ValueTask.CompletedTask;
    }
}

/// <summary>A notification whose validator waits, and takes a service.</summary>
public sealed record PadBooked(string Serial) : INotification;

public static partial class ReservePad
{
    private static void Validate(IValidationBuilder<PadBooked> v, ICatalog catalog) =>
        v.Ensure(x => x.Serial).MustAsync(catalog.IsFree).WithCode("Taken");

    private static ValueTask Handle(PadBooked notification, Deliveries deliveries)
    {
        deliveries.Add();
        return ValueTask.CompletedTask;
    }
}

/// <summary>A notification nothing declares rules for.</summary>
public sealed record LaunchScrubbed(string Reason) : INotification;

public static partial class AnnounceScrub
{
    private static ValueTask Handle(LaunchScrubbed notification, Deliveries deliveries)
    {
        deliveries.Add();
        return ValueTask.CompletedTask;
    }
}
