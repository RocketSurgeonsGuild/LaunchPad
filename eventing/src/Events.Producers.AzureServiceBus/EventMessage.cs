using Azure.Messaging.ServiceBus;

using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;

namespace Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus;

/// <summary>
///     An event as a Service Bus message: a CloudEvent in the binary mode of its AMQP binding, so the body is the event's JSON and nothing
///     else, and the attributes are properties. The AsyncAPI documents list them: a change here is one in LaunchPad's analyzer too
///     (<c>AzureServiceBusGenerator.Properties</c>).
/// </summary>
internal static class EventMessage
{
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
        properties[EventProperties.Prefix + "specversion"] = "1.0";
        properties[EventProperties.Prefix + "id"] = outgoing.Id;
        properties[EventProperties.Prefix + "type"] = outgoing.Name;
        properties[EventProperties.Prefix + "source"] = source;
        // A DateTime is AMQP's own timestamp; a DateTimeOffset would be a type only .NET knows.
        properties[EventProperties.Prefix + "time"] = outgoing.Time.UtcDateTime;
        if (outgoing.TraceParent is not { } traceParent) return message;

        // The names of CloudEvents' distributed tracing extension, of OpenTelemetry's propagators, and of the Azure SDKs.
        properties[EventProperties.Prefix + "traceparent"] = traceParent;
        properties["traceparent"] = traceParent;
        properties["Diagnostic-Id"] = traceParent;
        if (outgoing.TraceState is not { } traceState) return message;

        properties[EventProperties.Prefix + "tracestate"] = traceState;
        properties["tracestate"] = traceState;
        return message;
    }
}
