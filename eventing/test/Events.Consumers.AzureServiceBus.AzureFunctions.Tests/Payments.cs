using System.Text.Json.Serialization;

using Joinery.Dovetail;
using Joinery.Dovetail.Attributes;
using Joinery.Dovetail.Joints;

using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Foundation;

namespace Events.Consumers.AzureServiceBus.AzureFunctions.Tests;

[Event(Name = "launch.paid")]
public partial record LaunchPaid(string Launch);

/// <summary>What the application receives by an event host of its own; the tests add other subscriptions by hand.</summary>
[EventHost(EventTransport.AzureServiceBus, Subscription = "launch-control", Inbox = false)]
[Receives<LaunchPaid>]
public static partial class LaunchPayments;

public static partial class OnLaunchPaid
{
    public sealed record Message(LaunchPaid Event) : Received<LaunchPaid>(Event);

    private static ValueTask<Outcome> Handle(Message message) => ValueTask.FromResult<Outcome>(new Done());
}

[JsonSerializable(typeof(LaunchPaid))]
internal sealed partial class LaunchPaidJson : JsonSerializerContext;

[DovetailExport]
internal sealed class LaunchPaidJsonJoint : IServiceJoint
{
    public void Register(IDovetailContext context, IServiceCollection services) => services.AddJsonTypeInfoResolver(LaunchPaidJson.Default);
}
