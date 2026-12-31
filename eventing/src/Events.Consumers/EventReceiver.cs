using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

using Keryx;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Makes what hands a received event to its handler. The code LaunchPad's analyzer writes for an event host calls it for each event the
///     host receives, and a test does for a handler without a broker.
/// </summary>
/// <remarks>
///     What it is given counts as delivered: no access rule is asked, and the handler runs as the service its request names. So never call it with
///     what came from outside, such as the body of an HTTP request.
/// </remarks>
/// <example>
///     <code>
///     var receiver = EventReceiver.Create&lt;PaymentSettled, OnPaymentSettled.Message&gt;(services, "payment.settled", (settled, incoming) => new(settled) { Id = incoming.Id });
///     var outcome = await receiver.ReceiveAsync(new() { Id = "1", Name = "payment.settled", Content = json }, cancellationToken);
///     </code>
/// </example>
[PublicAPI]
public static class EventReceiver
{
    /// <summary>
    ///     Makes the receiver of one event. It fails when the application can't handle the event at all, so that it is known at startup and not
    ///     with the first message.
    /// </summary>
    /// <param name="services">The application's services.</param>
    /// <param name="eventName">The event's name on the wire.</param>
    /// <param name="request">Makes the request of a delivery.</param>
    /// <typeparam name="TEvent">The event's type.</typeparam>
    /// <typeparam name="TRequest">The type the application derives from <see cref="Received{TEvent}" />.</typeparam>
    /// <returns>The receiver.</returns>
    /// <exception cref="NotSupportedException">No JSON context has metadata for the event, or no JSON can be read as one.</exception>
    /// <exception cref="InvalidOperationException">The application has no mediator.</exception>
    public static IEventReceiver Create<TEvent, TRequest>(IServiceProvider services, string eventName, Func<TEvent, IncomingEvent, TRequest> request)
        where TEvent : notnull
        where TRequest : Received<TEvent>
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrEmpty(eventName);
        ArgumentNullException.ThrowIfNull(request);

        var json = Metadata<TEvent>(services);
        RequireMediator<TEvent>(services);
        return new EventReceiver<TEvent, TRequest>(services.GetRequiredService<IServiceScopeFactory>(), eventName, json, request, services.GetService<ILogger<IEventReceiver>>() ?? NullLogger<IEventReceiver>.Instance);
    }

    private static JsonTypeInfo<TEvent> Metadata<TEvent>(IServiceProvider services) =>
        services.GetRequiredService<IOptions<JsonSerializerOptions>>().Value.TryGetTypeInfo(typeof(TEvent), out var typeInfo)
            ? NotReadable(typeInfo) is { } reason ? throw new NotSupportedException($"The application receives {typeof(TEvent)}, but no JSON can be read as one: {reason}.") : (JsonTypeInfo<TEvent>)typeInfo
            : throw new NotSupportedException(
                $"No JSON context registered in the application's services has metadata for {typeof(TEvent)}, which it receives; add [JsonSerializable(typeof({typeof(TEvent).Name}))] to a context and register it with services.AddJsonTypeInfoResolver(...). The HTTP JSON options are not used for received events."
            );

    // Why every message would be unreadable, as far as the metadata says it. An event that is only sent needs none of this.
    private static string? NotReadable(JsonTypeInfo json)
    {
        if (json is { Kind: JsonTypeInfoKind.Object, Type.IsAbstract: true, PolymorphismOptions: null })
        {
            return "it is an interface or abstract, and has no [JsonDerivedType] that says which types to read";
        }

        // System.Text.Json tells the cases of a union apart by the kind of JSON value alone, unless the union has a classifier.
        return json is { Kind: JsonTypeInfoKind.Union, TypeClassifier: null }
         && json.UnionCases.Count(c => json.Options.TryGetTypeInfo(c.CaseType, out var info) && info.Kind is JsonTypeInfoKind.Object or JsonTypeInfoKind.Dictionary) > 1
                ? "several cases of the union are JSON objects, and nothing says which one to read; give it a classifier, such as [JsonUnion(TypeClassifier = typeof(JsonUnionTypeStructuralClassifier))], or make the cases events of their own"
                : null;
    }

    private static void RequireMediator<TEvent>(IServiceProvider services)
    {
        if (services.GetService<IServiceProviderIsService>()?.IsService(typeof(ISender)) is not false) return;
        throw new InvalidOperationException(
            $"The application receives {typeof(TEvent)}, but has no mediator to hand it to its handler with: reference Keryx in the application's project, and call services.AddKeryx() where no joint does."
        );
    }
}

