using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Channels;

using Amqp;
using Amqp.Framing;
using Amqp.Handler;
using Amqp.Listener;
using Amqp.Sasl;
using Amqp.Types;

namespace Events.AzureServiceBus.Tests.Broker;

/// <summary>
///     As much of a Service Bus namespace as a client that sends and receives needs: an AMQP listener that takes the client's token whatever it
///     is, keeps every message as it came over the wire and delivers it to each subscription until it is settled, and the HTTP endpoint that
///     manages topics and subscriptions. It is not Service Bus, which the tests on the emulator are for: a lock never ends, and there is no limit
///     to the deliveries. It can fail in ways the emulator can't be told to.
/// </summary>
public sealed class FakeServiceBus : IDisposable
{
    private const string Scheme = "listener";

    private readonly ContainerHost _host;
    private readonly HttpListener _http;
    private readonly int _port;
    private readonly int _httpPort;
    private readonly ConcurrentDictionary<string, Subscription> _subscriptions = new(StringComparer.OrdinalIgnoreCase);
    private readonly Channel<Settled> _settled = Channel.CreateUnbounded<Settled>();

    public FakeServiceBus()
    {
        var connections = new Connections(this);
        _port = connections.Port;
        _host = new(new Address("127.0.0.1", _port, scheme: Scheme));
        _host.CustomTransports.Add(Scheme, connections);
        _host.Listeners[0].SASL.EnableAnonymousMechanism = true;
        // The Azure clients' name for "no SASL, a token over the connection instead".
        _host.Listeners[0].SASL.EnableMechanism("MSSBCBS", new TokenLater());
        _host.Listeners[0].HandlerFactory = _ => new LockTokens();
        _host.RegisterRequestProcessor("$cbs", new TakeAnyToken());
        _host.RegisterLinkProcessor(new Topics(this));
        _host.Open();
        (_http, _httpPort) = StartHttp();
        _ = ManageAsync();
    }

    /// <summary>What a client connects with. UseDevelopmentEmulator is what turns TLS off.</summary>
    public string ConnectionString => ConnectionStringFor(_port);

    public string AdministrationConnectionString => ConnectionStringFor(_httpPort);

    /// <summary>Every message, in the order it came.</summary>
    public ConcurrentQueue<Received> Messages { get; } = [];

    /// <summary>How many transfers there were: a batch is one.</summary>
    public int Transfers { get; private set; }

    /// <summary>The topics and subscriptions (<c>topic/Subscriptions/name</c>) that were created.</summary>
    public ConcurrentQueue<string> Created { get; } = [];

    /// <summary>The topics there are, or null when there is every one.</summary>
    public HashSet<string>? Existing { get; set; }

    /// <summary>The largest message a link takes, 256 KB as in the standard tier.</summary>
    public ulong MaxMessageSize { get; set; } = 256 * 1024;

    /// <summary>What a transfer is answered with in place of being taken, by its size.</summary>
    public Func<int, Error?> Refuse { get; set; } = _ => null;

    /// <summary>Whether a transfer is never answered.</summary>
    public bool Hang { get; set; }

    /// <summary>How long a write goes on after the client has what was written, as on a machine that is busy.</summary>
    public TimeSpan WriteLasts { get; set; }

    /// <summary>Raised for every message that is taken.</summary>
    public event Action<Received>? Taken;

    /// <summary>Everything a subscription's messages were settled with, in order.</summary>
    public ConcurrentQueue<Settled> AllSettled { get; } = [];

    /// <summary>What settling a message is answered with in place of being done, by the message's ID.</summary>
    public Func<string, Error?> RefuseSettlement { get; set; } = _ => null;

    /// <summary>Raised for every message that is settled, before the client is told.</summary>
    public event Action<Settled>? Settling;

