using System.Text.Json;
using System.Text.Json.Serialization;

using Keryx;

using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

namespace Idempotency.Tests;

/// <summary>A launch, the value case of <see cref="LaunchRocket.Result" />.</summary>
public sealed record Launch(Guid Id, string Rocket)
{
    public string Rocket { get; } = Rocket.Length > 0 ? Rocket : throw new ArgumentException("A launch has a rocket.", nameof(Rocket));
}

/// <summary>A request that must not run twice. It declares no key: LaunchPad's analyzer writes the <c>IdempotencyKey</c> of <c>IIdempotent</c>.</summary>
public static partial class LaunchRocket
{
    [Validate]
    public sealed partial record Request([property: NotEmpty] string Rocket) : IRequest<Result>, IIdempotent;

    public readonly union Result(Launch, NotFound, UnprocessableEntity, Conflict);

    private static Result Handle(Request request, Handled handled)
    {
        handled.Add();
        return request.Rocket switch
        {
            "missing" => new NotFound($"There is no rocket {request.Rocket}."),
            "booked" => new UnprocessableEntity("The rocket can't launch.") { Errors = new Dictionary<string, ValidationError[]> { ["Rocket"] = [new("Booked", "The rocket is booked") { Arguments = new Dictionary<string, string> { ["Until"] = "Friday" } }] } },
            "broken" => throw new InvalidOperationException("The rocket broke."),
            _ => new Launch(Guid.NewGuid(), request.Rocket),
        };
    }
}

/// <summary>Another operation that takes a key, so the keys of the two can be compared; its error case is any problem.</summary>
public static partial class ScrubLaunch
{
    public sealed record Request(string Rocket) : IRequest<Result>, IIdempotent
    {
        public IdempotencyKey? IdempotencyKey { get; init; }
    }

    public readonly union Result(Launch, NotFound, UnprocessableEntity, Conflict);

    private static Result Handle(Request request, Handled handled)
    {
        handled.Add();
        return request.Rocket == "missing" ? new NotFound($"There is no launch of {request.Rocket}.") : new Launch(Guid.NewGuid(), request.Rocket);
    }
}

/// <summary>A refusal of the application's own.</summary>
[ApiError(403)]
public sealed record NotYourRocket(string Rocket);

/// <summary>An operation whose handler refuses the caller by a rule of its own, until the test gives the caller the right.</summary>
public static partial class BoardRocket
{
    public sealed record Request(string Refusal) : IRequest<Result>, IIdempotent
    {
        public IdempotencyKey? IdempotencyKey { get; init; }
    }

    public readonly union Result(Launch, Unauthorized, Forbidden, NotYourRocket, UnprocessableEntity, Conflict);

    private static Result Handle(Request request, Handled handled, Rights rights)
    {
        handled.Add();
        return rights.Given ? new Launch(Guid.NewGuid(), "Falcon")
            : request.Refusal switch
            {
                nameof(Unauthorized) => new Unauthorized("Sign in."),
                nameof(Forbidden) => new Forbidden("Not you."),
                _ => new NotYourRocket("Falcon"),
            };
    }
}

/// <summary>The same with any problem.</summary>
public static partial class ScrubRocket
{
    public sealed record Request(string Refusal) : IRequest<Result>, IIdempotent
    {
        public IdempotencyKey? IdempotencyKey { get; init; }
    }

    public readonly union Result(Launch, Unauthorized, Forbidden, UnprocessableEntity, Conflict);

    private static Result Handle(Request request, Handled handled, Rights rights)
    {
        handled.Add();
        return rights.Given ? new Launch(Guid.NewGuid(), "Falcon") : request.Refusal == nameof(Unauthorized) ? new Unauthorized("Sign in.") : new Forbidden("Not you.");
    }
}

/// <summary>What the caller of <see cref="BoardRocket" /> may do.</summary>
public sealed class Rights
{
    public bool Given { get; set; }
}

/// <summary>An operation whose handler waits until the test lets it finish, so a second request can arrive while the first is running.</summary>
public static partial class HoldLaunch
{
    public sealed record Request(string Rocket) : IRequest<Result>, IIdempotent
    {
        public IdempotencyKey? IdempotencyKey { get; init; }
    }

    public readonly union Result(Launch, UnprocessableEntity, Conflict);

    private static async ValueTask<Result> Handle(Request request, Handled handled, Gate gate, CancellationToken cancellationToken)
    {
        handled.Add();
        gate.Entered.TrySetResult();
        await gate.Released.Task.WaitAsync(cancellationToken);
        return new Launch(Guid.NewGuid(), request.Rocket);
    }
}

/// <summary>An operation that answers with nothing.</summary>
public static partial class CancelLaunch
{
    public sealed record Request(string Rocket) : IRequest<Result>, IIdempotent
    {
        public IdempotencyKey? IdempotencyKey { get; init; }
    }

    public readonly union Result(NoContent, UnprocessableEntity, Conflict);

    private static Result Handle(Request request, Handled handled)
    {
        handled.Add();
        return new NoContent();
    }
}

