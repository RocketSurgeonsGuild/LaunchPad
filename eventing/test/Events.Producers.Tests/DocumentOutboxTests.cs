using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;

using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Tests;

namespace Events.Producers.Tests;

/// <summary>
///     An outbox that is no table: a document database, whose documents hold their own events. It is saved with one write of the document, so
///     nothing but the document's save commits an event.
/// </summary>
public partial class DocumentOutboxTests
{
    private const string EventHost = "Tests.LaunchEvents";

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Send_The_Events_Of_Saved_Documents_And_Take_Them_Out()
    {
        var (database, broker) = (new DocumentDatabase(), new Broker());
        await using var services = Services(database, broker);

        await Launch(services, "39A", save: true);
        await Launch(services, "40", save: false);
        await Launch(services, "41", save: true);
        await services.GetRequiredService<IOutboxSender>().SendAllAsync(Cancellation);

        await broker.Sent.Should().BeEquivalentTo(["""{"pad":"39A"}""", """{"pad":"41"}"""]);
        await database.Documents.Values.Sum(document => document.Outbox.Count).Should().BeEqualTo(0);
        await database.Documents.Keys.Should().BeEquivalentTo(["39A", "41"]);
        await database.Holder.Should().BeNull();
    }

    // A host that pushes to clients lists the event too. The session is what knows when the document, and the event in it, is saved.
    [Test]
    public async Task Should_Push_The_Events_Of_Saved_Documents()
    {
        var clients = new Clients();
        await using var services = Services(new(), new Broker(), configureServices: collection => collection.AddSingleton<IEventPusher<Launched>>(clients));

        await Launch(services, "39A", save: true);
        await Launch(services, "40", save: false);
        await Launch(services, "41", save: true);

        await services.GetRequiredService<EventPushQueue>().PushedAsync().WaitAsync(TimeSpan.FromSeconds(30), Cancellation);
        await clients.Pushed.Should().BeEquivalentTo(["39A", "41"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Keep_A_Refused_Event_In_Its_Document()
    {
        var database = new DocumentDatabase();
        var logs = new TestLogs();
        await using var services = Services(database, new Broker { Refuses = "39A" }, configureServices: collection => collection.AddLogging(logging => logging.AddProvider(logs)));

        await Launch(services, "39A", save: true);
        await services.GetRequiredService<IOutboxSender>().SendAllAsync(Cancellation);

        var refused = database.Documents["39A"].Outbox.Single();
        await refused.RefusedReason.Should().BeEqualTo("too large");
        await logs.Of(LogLevel.Error).Single().Should().Contain($"({refused.EventId}) of");
    }

    // Whatever keeps the outbox, LaunchPad lists what was refused, sends it again and deletes it in the end.
    [Test]
    public async Task Should_List_Resend_And_Delete_Refused_Events_In_Documents()
    {
        var (database, broker) = (new DocumentDatabase(), new Broker { Refuses = "large" });
        await using var services = Services(database, broker);
        var (sender, refused) = (services.GetRequiredService<IOutboxSender>(), services.GetRequiredService<IRefusedEvents>());
        foreach (var pad in new[] { "large 1", "39A", "large 2" }) await Launch(services, pad, save: true);
        await sender.SendAllAsync(Cancellation);

        await refused.Outbox.Should().BeEqualTo("launches");
        var listed = await refused.ListAsync(cancellationToken: Cancellation);
        await listed.Select(message => message.RefusedReason).Should().BeEquivalentTo(["too large", "too large"]);

        broker.Refuses = "large 2";
        await ( await refused.ResendAllAsync(Cancellation) ).Should().BeEqualTo(2);
        await sender.SendAllAsync(Cancellation);
        await broker.Sent.Should().BeEquivalentTo(["""{"pad":"39A"}""", """{"pad":"large 1"}"""]);

        database.Time.Advance(TimeSpan.FromDays(30));
        await sender.SendAllAsync(Cancellation);
        await database.Documents["large 2"].Outbox.Should().HaveSingleItem();
        database.Time.Advance(TimeSpan.FromHours(1));
        await sender.SendAllAsync(Cancellation);
        await database.Documents["large 2"].Outbox.Should().BeEmpty();
    }

    [Test]
    public async Task Should_Report_An_Event_In_A_Document_That_Can_Not_Be_Sent()
    {
        var (database, logs) = (new DocumentDatabase(), new Warnings());
        await using var services = Services(database, new Broker { IsAway = true }, options => options.ReportAttempts = 3, logs.AddTo);
        await Launch(services, "39A", save: true);

        for (var run = 0; run < 5; run++)
        {
            await services.GetRequiredService<IOutboxSender>().SendAllAsync(Cancellation);
            database.Time.Advance(TimeSpan.FromMinutes(1));
        }

        await database.Documents["39A"].Outbox.Single().Attempts.Should().BeEqualTo(5);
        await logs.Messages.Where(message => message.Contains("can't be sent: it failed 3 times", StringComparison.Ordinal)).Should().HaveSingleItem();
    }

    // The first question to a database can take long, as it opens the connection. Nobody else has the lease, so the run has to send.
    [Test]
    public async Task Should_Send_When_The_Lease_Took_Long_To_Get()
    {
        var (database, broker) = (new DocumentDatabase { FirstLeaseTakes = TimeSpan.FromSeconds(40) }, new Broker());
        await using var services = Services(database, broker, options => options.LeaseDuration = TimeSpan.FromMinutes(1));

        await Launch(services, "39A", save: true);
        await services.GetRequiredService<IOutboxSender>().SendAllAsync(Cancellation);

        await broker.Sent.Should().BeEquivalentTo(["""{"pad":"39A"}"""]);
    }

    // This instance can't use the lease it gets, and must not keep it from one that can.
    [Test]
    public async Task Should_Say_So_And_Let_Another_Send_When_The_Lease_Always_Comes_Too_Late()
    {
        var (database, slow, fast, logs) = (new DocumentDatabase { EveryLeaseTakes = TimeSpan.FromSeconds(31) }, new Broker(), new Broker(), new Warnings());
        await using var services = Services(database, slow, options => options.LeaseDuration = TimeSpan.FromMinutes(1), logs.AddTo);
        await using var others = Services(database, fast);
        await Launch(services, "39A", save: true);

        // The background service asks again every few seconds, and says it once.
        for (var question = 0; question < 2; question++) await services.GetRequiredService<IOutboxSender>().SendBatchAsync(Cancellation);
        await logs.Messages.Single().Should().Contain("OutboxOptions.LeaseDuration");
        // A run of a timer says it each time, or it would look like one that had nothing to send.
        for (var run = 0; run < 2; run++) await services.GetRequiredService<IOutboxSender>().SendAllAsync(Cancellation);
        await logs.Messages.Count(message => message.Contains("OutboxOptions.LeaseDuration", StringComparison.Ordinal)).Should().BeEqualTo(3);

        await slow.Sent.Should().BeEmpty();
        await database.Holder.Should().BeNull();

        database.EveryLeaseTakes = TimeSpan.Zero;
        await others.GetRequiredService<IOutboxSender>().SendAllAsync(Cancellation);
        await fast.Sent.Should().BeEquivalentTo(["""{"pad":"39A"}"""]);
    }

    // The batch is full, so there can be more; but a run that went on at once would never end.
    [Test]
    public async Task Should_End_A_Run_When_Reading_Uses_Up_The_Lease()
    {
        var (database, broker, logs) = (new DocumentDatabase { ReadTakes = TimeSpan.FromSeconds(61) }, new Broker(), new Warnings());
        await using var services = Services(
            database,
            broker,
            options =>
            {
                options.LeaseDuration = TimeSpan.FromMinutes(1);
                options.BatchSize = 1;
            },
            logs.AddTo
        );
        await Launch(services, "39A", save: true);

        await services.GetRequiredService<IOutboxSender>().SendAllAsync(Cancellation).WaitAsync(TimeSpan.FromSeconds(30), Cancellation);

        await broker.Sent.Should().BeEmpty();
        await logs.Messages.Single().Should().Contain("OutboxOptions.LeaseDuration");
        await database.Holder.Should().BeNull();
    }

    [Test]
    public async Task Should_Have_One_Sender_For_Each_Outbox()
    {
        var services = new ServiceCollection();

        await services.TryAddOutbox("launches", _ => new DocumentDatabase()).Should().BeTrue();
        await services.TryAddOutbox("launches", _ => new DocumentDatabase()).Should().BeFalse();
        await services.TryAddOutbox("rockets", _ => new DocumentDatabase()).Should().BeTrue();
        await services.TryAddOutboxRoute("launches", new(EventHost, "Launched"), _ => new Broker()).Should().BeTrue();
        await services.TryAddOutboxRoute("launches", new(EventHost, "Launched"), _ => new Broker()).Should().BeFalse();
        await services.TryAddOutboxRoute("rockets", new(EventHost, "Launched"), _ => new Broker()).Should().BeTrue();

        await using var provider = services.BuildServiceProvider();
        await provider.GetServices<IOutboxSender>().Select(sender => sender.Outbox).Should().BeEquivalentTo(["launches", "rockets"]);
    }

    private static ServiceProvider Services(DocumentDatabase database, Broker broker, Action<OutboxOptions>? configure = null, Action<IServiceCollection>? configureServices = null)
    {
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(database.Time);
        if (configure is { }) services.Configure(configure);
        services.Configure<JsonSerializerOptions>(
            options =>
            {
                options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
                options.TypeInfoResolverChain.Add(Json.Default);
            }
        );
        services.AddScoped<Session>(_ => new(database));
        services.AddScoped<IEventOutbox<Launched>, DocumentOutbox>();
        services.TryAddOutbox("launches", _ => database);
        services.TryAddOutboxRoute("launches", new(EventHost, nameof(Launched)), _ => broker);
        configureServices?.Invoke(services);
        return services.BuildServiceProvider();
    }

    private static async Task Launch(IServiceProvider services, string pad, bool save)
    {
        await using var scope = services.CreateAsyncScope();
        var session = scope.ServiceProvider.GetRequiredService<Session>();
        session.Document = new(pad);
        await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(new Launched(pad), cancellationToken: Cancellation);
        if (save) await session.Save();
    }

    public sealed record Launched(string Pad);

    [JsonSerializable(typeof(Launched))]
    [JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
    private sealed partial class Json : JsonSerializerContext;

    private sealed record Document(string Id)
    {
        public List<OutboxMessage> Outbox { get; } = [];
    }

    /// <summary>The unit of work of a document database: one document.</summary>
    private sealed class Session(DocumentDatabase database)
    {
        public Document? Document { get; set; }

        public List<EventCommit> Commits { get; } = [];

        public Task Save()
        {
            database.Documents[Document!.Id] = Document;
            foreach (var commit in Commits) commit.Committed();
            Commits.Clear();
            return Task.CompletedTask;
        }
    }

    private sealed class DocumentOutbox(Session session, Microsoft.Extensions.Options.IOptions<JsonSerializerOptions> json) : IEventOutbox<Launched>
    {
        public ValueTask AddAsync(PublishedEvent<Launched> published, EventCommit? commit, CancellationToken cancellationToken)
        {
            session.Document!.Outbox.Add(OutboxMessage.Create(published, EventHost, nameof(Launched), json.Value));
            if (commit is { }) session.Commits.Add(commit);
            return ValueTask.CompletedTask;
        }
    }

    /// <summary>A message with the document it is in, which is how the store finds it again.</summary>
    private sealed class DocumentMessage : OutboxMessage
    {
        public required string DocumentId { get; init; }
    }

    private sealed class DocumentDatabase : IOutboxStore
    {
        public ConcurrentDictionary<string, Document> Documents { get; } = [];

        public Guid? Holder { get; private set; }

        /// <summary>The clock of the application, which goes on while the database takes its time.</summary>
        public FakeTimeProvider Time { get; } = new();

        public Task VerifyAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public TimeSpan FirstLeaseTakes { get; set; }

        public TimeSpan EveryLeaseTakes { get; set; }

        public TimeSpan ReadTakes { get; init; }

        public Task<bool> TakeLeaseAsync(Guid holder, TimeSpan duration, CancellationToken cancellationToken)
        {
            var takes = FirstLeaseTakes;
            FirstLeaseTakes = TimeSpan.Zero;
            Time.Advance(takes + EveryLeaseTakes);
            return Task.FromResult(( Holder ??= holder ) == holder);
        }

        public Task ReleaseLeaseAsync(Guid holder, CancellationToken cancellationToken)
        {
            if (Holder == holder) Holder = null;
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<OutboxMessage>> ReadAsync(int count, IReadOnlyCollection<OutboxRoute> except, CancellationToken cancellationToken)
        {
            Time.Advance(ReadTakes);
            IReadOnlyList<OutboxMessage> read =
            [
                .. Documents.Values.SelectMany(document => document.Outbox.Select(message => Read(document, message, null)))
                            .Where(message => message.RefusedAt is null && !except.Contains(new(message.EventHost, message.EventName)))
                            .OrderBy(message => message.Time)
                            .Take(count),
            ];
            return Task.FromResult(read);
        }

        public Task DeleteAsync(IReadOnlyCollection<OutboxMessage> messages, CancellationToken cancellationToken)
        {
            foreach (var message in messages.Cast<DocumentMessage>()) Documents[message.DocumentId].Outbox.RemoveAll(other => IsSame(other, message));
            return Task.CompletedTask;
        }

        public Task RefuseAsync(OutboxMessage message, string reason, CancellationToken cancellationToken)
        {
            var document = Documents[( (DocumentMessage)message ).DocumentId];
            document.Outbox[document.Outbox.FindIndex(other => IsSame(other, message))] = Read(document, message, reason);
            return Task.CompletedTask;
        }

        public Task FailAsync(OutboxMessage message, bool isReported, CancellationToken cancellationToken)
        {
            var document = Documents[( (DocumentMessage)message ).DocumentId];
            document.Outbox[document.Outbox.FindIndex(other => IsSame(other, message))] = Read(document, message, null, message.Attempts + 1, isReported ? Now : message.ReportedAt);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<OutboxMessage>> ReadRefusedAsync(int count, OutboxMessage? after, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<OutboxMessage>>([.. Refused.SkipWhile(message => after is { } && message.RefusedAt <= after.RefusedAt).Take(count)]);

        public Task<int> ResendRefusedAsync(string? eventId, CancellationToken cancellationToken)
        {
            DocumentMessage[] refused = [.. Refused.Where(message => eventId is null || message.EventId == eventId)];
            foreach (var message in refused)
            {
                var document = Documents[message.DocumentId];
                document.Outbox[document.Outbox.FindIndex(other => IsSame(other, message))] = new()
                {
                    EventId = message.EventId,
                    EventHost = message.EventHost,
                    EventName = message.EventName,
                    Time = message.Time,
                    Content = message.Content,
                };
            }

            return Task.FromResult(refused.Length);
        }

        public Task<int> DeleteRefusedAsync(TimeSpan retention, int count, CancellationToken cancellationToken)
        {
            DocumentMessage[] old = [.. Refused.Where(message => message.RefusedAt < Now - retention).Take(count)];
            foreach (var message in old) Documents[message.DocumentId].Outbox.RemoveAll(other => IsSame(other, message));
            return Task.FromResult(old.Length);
        }

        public Task<OutboxBacklog> MeasureAsync(int most, CancellationToken cancellationToken)
        {
            OutboxMessage[] waiting = [.. Documents.Values.SelectMany(document => document.Outbox).Where(message => message.RefusedAt is null).OrderBy(message => message.Time)];
            return Task.FromResult(new OutboxBacklog(Math.Min(waiting.Length, most), waiting.FirstOrDefault()?.Time, Math.Min(Refused.Count(), most)));
        }

        private DateTime Now => Time.GetUtcNow().UtcDateTime;

        private IEnumerable<DocumentMessage> Refused =>
            Documents.Values.SelectMany(document => document.Outbox.Select(message => Read(document, message, null))).Where(message => message.RefusedAt is { }).OrderBy(message => message.RefusedAt);

        private static bool IsSame(OutboxMessage left, OutboxMessage right) => (left.EventId, left.EventHost) == (right.EventId, right.EventHost);

        private DocumentMessage Read(Document document, OutboxMessage message, string? refused, int? attempts = null, DateTime? reportedAt = null) =>
            new()
            {
                DocumentId = document.Id,
                EventId = message.EventId,
                EventHost = message.EventHost,
                EventName = message.EventName,
                Time = message.Time,
                Content = message.Content,
                Attempts = attempts ?? message.Attempts,
                ReportedAt = reportedAt ?? message.ReportedAt,
                RefusedAt = refused is null ? message.RefusedAt : Now,
                RefusedReason = refused ?? message.RefusedReason,
            };
    }

    private sealed class Warnings : ILoggerProvider, ILogger
    {
        public ConcurrentQueue<string> Messages { get; } = [];

        public void AddTo(IServiceCollection services) => services.AddLogging(logging => logging.AddProvider(this));

        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Warning;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel)) Messages.Enqueue(formatter(state, exception));
        }

        public void Dispose() { }
    }

    private sealed class Clients : IEventPusher<Launched>
    {
        public List<string> Pushed { get; } = [];

        public ValueTask PushAsync(PublishedEvent<Launched> published, CancellationToken cancellationToken)
        {
            Pushed.Add(published.Event.Pad);
            return ValueTask.CompletedTask;
        }
    }

    private sealed class Broker : IEventSender
    {
        public ConcurrentQueue<string> Sent { get; } = [];

        public string? Refuses { get; set; }

        public bool IsAway { get; init; }

        public TimeSpan MaxSendDuration => TimeSpan.FromMilliseconds(500);

        public ValueTask<int> SendAsync(IReadOnlyList<OutgoingEvent> events, CancellationToken cancellationToken)
        {
            if (IsAway) throw new TimeoutException("the broker is away");
            foreach (var json in events.Select(e => Encoding.UTF8.GetString(e.Content.Span)))
            {
                if (Refuses is { } refused && json.Contains(refused, StringComparison.Ordinal)) throw new EventRefusedException("too large");
                Sent.Enqueue(json);
            }

            return new(events.Count);
        }
    }
}
