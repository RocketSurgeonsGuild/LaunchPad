using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Events;

namespace Extensions.Tests;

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

        await clients.Pushed.Should().BeEquivalentTo(["39A", "41"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Keep_A_Refused_Event_In_Its_Document()
    {
        var database = new DocumentDatabase();
        await using var services = Services(database, new Broker { Refuses = "39A" });

        await Launch(services, "39A", save: true);
        await services.GetRequiredService<IOutboxSender>().SendAllAsync(Cancellation);

        await database.Documents["39A"].Outbox.Single().RefusedReason.Should().BeEqualTo("too large");
    }

    // The first question to a database can take long, as it opens the connection. Nobody else has the lease, so the run has to send.
    [Test]
    public async Task Should_Send_When_The_Lease_Took_Long_To_Get()
    {
        var (database, broker) = (new DocumentDatabase { FirstLeaseTakes = TimeSpan.FromSeconds(1.2) }, new Broker());
        await using var services = Services(database, broker, options => options.LeaseDuration = TimeSpan.FromSeconds(2));

        await Launch(services, "39A", save: true);
        await services.GetRequiredService<IOutboxSender>().SendAllAsync(Cancellation);

        await broker.Sent.Should().BeEquivalentTo(["""{"pad":"39A"}"""]);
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
        await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(new Launched(pad), Cancellation);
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

        public async Task Save()
        {
            database.Documents[Document!.Id] = Document;
            foreach (var commit in Commits) await commit.CommittedAsync();
            Commits.Clear();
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

        public Task VerifyAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public TimeSpan FirstLeaseTakes { get; set; }

        public async Task<bool> TakeLeaseAsync(Guid holder, TimeSpan duration, CancellationToken cancellationToken)
        {
            var takes = FirstLeaseTakes;
            FirstLeaseTakes = TimeSpan.Zero;
            await Task.Delay(takes, cancellationToken);
            return ( Holder ??= holder ) == holder;
        }

        public Task ReleaseLeaseAsync(Guid holder, CancellationToken cancellationToken)
        {
            if (Holder == holder) Holder = null;
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<OutboxMessage>> ReadAsync(int count, IReadOnlyCollection<OutboxRoute> except, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<OutboxMessage>>(
                [
                    .. Documents.Values.SelectMany(document => document.Outbox.Select(message => Read(document, message, null)))
                                .Where(message => message.RefusedAt is null && !except.Contains(new(message.EventHost, message.EventName)))
                                .OrderBy(message => message.Time)
                                .Take(count),
                ]
            );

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

        private static bool IsSame(OutboxMessage left, OutboxMessage right) => (left.EventId, left.EventHost) == (right.EventId, right.EventHost);

        private static DocumentMessage Read(Document document, OutboxMessage message, string? refused) =>
            new()
            {
                DocumentId = document.Id,
                EventId = message.EventId,
                EventHost = message.EventHost,
                EventName = message.EventName,
                Time = message.Time,
                Content = message.Content,
                RefusedAt = refused is null ? message.RefusedAt : DateTimeOffset.UtcNow,
                RefusedReason = refused ?? message.RefusedReason,
            };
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

        public string? Refuses { get; init; }

        public TimeSpan MaxSendDuration => TimeSpan.FromSeconds(1);

        public ValueTask<int> SendAsync(IReadOnlyList<OutgoingEvent> events, CancellationToken cancellationToken)
        {
            foreach (var json in events.Select(e => Encoding.UTF8.GetString(e.Content.Span)))
            {
                if (Refuses is { } refused && json.Contains(refused, StringComparison.Ordinal)) throw new EventRefusedException("too large");
                Sent.Enqueue(json);
            }

            return new(events.Count);
        }
    }
}
