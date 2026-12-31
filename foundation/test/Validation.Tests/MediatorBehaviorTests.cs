using Keryx;

using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Foundation.Generated;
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
    private static ServiceProvider Services(ICatalog? catalog = null) =>
        new ServiceCollection()
           .AddSingleton(catalog ?? new Catalog())
           .AddSingleton<IPostCodes, PostCodes>()
           .AddSingleton(TimeProvider.System)
           .AddSingleton<Deliveries>()
           .AddValidationTestsValidators()
           .AddKeryx()
           .BuildServiceProvider(true);

    private static async Task<(Deliveries Deliveries, ValidationFailedException? Failure)> Publish<T>(T notification, WaitingCatalog? catalog = null)
        where T : INotification
    {
        await using var services = Services(catalog);
        await using var scope = services.CreateAsyncScope();
        ValidationFailedException? failure = null;
        try
        {
            var published = scope.ServiceProvider.GetRequiredService<IPublisher>().Publish(notification, TestContext.Current!.Execution.CancellationToken).AsTask();
            if (catalog is { }) await catalog.AnswerOnceAwaitedBy(published);
            await published;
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
        await failure!.Result.Failures.Select(z => z.Path).Should().BeEquivalentTo([nameof(LaunchScheduled.Name),], CollectionOrdering.Matching);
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
        var (deliveries, failure) = await Publish(new PadBooked("FREE"), new WaitingCatalog());

        await failure.Should().BeNull();
        await deliveries.Count.Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Not_Deliver_A_Notification_Whose_Waiting_Rule_Fails()
    {
        var (deliveries, failure) = await Publish(new PadBooked("TAKEN"), new WaitingCatalog());

        await failure.Should().NotBeNull();
        await failure!.Result.Failures.Select(z => z.Code).Should().BeEquivalentTo(["Taken",], CollectionOrdering.Matching);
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

/// <summary>
///     Stream requests in the mediator: Foundation's <c>LaunchPadValidatorBehavior</c> template validates a stream request before its
///     handler runs. A stream has no response to carry the failures, whatever its items are, so one with errors throws when its first item
///     is asked for.
/// </summary>
public class StreamBehaviorTests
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

    [Test]
    public async Task Should_Stream_A_Valid_Request()
    {
        await using var services = Services();
        await using var scope = services.CreateAsyncScope();

        var items = await scope.ServiceProvider.GetRequiredService<ISender>().Stream(new ListEngines.Request("Merlin", 3)).ToListAsync();

        await items.Should().BeEquivalentTo(["Merlin 1", "Merlin 2", "Merlin 3",], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Throw_For_A_Request_With_Errors_Before_The_Handler_Runs()
    {
        await using var services = Services();
        await using var scope = services.CreateAsyncScope();

        // Nothing is validated until the stream is enumerated.
        var stream = scope.ServiceProvider.GetRequiredService<ISender>().Stream(new ListEngines.Request("", 3));
        var exception = await Assert.That(async () => await stream.ToListAsync()).Throws<ValidationFailedException>();

        await exception!.Result.Failures.Select(z => z.Path).Should().BeEquivalentTo([nameof(ListEngines.Request.Name),], CollectionOrdering.Matching);
        await services.GetRequiredService<Deliveries>().Count.Should().BeEqualTo(0);
    }

    [Test]
    public async Task Should_Throw_For_A_Request_Whose_Waiting_Rule_Fails()
    {
        await using var services = Services();
        await using var scope = services.CreateAsyncScope();

        var stream = scope.ServiceProvider.GetRequiredService<ISender>().Stream(new ListPads.Request("TAKEN"));
        var exception = await Assert.That(async () => await stream.ToListAsync()).Throws<ValidationFailedException>();

        await exception!.Result.Failures.Select(z => z.Code).Should().BeEquivalentTo(["Taken",], CollectionOrdering.Matching);
        await services.GetRequiredService<Deliveries>().Count.Should().BeEqualTo(0);
    }
}

/// <summary>
///     Requests with no response in the mediator: Foundation's <c>LaunchPadValidatorBehavior</c> template validates an <c>IRequest</c> before
///     its handler runs. It has no response to carry the failures, so one with errors throws.
/// </summary>
public class RequestWithoutResponseBehaviorTests
{
    private static ServiceProvider Services(ICatalog? catalog = null) =>
        new ServiceCollection()
           .AddSingleton(catalog ?? new Catalog())
           .AddSingleton<IPostCodes, PostCodes>()
           .AddSingleton(TimeProvider.System)
           .AddSingleton<Deliveries>()
           .AddValidationTestsValidators()
           .AddKeryx()
           .BuildServiceProvider(true);

    [Test]
    public async Task Should_Send_A_Valid_Request()
    {
        await using var services = Services();
        await using var scope = services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<ISender>().Send(new RetireEngine.Request("Merlin"));

        await services.GetRequiredService<Deliveries>().Count.Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Throw_For_A_Request_With_Errors_Before_The_Handler_Runs()
    {
        await using var services = Services();
        await using var scope = services.CreateAsyncScope();

        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var exception = await Assert.That(async () => await sender.Send(new RetireEngine.Request(""))).Throws<ValidationFailedException>();

        await exception!.Result.Failures.Select(z => z.Path).Should().BeEquivalentTo([nameof(RetireEngine.Request.Name),], CollectionOrdering.Matching);
        await services.GetRequiredService<Deliveries>().Count.Should().BeEqualTo(0);
    }

    [Test]
    public async Task Should_Send_A_Valid_Request_Whose_Rule_Waits()
    {
        var catalog = new WaitingCatalog();
        await using var services = Services(catalog);
        await using var scope = services.CreateAsyncScope();

        var sent = scope.ServiceProvider.GetRequiredService<ISender>().Send(new ReleasePad.Request("FREE")).AsTask();
        await catalog.AnswerOnceAwaitedBy(sent);
        await sent;

        await services.GetRequiredService<Deliveries>().Count.Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Throw_For_A_Request_Whose_Waiting_Rule_Fails()
    {
        var catalog = new WaitingCatalog();
        await using var services = Services(catalog);
        await using var scope = services.CreateAsyncScope();

        var sent = scope.ServiceProvider.GetRequiredService<ISender>().Send(new ReleasePad.Request("TAKEN")).AsTask();
        await catalog.AnswerOnceAwaitedBy(sent);
        var exception = await Assert.That(() => sent).Throws<ValidationFailedException>();

        await exception!.Result.Failures.Select(z => z.Code).Should().BeEquivalentTo(["Taken",], CollectionOrdering.Matching);
        await services.GetRequiredService<Deliveries>().Count.Should().BeEqualTo(0);
    }
}

/// <summary>
///     Requests with a response in the mediator: Foundation's <c>LaunchPadValidatorBehavior</c> template answers one with errors with the
///     <c>UnprocessableEntity</c> case. Validation.Transports.Tests has what a client gets of it.
/// </summary>
public class RequestWithResponseBehaviorTests
{
    [Test]
    [Arguments("FREE", null)]
    [Arguments("TAKEN", "Taken")]
    public async Task Should_Answer_A_Request_Whose_Rule_Waits(string serial, string? code)
    {
        var catalog = new WaitingCatalog();
        await using var services = new ServiceCollection()
                                  .AddSingleton<ICatalog>(catalog)
                                  .AddSingleton<IPostCodes, PostCodes>()
                                  .AddSingleton(TimeProvider.System)
                                  .AddSingleton<Deliveries>()
                                  .AddValidationTestsValidators()
                                  .AddLaunchPadValidationResults()
                                  .AddKeryx()
                                  .BuildServiceProvider(true);
        await using var scope = services.CreateAsyncScope();

        var sent = scope.ServiceProvider.GetRequiredService<ISender>().Send(new BookPad.Request(serial)).AsTask();
        await catalog.AnswerOnceAwaitedBy(sent);
        var result = await sent;

        await ( result is UnprocessableEntity { Errors: { } errors } ? errors[nameof(BookPad.Request.Serial)].Single().Code : null ).Should().BeEqualTo(code);
        await services.GetRequiredService<Deliveries>().Count.Should().BeEqualTo(code is null ? 1 : 0);
    }
}

public sealed record BookedPad(string Serial);

public readonly union BookPadResult(BookedPad, UnprocessableEntity);

/// <summary>A request with a response whose validator waits, and takes a service.</summary>
public static partial class BookPad
{
    public sealed record Request(string Serial) : IRequest<BookPadResult>;

    private static void Validate(IValidationBuilder<Request> v, ICatalog catalog) =>
        v.Ensure(x => x.Serial).MustAsync(catalog.IsFree).WithCode("Taken");

    private static BookPadResult Handle(Request request, Deliveries deliveries)
    {
        deliveries.Add();
        return new BookedPad(request.Serial);
    }
}

/// <summary>A request with no response and rule attributes, none of which waits.</summary>
public static partial class RetireEngine
{
    [Validate]
    public sealed record Request([property: NotEmpty] string Name) : IRequest;

    private static void Handle(Request request, Deliveries deliveries) => deliveries.Add();
}

/// <summary>A request with no response whose validator waits, and takes a service.</summary>
public static partial class ReleasePad
{
    public sealed record Request(string Serial) : IRequest;

    private static void Validate(IValidationBuilder<Request> v, ICatalog catalog) =>
        v.Ensure(x => x.Serial).MustAsync(catalog.IsFree).WithCode("Taken");

    private static void Handle(Request request, Deliveries deliveries) => deliveries.Add();
}

/// <summary>A stream request with rule attributes; its items are no union.</summary>
public static partial class ListEngines
{
    [Validate]
    public sealed record Request([property: NotEmpty] string Name, int Count) : IStreamRequest<string>;

    private static async IAsyncEnumerable<string> Handle(Request request, Deliveries deliveries)
    {
        deliveries.Add();
        for (var index = 1; index <= request.Count; index++)
        {
            await Task.Yield();
            yield return $"{request.Name} {index}";
        }
    }
}

/// <summary>A stream request whose validator waits, and takes a service.</summary>
public static partial class ListPads
{
    public sealed record Request(string Serial) : IStreamRequest<string>;

    private static void Validate(IValidationBuilder<Request> v, ICatalog catalog) =>
        v.Ensure(x => x.Serial).MustAsync(catalog.IsFree).WithCode("Taken");

    private static async IAsyncEnumerable<string> Handle(Request request, Deliveries deliveries)
    {
        deliveries.Add();
        await Task.Yield();
        yield return request.Serial;
    }
}

/// <summary>
///     Answers only when the test says so. The rule of <see cref="Catalog" /> can have its answer before the behavior looks whether it has to wait,
///     and then nothing shows what it does when it has to.
/// </summary>
public sealed class WaitingCatalog : ICatalog
{
    private readonly TaskCompletionSource _answer = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public bool IsKnown(string name) => true;

    public async ValueTask<bool> IsFree(string serial, CancellationToken cancellationToken)
    {
        await _answer.Task.WaitAsync(cancellationToken);
        return serial != "TAKEN";
    }

    public async Task AnswerOnceAwaitedBy(Task validated)
    {
        await validated.IsCompleted.Should().BeFalse();
        _answer.SetResult();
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
[Validate]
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
