using System.Collections.Concurrent;
using System.Text.Json.Serialization;

using Keryx;

using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

namespace Idempotency.Tests;

/// <summary>A launch, the value case of <see cref="LaunchRocket.Result" />.</summary>
public sealed record Launch(Guid Id, string Rocket);

/// <summary>A request that must not run twice: its key is an <c>[IdempotencyKey]</c> member.</summary>
public static partial class LaunchRocket
{
    [Validate]
    public sealed record Request([property: NotEmpty] string Rocket) : IRequest<Result>
    {
        [IdempotencyKey]
        public string? Key { get; init; }
    }

    public readonly union Result(Launch, NotFound, UnprocessableEntity, Conflict);

    private static Result Handle(Request request, Handled handled)
    {
        handled.Add();
        return request.Rocket switch
        {
            "missing" => new NotFound($"There is no rocket {request.Rocket}."),
            "broken" => throw new InvalidOperationException("The rocket broke."),
            _ => new Launch(Guid.NewGuid(), request.Rocket),
        };
    }
}

/// <summary>Another operation that takes a key, so the keys of the two can be compared; its error case is any problem.</summary>
public static partial class ScrubLaunch
{
    public sealed record Request(string Rocket) : IRequest<Result>
    {
        [IdempotencyKey]
        public string? Key { get; init; }
    }

    public readonly union Result(Launch, Problem);

    private static Result Handle(Request request, Handled handled)
    {
        handled.Add();
        return request.Rocket == "missing" ? new NotFound($"There is no launch of {request.Rocket}.") : new Launch(Guid.NewGuid(), request.Rocket);
    }
}

/// <summary>An operation whose handler waits until the test lets it finish, so a second request can arrive while the first is running.</summary>
public static partial class HoldLaunch
{
    public sealed record Request(string Rocket) : IRequest<Result>
    {
        [IdempotencyKey]
        public string? Key { get; init; }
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

/// <summary>An operation whose caller goes away while its handler finishes: the handler cancels the request's token and then answers.</summary>
public static partial class AbandonLaunch
{
    public sealed record Request(string Rocket) : IRequest<Result>
    {
        [IdempotencyKey]
        public string? Key { get; init; }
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

/// <summary>An application's own store, which keeps the entries in memory and records how long each is to be kept.</summary>
public sealed class RecordingStore : IIdempotencyStore
{
    /// <summary>Throws for a cancelled token, as a database store does.</summary>
    public bool HonoursCancellation { get; init; }


    private readonly ConcurrentDictionary<string, (ReadOnlyMemory<byte> Entry, TimeSpan Expiration)> _entries = new(StringComparer.Ordinal);

    public IReadOnlyDictionary<string, (ReadOnlyMemory<byte> Entry, TimeSpan Expiration)> Entries => _entries;

    public ValueTask<ReadOnlyMemory<byte>?> GetAsync(string key, CancellationToken cancellationToken = default) =>
        ValueTask.FromResult(_entries.TryGetValue(key, out var stored) ? stored.Entry : (ReadOnlyMemory<byte>?)null);

    public ValueTask SetAsync(string key, ReadOnlyMemory<byte> entry, TimeSpan expiration, CancellationToken cancellationToken = default)
    {
        if (HonoursCancellation) cancellationToken.ThrowIfCancellationRequested();
        _entries[key] = (entry, expiration);
        return ValueTask.CompletedTask;
    }

    public ValueTask<bool> TryAddAsync(string key, ReadOnlyMemory<byte> entry, TimeSpan expiration, CancellationToken cancellationToken = default) =>
        ValueTask.FromResult(_entries.TryAdd(key, (entry, expiration)));

    public ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        if (HonoursCancellation) cancellationToken.ThrowIfCancellationRequested();
        _entries.TryRemove(key, out _);
        return ValueTask.CompletedTask;
    }
}

/// <summary>How many times the handlers ran.</summary>
public sealed class Handled
{
    private int _count;
    public int Count => _count;
    public void Add() => Interlocked.Increment(ref _count);
}

/// <summary>The JSON metadata of the value cases, and of the requests, which are compared by a hash of their JSON.</summary>
[JsonSerializable(typeof(Launch))]
[JsonSerializable(typeof(LaunchRocket.Request), TypeInfoPropertyName = "LaunchRocketRequest")]
[JsonSerializable(typeof(ScrubLaunch.Request), TypeInfoPropertyName = "ScrubLaunchRequest")]
[JsonSerializable(typeof(HoldLaunch.Request), TypeInfoPropertyName = "HoldLaunchRequest")]
[JsonSerializable(typeof(AbandonLaunch.Request), TypeInfoPropertyName = "AbandonLaunchRequest")]
internal sealed partial class IdempotencyJsonContext : JsonSerializerContext;
