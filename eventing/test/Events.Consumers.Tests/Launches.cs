using System.Collections.Concurrent;
using System.Text.Json.Serialization;

using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Validation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

namespace Events.Consumers.Tests;

public sealed record Launched(string Pad);

/// <summary>An event without rules and without a handler that says anything but done.</summary>
public sealed record Scrubbed(string Reason);

/// <summary>The rules and the handler of a received event, as an application has them.</summary>
public static partial class OnLaunched
{
    public sealed record Message(Launched Event) : Received<Launched>(Event);

    private static void Validate(IValidationBuilder<Launched> v) => v.Ensure(x => x.Pad).NotEmpty();

    private static ValueTask<Outcome> Handle(Message message, Deliveries deliveries, Delivery delivery, CancellationToken cancellationToken)
    {
        deliveries.Handled.Enqueue((message, delivery, cancellationToken));
        return new(deliveries.Answer(message));
    }
}

public static partial class OnScrubbed
{
    public sealed record Message(Scrubbed Event) : Received<Scrubbed>(Event);

    private static ValueTask<Outcome> Handle(Message message) => new(new Done());
}

/// <summary>What the handler was called with, and what it answers.</summary>
public sealed class Deliveries
{
    public ConcurrentQueue<(OnLaunched.Message Message, Delivery Scope, CancellationToken Token)> Handled { get; } = [];

    public Func<OnLaunched.Message, Outcome> Answer { get; set; } = _ => new Done();
}

/// <summary>A service of the scope of one delivery.</summary>
public sealed class Delivery : IDisposable
{
    public bool IsDisposed { get; private set; }

    public void Dispose() => IsDisposed = true;
}

/// <summary>An inbox in memory.</summary>
internal sealed class MemoryInbox(string subscription) : IEventInbox<OnLaunched.Message>
{
    private readonly HashSet<string> _handled = [];

    public string Subscription => subscription;

    /// <summary>The ID of each event the inbox was asked about.</summary>
    public ConcurrentQueue<string> Asked { get; } = [];

    public async ValueTask<Outcome> HandleAsync(IReceivedEvent received, Func<CancellationToken, ValueTask<Outcome>> handler, CancellationToken cancellationToken)
    {
        Asked.Enqueue(received.Id);
        return _handled.Add(Convert.ToHexString(InboxMessage.Create(subscription, nameof(Launched), received.Source, received.Id, default).Key)) ? await handler(cancellationToken) : new Done();
    }
}

[JsonSerializable(typeof(Launched))]
[JsonSerializable(typeof(Scrubbed))]
[JsonSerializable(typeof(EventReceiverTests.IAnything))]
[JsonSerializable(typeof(EventReceiverTests.Ambiguous))]
[JsonSerializable(typeof(EventReceiverTests.Classified))]
[JsonSerializable(typeof(EventReceiverTests.Itemized))]
[JsonSerializable(typeof(EventReceiverTests.Shape))]
[JsonSerializable(typeof(EventReceiverTests.Drawing))]
[JsonSerializable(typeof(EventReceiverTests.Picture))]
[JsonSerializable(typeof(EventReceiverTests.Sketch))]
[JsonSourceGenerationOptions(System.Text.Json.JsonSerializerDefaults.Web)]
internal sealed partial class EventsContext : JsonSerializerContext;
