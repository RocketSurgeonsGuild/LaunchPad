using System.Diagnostics;
using System.Globalization;

using Azure.Core.Amqp;
using Azure.Messaging.ServiceBus;

using Rocket.Surgery.LaunchPad.Events;

namespace Rocket.Surgery.LaunchPad.AzureServiceBus;

/// <summary>
///     An event as a Service Bus message: a CloudEvent in the binary mode of its AMQP binding, so the body is the event's JSON and nothing
///     else, and the attributes are properties. The AsyncAPI documents list them: a change here is one in LaunchPad's analyzer too
///     (<c>AzureServiceBusGenerator.Properties</c>).
/// </summary>
internal static class EventMessage
{
    private const string Prefix = "cloudEvents_";

    // The other prefix the AMQP binding allows, which a receiver has to know too.
    private const string OtherPrefix = "cloudEvents:";

    public static ServiceBusMessage Create(OutgoingEvent outgoing, string source)
    {
        var message = new ServiceBusMessage(outgoing.Content)
        {
            // The same for every time the event is sent, which a topic with duplicate detection goes by.
            MessageId = outgoing.Id,
            Subject = outgoing.Name,
            // CloudEvents' datacontenttype.
            ContentType = "application/json",
        };
        var properties = message.ApplicationProperties;
        properties[Prefix + "specversion"] = "1.0";
        properties[Prefix + "id"] = outgoing.Id;
        properties[Prefix + "type"] = outgoing.Name;
        properties[Prefix + "source"] = source;
        // A DateTime is AMQP's own timestamp; a DateTimeOffset would be a type only .NET knows.
        properties[Prefix + "time"] = outgoing.Time.UtcDateTime;
        if (outgoing.TraceParent is not { } traceParent) return message;

        // The names of CloudEvents' distributed tracing extension, of OpenTelemetry's propagators, and of the Azure SDKs.
        properties[Prefix + "traceparent"] = traceParent;
        properties["traceparent"] = traceParent;
        properties["Diagnostic-Id"] = traceParent;
        if (outgoing.TraceState is not { } traceState) return message;

        properties[Prefix + "tracestate"] = traceState;
        properties["tracestate"] = traceState;
        return message;
    }

    /// <summary>
    ///     Reads a delivery. Only <c>type</c> has to be there for the event to be handled; a message without an ID of its own is told apart by
    ///     its place in the subscription and when it came there, which are the same for every delivery.
    /// </summary>
    public static IncomingEvent Read(ServiceBusReceivedMessage message)
    {
        var (traceParent, traceState) = Trace(message);
        return new()
        {
            Id = Id(message),
            Name = Text(message, "type"),
            Source = Text(message, "source"),
            Time = Attribute(message, "time") switch
            {
                DateTime time => new DateTimeOffset(time.ToUniversalTime()),
                DateTimeOffset time => time,
                string text when DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var time) => time,
                _ => null,
            },
            DeliveryCount = message.DeliveryCount,
            TraceParent = traceParent,
            TraceState = traceState,
            // A body that isn't bytes, which other clients can send, is no JSON document either.
            Content = message.GetRawAmqpMessage().Body.BodyType is AmqpMessageBodyType.Data ? message.Body.ToMemory() : default,
        };
    }

    /// <summary>The ID of the event in a message, or what identifies it when its sender gave it none.</summary>
    /// <param name="message">The message.</param>
    public static string Id(ServiceBusReceivedMessage message) => Text(message, "id") ?? ( message.MessageId is { Length: > 0 } id ? id : BrokerId(message) );

    // The numbers start again when the subscription is made again, and an inbox would take the new messages for the old ones.
    private static string BrokerId(ServiceBusReceivedMessage message) =>
        string.Create(CultureInfo.InvariantCulture, $"{message.SequenceNumber}@{message.EnqueuedTime.UtcDateTime:O}");

    // The first that can be parsed, of the names Create writes: a sender without LaunchPad has the last ones only.
    private static (string? TraceParent, string? TraceState) Trace(ServiceBusReceivedMessage message)
    {
        var own = message.ApplicationProperties;
        foreach (var (parent, state) in new[]
                 {
                     ( Text(message, "traceparent"), Text(message, "tracestate") ),
                     ( own.GetValueOrDefault("traceparent") as string, own.GetValueOrDefault("tracestate") as string ),
                     ( own.GetValueOrDefault("Diagnostic-Id") as string, own.GetValueOrDefault("tracestate") as string ),
                 })
        {
            if (ActivityContext.TryParse(parent, state, out _)) return (parent, state);
        }

        return default;
    }

    private static string? Text(ServiceBusReceivedMessage message, string attribute) =>
        Attribute(message, attribute) switch { string { Length: > 0 } text => text, Uri uri => uri.OriginalString, _ => null };

    private static object? Attribute(ServiceBusReceivedMessage message, string attribute) =>
        message.ApplicationProperties.GetValueOrDefault(Prefix + attribute) ?? message.ApplicationProperties.GetValueOrDefault(OtherPrefix + attribute);
}
