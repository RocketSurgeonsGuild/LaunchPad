using System.Text.Json;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Events.EntityFramework;

namespace Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework;

/// <summary>
///     Adds a published event to the scope's DbContext, where the application's own SaveChanges writes it.
/// </summary>
internal sealed partial class Outbox<TContext, TEvent>(TContext context, string eventHost, string eventName, IOptions<JsonSerializerOptions> json, ILogger<Outbox<TContext, TEvent>> logger)
    : IEventOutbox<TEvent>, IDisposable
    where TContext : DbContext
    where TEvent : notnull
{
    private readonly List<OutboxMessage> _added = [];
    private readonly HashSet<OutboxMessage> _tried = [with(ReferenceEqualityComparer.Instance)];
    private readonly List<WaitingPush> _pushes = [];

    public ValueTask AddAsync(PublishedEvent<TEvent> published, EventCommit? commit, CancellationToken cancellationToken)
    {
        if (context.Model.FindEntityType(typeof(OutboxMessage)) is null)
        {
            throw new InvalidOperationException(
                $"The model of {typeof(TContext)} has no outbox, so it was not configured by the application's services; call modelBuilder.AddLaunchPadEvents() in its OnModelCreating."
            );
        }

        var interceptor = commit is null ? null : CommitInterceptor.Of(context);
        var message = OutboxMessage.Create(published, eventHost, eventName, json.Value);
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
        if (commit is { })
        {
            var push = new WaitingPush(commit, message, context, logger);
            interceptor!.WaitForSave(push);
            _pushes.Add(push);
        }

        return ValueTask.CompletedTask;
    }

    // The scope disposes it before the context it was given. A saved message has the key the database gave it, whatever became of it since.
    public void Dispose()
    {
        context.SavingChanges -= OnSaving;
        context.SavedChanges -= OnSaved;
        context.SaveChangesFailed -= OnSaveFailed;
        foreach (var message in _added.Where(message => message.Sequence == 0 && !_tried.Contains(message))) LogNotSaved(message.EventName, message.EventId, typeof(TContext));
        foreach (var push in _pushes.Where(push => push.MayBeLost)) logger.LogCommitNotSeen(push.EventType, push.EventId);
        _added.Clear();
        _tried.Clear();
        _pushes.Clear();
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

    [LoggerMessage(LogLevel.Warning, "{EventName} ({CloudEventId}) was published but never saved, so it is not sent or pushed; call SaveChangesAsync on the scope's {DbContext} after publishing")]
    private partial void LogNotSaved(string eventName, string cloudEventId, Type dbContext);
}
