using System.Text.Json;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework;

/// <summary>
///     Adds the published events of a scope to its DbContext, where the application's own SaveChanges writes them.
/// </summary>
internal sealed partial class OutboxChanges<TContext>(TContext context, IOptions<JsonSerializerOptions> json, ILogger<OutboxChanges<TContext>> logger) : IDisposable
    where TContext : DbContext
{
    private readonly List<OutboxMessage> _added = [];
    private readonly HashSet<OutboxMessage> _tried = [with(ReferenceEqualityComparer.Instance)];

    public void Add<TEvent>(PublishedEvent<TEvent> published, string eventHost)
        where TEvent : IEvent
    {
        if (context.Model.FindEntityType(typeof(OutboxMessage)) is null)
        {
            throw new InvalidOperationException(
                $"The model of {typeof(TContext)} has no outbox, so it was not configured by the application's services; call modelBuilder.AddLaunchPadEvents() in its OnModelCreating."
            );
        }

        var message = OutboxMessage.Create(published, eventHost, TEvent.EventName, json.Value);
        var state = context.Add(message).Property(added => added.TraceState);
        // It is the caller's, who mustn't be able to make the save fail, and a part of it would say something else.
        if (state.Metadata.GetMaxLength() < message.TraceState?.Length) state.CurrentValue = null;
        if (_added.Count == 0)
        {
            context.SavingChanges += OnSaving;
            context.SavedChanges += OnSaved;
            context.SaveChangesFailed += OnSaveFailed;
        }

        _added.Add(message);
    }

    // The scope disposes it before the context it was given. A saved message has the key the database gave it, whatever became of it since.
    public void Dispose()
    {
        context.SavingChanges -= OnSaving;
        context.SavedChanges -= OnSaved;
        context.SaveChangesFailed -= OnSaveFailed;
        foreach (var message in _added.Where(message => message.Sequence == 0 && !_tried.Contains(message))) LogNotSaved(message.EventName, message.EventId, typeof(TContext));
        _added.Clear();
        _tried.Clear();
    }

    // When a save fails, the application has the exception. SaveChangesFailed isn't raised for what an interceptor or a handler throws before the
    // save has begun, and only SaveChangesFailed knows of an event that one of them published. An event that left the context is in no save.
    private void OnSaving(object? sender, SavingChangesEventArgs e) => _tried.UnionWith(Unsaved());

    private void OnSaveFailed(object? sender, SaveChangesFailedEventArgs e) => _tried.UnionWith(Unsaved());

    // An interceptor can answer for the database, and then nothing threw and nothing was written.
    private void OnSaved(object? sender, SavedChangesEventArgs e) => _tried.ExceptWith(Unsaved());

    // A row that was saved but not accepted is still an addition, with the key of the database in place of a temporary one.
    private IEnumerable<OutboxMessage> Unsaved() =>
        _added.Where(message => message.Sequence == 0 && context.Entry(message) is { State: EntityState.Added } entry && entry.Property(added => added.Sequence).IsTemporary);

    [LoggerMessage(LogLevel.Warning, "{EventName} ({CloudEventId}) was published but never saved, so it is not sent; call SaveChangesAsync on the scope's {DbContext} after publishing")]
    private partial void LogNotSaved(string eventName, string cloudEventId, Type dbContext);
}
