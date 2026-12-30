using System.ComponentModel;
using System.Diagnostics;

using Azure.Messaging.ServiceBus;

using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Events;

namespace Rocket.Surgery.LaunchPad.AzureServiceBus;

/// <summary>
///     Sends one event of an event host to its topic. The code LaunchPad's analyzer writes for the host makes one for each event.
/// </summary>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class AzureServiceBusEventSender : IEventSender
{
    private readonly AzureServiceBusConnection _connection;
    private readonly ServiceBusSender _sender;

    private AzureServiceBusEventSender(AzureServiceBusConnection connection, string topic)
    {
        _connection = connection;
        _sender = connection.CreateSender(topic);
    }

    /// <summary>
    ///     Makes the sender of a topic, which
    ///     <see cref="AzureServiceBusServiceCollectionExtensions.AddAzureServiceBusTopic" /> registered.
    /// </summary>
    /// <param name="services">The application's services.</param>
    /// <param name="topic">The topic's name.</param>
    /// <returns>The sender.</returns>
    public static AzureServiceBusEventSender Create(IServiceProvider services, string topic) => new(services.GetRequiredService<AzureServiceBusConnection>(), topic);

    /// <inheritdoc />
    public TimeSpan MaxSendDuration => _connection.MaxSendDuration;

    /// <inheritdoc />
    public async ValueTask<int> SendAsync(IReadOnlyList<OutgoingEvent> events, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(events);

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(_connection.SendTimeout);
        try
        {
            if (events.Count > 1)
            {
                try
                {
                    if (await SendBatchAsync(events, deadline.Token).ConfigureAwait(false) is > 0 and var sent) return sent;
                }
                // The topic takes less than a batch may hold. The events go one at a time, until one of them turns out to be the reason.
                catch (ServiceBusException e) when (e.Reason is ServiceBusFailureReason.MessageSizeExceeded) { }
            }

            // A namespace can take a larger message alone than in a batch.
            var message = EventMessage.Create(events[0], _connection.Source);
            await SendAsync([events[0]], token => _sender.SendMessageAsync(message, token), deadline.Token).ConfigureAwait(false);
            return 1;
        }
        catch (ServiceBusException e) when (e.Reason is ServiceBusFailureReason.MessageSizeExceeded)
        {
            throw new EventRefusedException($"The event is larger than the topic {_sender.EntityPath} takes.", e);
        }
        // The client's own timeout, which is as long, can end first while a connection or a link is being opened.
        catch (Exception e) when (e is OperationCanceledException or ServiceBusException { Reason: ServiceBusFailureReason.ServiceTimeout } && !cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException($"The topic {_sender.EntityPath} did not take the events within {_connection.SendTimeout}.", e);
        }
    }

    // Sends as many as one batch holds, or none when the first is too large for any.
    private async Task<int> SendBatchAsync(IReadOnlyList<OutgoingEvent> events, CancellationToken cancellationToken)
    {
        using var batch = await _sender.CreateMessageBatchAsync(cancellationToken).ConfigureAwait(false);
        var count = 0;
        while (count < events.Count && batch.TryAddMessage(EventMessage.Create(events[count], _connection.Source))) count++;
        if (count > 0) await SendAsync([.. events.Take(count)], token => _sender.SendMessagesAsync(batch, token), cancellationToken).ConfigureAwait(false);
        return count;
    }

    // Each event's span is in the trace it was published in, so events that are sent together have one each.
    private async Task SendAsync(OutgoingEvent[] events, Func<CancellationToken, Task> send, CancellationToken cancellationToken)
    {
        var spans = Array.ConvertAll(events, outgoing => SendingInstrumentation.StartSend("servicebus", _sender.EntityPath, outgoing));
        // What the client traces itself belongs to the one event it sends, or to none of several.
        Activity.Current = spans is [var only] ? only : null;
        try
        {
            await send(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception e)
        {
            foreach (var span in spans) EventsInstrumentation.Fail(span, e);
            throw;
        }
        finally
        {
            foreach (var span in spans) span?.Dispose();
        }
    }
}