/// <summary>An operation whose request is written as a string.</summary>
public static partial class NameRocket
{
    [JsonConverter(typeof(NameConverter))]
    public sealed record Request(string Name) : IRequest<Result>, IIdempotent
    {
        public IdempotencyKey? IdempotencyKey { get; init; }
    }

    public readonly union Result(Launch, UnprocessableEntity, Conflict);

    private static Result Handle(Request request, Handled handled)
    {
        handled.Add();
        return new Launch(Guid.NewGuid(), request.Name);
    }

    public sealed class NameConverter : JsonConverter<Request>
    {
        public override Request Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => new(reader.GetString()!);
        public override void Write(Utf8JsonWriter writer, Request value, JsonSerializerOptions options) => writer.WriteStringValue(value.Name);
    }
}

/// <summary>How long until a launch.</summary>
public sealed record Countdown(double Seconds);

/// <summary>An operation whose handler does each time it runs what the test says, and when.</summary>
public static partial class PlanLaunch
{
    public sealed record Request(string Rocket) : IRequest<Result>, IIdempotent
    {
        public IdempotencyKey? IdempotencyKey { get; init; }
    }

    public readonly union Result(Launch, Countdown, NotFound, Forbidden, UnprocessableEntity, Conflict);

    // A run nobody planned fails after a while, and doesn't hang the test.
    private static async ValueTask<Result> Handle(Request request, Handled handled, Plan plan) =>
        await plan.Of(handled.Add() - 1).Task.WaitAsync(TimeSpan.FromSeconds(30)) switch
        {
            "refuses" => new Forbidden("Not you."),
            "is missing" => new NotFound($"There is no rocket {request.Rocket}."),
            "breaks" => throw new InvalidOperationException("The rocket broke."),
            // JSON has no way to write it.
            "never" => new Countdown(double.PositiveInfinity),
            _ => new Launch(Guid.NewGuid(), request.Rocket),
        };
}

/// <summary>What the runs of <see cref="PlanLaunch" /> do, by their number.</summary>
public sealed class Plan
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<int, TaskCompletionSource<string>> _runs = new();

    public TaskCompletionSource<string> Of(int run) => _runs.GetOrAdd(run, static _ => new(TaskCreationOptions.RunContinuationsAsynchronously));
}

/// <summary>An operation whose caller goes away while its handler finishes: the handler cancels the request's token and then answers.</summary>
public static partial class AbandonLaunch
{
    public sealed record Request(string Rocket) : IRequest<Result>, IIdempotent
    {
        public IdempotencyKey? IdempotencyKey { get; init; }
    }

    public readonly union Result(Launch, UnprocessableEntity, Conflict);

    private static Result Handle(Request request, Handled handled, Caller caller)
    {
        handled.Add();
        caller.GoAway();
        return new Launch(Guid.NewGuid(), request.Rocket);
    }
}

/// <summary>The caller of <see cref="AbandonLaunch" />, whose token the handler cancels as a client that disconnects would.</summary>
public sealed class Caller
{
    private CancellationTokenSource _source = new();
    public CancellationToken Token => _source.Token;
    public void GoAway() => _source.Cancel();
    public void Return() => _source = new();
}

/// <summary>Holds <see cref="HoldLaunch" />'s handler until the test releases it.</summary>
public sealed class Gate
{
    public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource Released { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
}

/// <summary>How many times the handlers ran.</summary>
public sealed class Handled
{
    private int _count;
    public int Count => _count;
    public int Add() => Interlocked.Increment(ref _count);

    /// <summary>Waits until they ran that often.</summary>
    public async Task Until(int count)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current!.Execution.CancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(30));
        while (_count < count) await Task.Delay(10, limit.Token);
    }
}

/// <summary>The JSON metadata of the value cases, and of the requests, which are compared by a hash of their JSON.</summary>
[JsonSerializable(typeof(Launch))]
[JsonSerializable(typeof(LaunchRocket.Request), TypeInfoPropertyName = "LaunchRocketRequest")]
[JsonSerializable(typeof(ScrubLaunch.Request), TypeInfoPropertyName = "ScrubLaunchRequest")]
[JsonSerializable(typeof(NotYourRocket))]
[JsonSerializable(typeof(BoardRocket.Request), TypeInfoPropertyName = "BoardRocketRequest")]
[JsonSerializable(typeof(ScrubRocket.Request), TypeInfoPropertyName = "ScrubRocketRequest")]
[JsonSerializable(typeof(HoldLaunch.Request), TypeInfoPropertyName = "HoldLaunchRequest")]
[JsonSerializable(typeof(CancelLaunch.Request), TypeInfoPropertyName = "CancelLaunchRequest")]
[JsonSerializable(typeof(NameRocket.Request), TypeInfoPropertyName = "NameRocketRequest")]
[JsonSerializable(typeof(Countdown))]
[JsonSerializable(typeof(PlanLaunch.Request), TypeInfoPropertyName = "PlanLaunchRequest")]
[JsonSerializable(typeof(AbandonLaunch.Request), TypeInfoPropertyName = "AbandonLaunchRequest")]
internal sealed partial class IdempotencyJsonContext : JsonSerializerContext;