internal sealed partial class EventReceiver<TEvent, TRequest>(
    IServiceScopeFactory scopes,
    string eventName,
    JsonTypeInfo<TEvent> json,
    Func<TEvent, IncomingEvent, TRequest> request,
    ILogger<IEventReceiver> logger
) : IEventReceiver
    where TEvent : notnull
    where TRequest : Received<TEvent>
{
    public async ValueTask<Outcome> ReceiveAsync(IncomingEvent incoming, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(incoming);
        if (incoming.Name != eventName)
        {
            return new Reject(RejectReasons.UnknownEvent)
            {
                Description = incoming.Name is { } name ? $"The message carries {name}, and not {eventName}." : $"The message doesn't say that it carries {eventName}.",
            };
        }

        TEvent? received;
        try
        {
            received = JsonSerializer.Deserialize(incoming.Content.Span, json);
        }
        // The same message can't be read the next time either. Anything else, such as what a converter of the application throws, is no fault of
        // the message's, and may be over by the next delivery.
        catch (Exception e) when (e is JsonException || LacksType(e))
        {
            LogUnreadable(e, eventName, incoming.Id);
            return new Reject(RejectReasons.Unreadable) { Description = e.GetType().FullName };
        }

        if (received is null) return new Reject(RejectReasons.Unreadable) { Description = "The body of the message is null." };

        // One scope for a delivery, which the behaviors and the handler share.
        var scope = scopes.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            var delivered = request(received, incoming);
            // Nothing was delivered where it isn't registered, and an application that checks who sends a request refuses the event.
            if (scope.ServiceProvider.GetService<Deliveries>() is { } deliveries) deliveries.Delivered = delivered;
            try
            {
                return await scope.ServiceProvider.GetRequiredService<ISender>().Send(delivered, cancellationToken).ConfigureAwait(false);
            }
            // The next delivery would be refused as well.
            catch (Exception e) when (e is NotAuthenticatedException or NotAuthorizedException)
            {
                return new Reject(RejectReasons.Refused) { Description = e.Message };
            }
        }
    }

    // System.Text.Json calls a value not supported that doesn't say which derived type it is, or says it too late, although it is the message that
    // is wrong. What a converter throws has a stack trace, and what System.Text.Json says itself doesn't, as it only puts the path around it.
    private bool LacksType(Exception exception) => exception is NotSupportedException { InnerException: not { StackTrace: { } } } && HasDerivedTypes(json, []);

    // Whether the event is, or has in it, a type that only its derived types can be read as.
    private static bool HasDerivedTypes(JsonTypeInfo type, HashSet<Type> seen)
    {
        if (!seen.Add(type.Type)) return false;
        if (type is { Type.IsAbstract: true, PolymorphismOptions: { } }) return true;
        IEnumerable<Type?> parts =
        [
            type.ElementType,
            .. type.Properties.Select(property => property.PropertyType),
            .. type.PolymorphismOptions?.DerivedTypes.Select(derived => derived.DerivedType) ?? [],
            .. type.Kind == JsonTypeInfoKind.Union ? type.UnionCases.Select(c => c.CaseType) : [],
        ];
        return parts.Any(part => part is { } && type.Options.TryGetTypeInfo(part, out var info) && HasDerivedTypes(info, seen));
    }

    [LoggerMessage(LogLevel.Error, "The body of {EventName} ({CloudEventId}) can't be read as the event")]
    private partial void LogUnreadable(Exception exception, string eventName, string cloudEventId);
}