    /// <summary>The next settlement, once for each.</summary>
    public async Task<Settled> Settlement()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        try
        {
            return await _settled.Reader.ReadAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            throw new TimeoutException(
                $"No message was settled for 30 seconds. Settled before: {List(AllSettled.Select(settled => $"{settled.MessageId} {settled.Outcome} {settled.DeliveryCount}"))}. {string.Join(" ", _subscriptions.Values.Select(subscription => subscription.Left))}"
            );
        }
    }

    public void Dispose()
    {
        _http.Close();
        _host.Close();
    }

    /// <summary>What a client connects to a port of this machine with.</summary>
    public static string ConnectionStringFor(int port) => $"Endpoint=sb://127.0.0.1:{port};SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=SAS_KEY_VALUE;UseDevelopmentEmulator=true;";

    private static string List(IEnumerable<string> of) => string.Join(", ", of) is { Length: > 0 } list ? list : "none";

    // An HttpListener can't be given port 0. Another program can take the port that was free a moment ago, and then this one takes the next.
    private static (HttpListener Listener, int Port) StartHttp()
    {
        for (var attempts = 1; ; attempts++)
        {
            int port;
            using (var free = new TcpListener(IPAddress.Loopback, 0))
            {
                free.Start();
                port = ( (IPEndPoint)free.LocalEndpoint ).Port;
            }

            var http = new HttpListener { Prefixes = { $"http://127.0.0.1:{port}/", $"http://localhost:{port}/" } };
            try
            {
                http.Start();
                return (http, port);
            }
            catch (HttpListenerException) when (attempts < 20)
            {
                http.Close();
            }
        }
    }

    private void Take(string topic, Message message)
    {
        // A batch is one transfer whose body is a list of messages, each encoded as a message is.
        foreach (var one in message.BodySection is DataList batch ? Enumerable.Range(0, batch.Count).Select(i => Message.Decode(new(batch[i].Binary, 0, batch[i].Binary.Length, batch[i].Binary.Length))) : Unbatch(message))
        {
            var received = new Received(
                topic,
                one.Properties.MessageId,
                one.Properties.Subject,
                one.Properties.ContentType,
                one.ApplicationProperties?.Map.ToDictionary(property => (string)property.Key, property => property.Value) ?? [],
                one.BodySection is Data data ? Encoding.UTF8.GetString(data.Binary) : throw new InvalidOperationException($"The body is {one.BodySection?.GetType()}.")
            );
            Messages.Enqueue(received);
            Taken?.Invoke(received);
            var encoded = one.Encode();
            foreach (var (path, subscription) in _subscriptions)
            {
                if (path.StartsWith($"{topic}/", StringComparison.OrdinalIgnoreCase)) subscription.Add(new(encoded.Buffer[encoded.Offset..( encoded.Offset + encoded.Length )], 0));
            }
        }
    }

    // A batch of one message has one data section, like a message of its own; its format tells them apart.
    private static IEnumerable<Message> Unbatch(Message message) =>
        message is { Format: not 0, BodySection: Data data } ? [Message.Decode(new(data.Binary, 0, data.Binary.Length, data.Binary.Length))] : [message];

    private async Task ManageAsync()
    {
        while (_http.IsListening)
        {
            HttpListenerContext context;
            try
            {
                context = await _http.GetContextAsync();
            }
            catch (Exception) when (!_http.IsListening)
            {
                return;
            }

            var path = context.Request.Url!.AbsolutePath.Trim('/');
            var isSubscription = path.Contains("/Subscriptions/", StringComparison.OrdinalIgnoreCase);
            var exists = Created.Contains(path);
            if (context.Request.HttpMethod == "PUT")
            {
                if (!exists) Created.Enqueue(path);
                if (isSubscription) _subscriptions.TryAdd(path, new(this, path));
                context.Response.StatusCode = exists ? 409 : 201;
                exists = true;
            }
            else
            {
                context.Response.StatusCode = exists ? 200 : 404;
            }

            if (exists)
            {
                await context.Response.OutputStream.WriteAsync(
                    Encoding.UTF8.GetBytes(
                        $"""<entry xmlns="http://www.w3.org/2005/Atom"><title type="text">{path.Split('/')[^1]}</title><content type="application/xml"><{( isSubscription ? "Subscription" : "Topic" )}Description xmlns="http://schemas.microsoft.com/netservices/2010/10/servicebus/connect" /></content></entry>"""
                    )
                );
            }

            context.Response.Close();
        }
    }

    /// <summary>
    ///     Accepts the clients on a port that is this broker's alone. AMQPNetLite's own listener sets ReuseAddress, with which .NET lets two
    ///     listeners have one port on Linux and macOS: two brokers that found the same port free both listened, without an error, and one took
    ///     the messages the other one's test had told it to refuse.
    /// </summary>
    private sealed class Connections : TransportProvider
    {
        private readonly FakeServiceBus _owner;
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
        private volatile bool _closed;

        public Connections(FakeServiceBus owner)
        {
            _owner = owner;
            AddressSchemes = [Scheme];
            _listener.Start();
        }

        public int Port => ( (IPEndPoint)_listener.LocalEndpoint ).Port;

        public override async Task<IAsyncTransport> CreateAsync(Address address)
        {
            try
            {
                var socket = await _listener.AcceptSocketAsync();
                socket.NoDelay = true;
                return new Transport(_owner, new(socket, ownsSocket: true));
            }
            // The host asks for the next connection whatever happened to the last, and goes on asking once it is closed.
            catch when (_closed)
            {
                await Task.Delay(Timeout.Infinite);
                throw;
            }
        }

        public override void Dispose()
        {
            _closed = true;
            _listener.Dispose();
        }
    }

    private sealed class Transport(FakeServiceBus owner, NetworkStream stream) : IAsyncTransport
    {
        public void SetConnection(Connection connection) { }

        public void Send(ByteBuffer buffer) => stream.Write(buffer.Buffer, buffer.Offset, buffer.Length);

        public async Task SendAsync(IList<ByteBuffer> bufferList, int listSize)
        {
            foreach (var buffer in bufferList) await stream.WriteAsync(buffer.Buffer.AsMemory(buffer.Offset, buffer.Length));
            // Not a delay: AMQPNetLite's session doesn't wait for this method to end, only for the thread that calls it.
            if (owner.WriteLasts > TimeSpan.Zero) Thread.Sleep(owner.WriteLasts);
        }

        public int Receive(byte[] buffer, int offset, int count) => stream.Read(buffer, offset, count);

        // All that is asked for, so that a frame comes whole: AMQPNetLite reads its size, and then the rest of it.
        public async Task<int> ReceiveAsync(byte[] buffer, int offset, int count)
        {
            var read = await stream.ReadAtLeastAsync(buffer.AsMemory(offset, count), count, throwOnEndOfStream: false);
            LimitWindow(buffer.AsSpan(offset, read));
            return read;
        }

        public void Close() => stream.Dispose();

        // The Azure client says in each flow that its session takes any number of transfers (an incoming-window of uint.MaxValue). AMQPNetLite
        // adds the ID of the next transfer the client expects, takes off that of the next one it sends itself, and counts a transfer as sent
        // only after it was written. When the client's next flow is read before that, the sum is one more than a uint holds: a
        // window of 0, with which the session writes no other delivery until the next flow, and a client that waits for messages sends none.
        // Half as many is still more than there ever are. The fields are those of a flow in the AMQP specification, 2.7.4.
        private static void LimitWindow(Span<byte> frame)
        {
            if (frame is not [2, 0, _, _, 0, 0x53, 0x13, 0xc0, _, _, var nextIncomingId, ..]) return;
            var window = frame[( 10 + nextIncomingId switch { 0x70 => 5, 0x52 => 2, _ => 1 } )..];
            if (window is [0x70, 0xff, 0xff, 0xff, 0xff, ..]) window[1] = 0x7f;
        }
    }

    private sealed class Topics(FakeServiceBus owner) : ILinkProcessor
    {
        public void Process(AttachContext attachContext)
        {
            // The client receives.
            if (attachContext.Attach.Role)
            {
                var path = ( (Source)attachContext.Attach.Source ).Address.TrimStart('/');
                if (owner._subscriptions.TryGetValue(path, out var subscription))
                {
                    attachContext.Complete(new SourceLinkEndpoint(subscription, attachContext.Link), 0);
                }
                else
                {
                    attachContext.Complete(new Error(ErrorCode.NotFound) { Description = $"The messaging entity '{path}' could not be found." });
                }

                return;
            }

            var topic = ( (Target)attachContext.Attach.Target ).Address.TrimStart('/');
            if (owner.Existing?.Contains(topic) == false)
            {
                attachContext.Complete(new Error(ErrorCode.NotFound) { Description = $"The messaging entity '{topic}' could not be found." });
                return;
            }

            attachContext.Attach.MaxMessageSize = owner.MaxMessageSize;
            attachContext.Complete(new Topic(owner, topic), 100);
        }
    }

    private sealed class Topic(FakeServiceBus owner, string topic) : LinkEndpoint
    {
        public override void OnMessage(MessageContext messageContext)
        {
            owner.Transfers++;
            if (owner.Hang) return;
            if (owner.Refuse(messageContext.Message.GetEstimatedMessageSize()) is { } error)
            {
                messageContext.Complete(error);
                return;
            }

            owner.Take(topic, messageContext.Message);
            messageContext.Complete();
        }

        public override void OnFlow(FlowContext flowContext) { }

        public override void OnDisposition(DispositionContext dispositionContext) { }
    }

    private sealed record Pending(byte[] Encoded, int Failures);

    // What is settled goes to the test, and what is given back to the next receiver, with one more delivery behind it.
    private sealed class Subscription(FakeServiceBus owner, string path) : IMessageSource
    {
        private readonly Channel<Pending> _pending = Channel.CreateUnbounded<Pending>();
        private readonly ConcurrentDictionary<ReceiveContext, string> _sent = [];
        private long _sequence;

        /// <summary>What isn't settled, for a test that waits for it.</summary>
        public string Left => $"{path} has {_pending.Reader.Count} to send, and sent without an answer: {List(_sent.Values)}.";

        public void Add(Pending pending) => _pending.Writer.TryWrite(pending);

        public async Task<ReceiveContext> GetMessageAsync(ListenerLink link)
        {
            using var wait = new CancellationTokenSource(TimeSpan.FromMilliseconds(20));
            Pending pending;
            try
            {
                pending = await _pending.Reader.ReadAsync(wait.Token);
            }
            catch (OperationCanceledException)
            {
                // The link asks again, unless the client doesn't want more.
                return null!;
            }

            var message = Message.Decode(new(pending.Encoded, 0, pending.Encoded.Length, pending.Encoded.Length));
            message.Header = new() { DeliveryCount = (uint)pending.Failures };
            message.MessageAnnotations = new()
            {
                [new Symbol("x-opt-sequence-number")] = Interlocked.Increment(ref _sequence),
                [new Symbol("x-opt-enqueued-time")] = DateTime.UtcNow,
                [new Symbol("x-opt-locked-until")] = DateTime.UtcNow.AddMinutes(30),
            };
            var context = new ReceiveContext(link, message) { UserToken = pending };
            _sent[context] = message.Properties.MessageId;
            return context;
        }

        public void DisposeMessage(ReceiveContext receiveContext, DispositionContext dispositionContext)
        {
            var pending = (Pending)receiveContext.UserToken;
            _sent.TryRemove(receiveContext, out _);
            // The link was gone before the message was sent, or before the client said anything about it: AMQPNetLite settles that itself, without a state.
            if (dispositionContext.DeliveryState is Released or null)
            {
                Add(pending);
                return;
            }

            var id = receiveContext.Message.Properties.MessageId;
            if (owner.RefuseSettlement(id) is { } error)
            {
                dispositionContext.Complete(error);
                return;
            }

            var settled = new Settled(path, id, "completed", null, null, pending.Failures + 1);
            switch (dispositionContext.DeliveryState)
            {
                case Rejected rejected:
                    settled = settled with { Outcome = "dead-lettered", Reason = Info(rejected, "DeadLetterReason"), Description = Info(rejected, "DeadLetterErrorDescription") };
                    break;
                case Modified modified:
                    settled = settled with { Outcome = "abandoned", Reason = modified.MessageAnnotations?.Values.OfType<string>().FirstOrDefault() };
                    break;
                case Accepted:
                    break;
                default:
                    throw new InvalidOperationException($"The client settled {id} with {dispositionContext.DeliveryState}.");
            }

            // Before the answer: a client that has it may be done, and a test looks at what was settled once its application has stopped.
            owner.AllSettled.Enqueue(settled);
            owner._settled.Writer.TryWrite(settled);
            owner.Settling?.Invoke(settled);
            dispositionContext.Complete();
            if (settled.Outcome == "abandoned") Add(pending with { Failures = pending.Failures + 1 });
        }

        private static string? Info(Rejected rejected, string name) => rejected.Error?.Info?[new Symbol(name)] as string;
    }

    // Service Bus names a delivery by the token of its lock, and the client settles nothing else.
    private sealed class LockTokens : IHandler
    {
        public bool CanHandle(EventId id) => id == EventId.SendDelivery;

        public void Handle(Event protocolEvent) => ( (IDelivery)protocolEvent.Context ).Tag = Guid.NewGuid().ToByteArray();
    }

    private sealed class TakeAnyToken : IRequestProcessor
    {
        public int Credit => 100;

        public void Process(RequestContext requestContext) =>
            requestContext.Complete(new() { ApplicationProperties = new() { ["status-code"] = 202, ["status-description"] = "Accepted" } });
    }

    private sealed class TokenLater() : SaslProfile("MSSBCBS")
    {
        protected override ITransport UpgradeTransport(ITransport transport) => transport;

        protected override DescribedList GetStartCommand(string hostname) => throw new NotSupportedException();

        protected override DescribedList OnCommand(DescribedList command) => new SaslOutcome { Code = SaslCode.Ok };
    }
}

/// <summary>A message as it came over the wire, with each property in the type AMQP has for it.</summary>
public sealed record Received(string Topic, string MessageId, string Subject, string ContentType, IReadOnlyDictionary<string, object> Properties, string Body);

/// <summary>What a receiver did with one delivery of a message.</summary>
public sealed record Settled(string Subscription, string MessageId, string Outcome, string? Reason, string? Description, int DeliveryCount);
