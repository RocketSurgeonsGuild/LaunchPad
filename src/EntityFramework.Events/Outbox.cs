using System.Text.Json;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Events;

namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

/// <summary>
///     Adds a published event to the scope's DbContext, where the application's own SaveChanges writes it.
/// </summary>
internal sealed partial class Outbox<TContext, TEvent>(TContext context, string eventHost, string eventName, IOptions<JsonSerializerOptions> json, ILogger<Outbox<TContext, TEvent>> logger)
    : IEventOutbox<TEvent>, IDisposable
    where TContext : DbContext
    where TEvent : notnull
{
    private readonly List<OutboxMessage> _added = [];

    public ValueTask AddAsync(PublishedEvent<TEvent> published, CancellationToken cancellationToken)
    {
        if (context.Model.FindEntityType(typeof(OutboxMessage)) is null)
        {
            throw new InvalidOperationException(
                $"The model of {typeof(TContext)} has no outbox, so it was not configured by the application's services; call modelBuilder.AddLaunchPadEvents() in its OnModelCreating."
            );
        }

        var message = new OutboxMessage
        {
            EventId = published.Id,
            EventHost = eventHost,
            EventName = eventName,
            // PostgreSQL's timestamp with time zone takes UTC only.
            Time = published.Time.ToUniversalTime(),
            TraceParent = published.TraceParent,
            TraceState = published.TraceState,
            Content = JsonSerializer.SerializeToUtf8Bytes(published.Event, json.Value.GetTypeInfo<TEvent>()),
        };
        context.Add(message);
        _added.Add(message);
        return ValueTask.CompletedTask;
    }

    // The scope disposes it before the context it was given. A saved message has the key the database gave it, whatever became of it since.
    public void Dispose()
    {
        foreach (var message in _added.Where(message => message.Sequence == 0)) LogNotSaved(message.EventName, message.EventId, typeof(TContext));
        _added.Clear();
    }

    [LoggerMessage(LogLevel.Warning, "{EventName} ({EventId}) was published but never saved, so it is not sent; call SaveChangesAsync on the scope's {DbContext} after publishing")]
    private partial void LogNotSaved(string eventName, string eventId, Type dbContext);
}
