using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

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

        // An event published over server-sent events alone can have its context in ASP.NET Core's HTTP JSON options, which a worker doesn't have.
        if (!json.Value.TryGetTypeInfo(typeof(TEvent), out var typeInfo))
        {
            throw new NotSupportedException(
                $"No JSON context registered in the application's services has metadata for {typeof(TEvent)}; add [JsonSerializable(typeof({typeof(TEvent).Name}))] to a context and register it with services.AddJsonTypeInfoResolver(...). The HTTP JSON options are not used for the outbox."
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
            Content = JsonSerializer.SerializeToUtf8Bytes(published.Event, (JsonTypeInfo<TEvent>)typeInfo),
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
