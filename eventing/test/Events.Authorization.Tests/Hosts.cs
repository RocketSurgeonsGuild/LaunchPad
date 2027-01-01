using System.Text.Json.Serialization;

using Keryx;

using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Foundation;

namespace Events.Authorization.Tests;

[Event]
public sealed partial record Launched(string Pad);

public sealed record PaymentSettled(string Order);

[EventHost(EventTransport.ServerSentEvents)]
[RequireScope("launches:read")]
[Sends<Launched>]
public static partial class LaunchEvents;

[EventHost(EventTransport.ServerSentEvents)]
[RequireSignedIn]
[Sends<Launched>(Version = "2")]
public static partial class CrewEvents;

[EventHost(EventTransport.SignalR)]
[RequireScope("launches:read"), RequireAnyScope("crew:read", "crew:write")]
[Sends<Launched>(Version = "3")]
public static partial class PadUpdates;

[EventHost(EventTransport.ServerSentEvents, AuthenticationSchemes = [Application.Scheme])]
[RequireScope("launches:read")]
[Sends<Launched>(Version = "4")]
public static partial class BadgeEvents;

/// <summary>A received event, which states no rule, and whose handler sends a request that has one.</summary>
public static partial class OnPaymentSettled
{
    [RunAsServiceIdentity("payments", "orders:write")]
    public sealed record Message(PaymentSettled Event) : Received<PaymentSettled>(Event);

    private static async ValueTask<Outcome> Handle(Message message, ISender sender, Orders orders, CurrentCaller caller, CancellationToken cancellationToken)
    {
        orders.Handled++;
        if (message.Event.Order == "broken") throw new TimeoutException("the shop doesn't answer");
        orders.Asked = await caller.Name(cancellationToken);
        // Its scopes don't include this one.
        if (message.Event.Order == "refund") await sender.Send(new RefundOrder(message.Event.Order), cancellationToken);
        orders.Completed = await sender.Send(new CompleteOrder(message.Event.Order), cancellationToken);
        return new Done();
    }
}

/// <summary>A received event whose handler has no caller.</summary>
public static partial class OnLaunched
{
    public sealed record Message(Launched Event) : Received<Launched>(Event);

    private static async ValueTask<Outcome> Handle(Message message, ISender sender, CancellationToken cancellationToken)
    {
        await sender.Send(new RefundOrder(message.Event.Pad), cancellationToken);
        return new Done();
    }
}

public sealed record Completed(string By);

public readonly union CompleteResult(Completed, Unauthorized, Forbidden);

[RequireScope("orders:write")]
public sealed record CompleteOrder(string Order) : IRequest<CompleteResult>;

public static partial class CompleteOrderHandler
{
    private static async ValueTask<CompleteResult> Handle(CompleteOrder request, CurrentCaller caller, CancellationToken cancellationToken) =>
        new Completed(await caller.Name(cancellationToken) ?? "nobody");
}

/// <summary>Has no response, so a refusal is thrown.</summary>
[RequireScope("orders:refund")]
public sealed record RefundOrder(string Order) : IRequest;

public static partial class RefundOrderHandler
{
    private static void Handle(RefundOrder request, Orders orders) => orders.Refunded++;
}

/// <summary>What happened to the orders, in the whole application.</summary>
public sealed class Orders
{
    public int Handled { get; set; }
    public int Refunded { get; set; }
    public string? Asked { get; set; }
    public CompleteResult? Completed { get; set; }
}

/// <summary>A service that asks who the caller is when it is used, and not when it is made.</summary>
public sealed class CurrentCaller(ICallerProvider caller)
{
    public async ValueTask<string?> Name(CancellationToken cancellationToken) => ( await caller.GetCallerAsync(cancellationToken) )?.Identity?.Name;
}

[JsonSerializable(typeof(Launched))]
[JsonSerializable(typeof(PaymentSettled))]
[JsonSourceGenerationOptions(System.Text.Json.JsonSerializerDefaults.Web)]
internal sealed partial class EventsJsonContext : JsonSerializerContext;
