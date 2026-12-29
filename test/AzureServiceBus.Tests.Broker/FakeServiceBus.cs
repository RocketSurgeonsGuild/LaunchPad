using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;

using Amqp;
using Amqp.Framing;
using Amqp.Listener;
using Amqp.Sasl;
using Amqp.Types;

namespace AzureServiceBus.Tests.Broker;

/// <summary>
///     As much of a Service Bus namespace as a client that sends needs: an AMQP listener that takes the client's token whatever it is and keeps
///     every message as it came over the wire, and the HTTP endpoint that manages topics. It is not Service Bus, which the tests on the emulator
///     are for; it can fail in ways the emulator can't be told to.
/// </summary>
public sealed class FakeServiceBus : IDisposable
{
    private const string Scheme = "listener";

    private readonly ContainerHost _host;
    private readonly HttpListener _http;
    private readonly int _port;
    private readonly int _httpPort;

    public FakeServiceBus()
    {
        var connections = new Connections();
        _port = connections.Port;
        _host = new(new Address("127.0.0.1", _port, scheme: Scheme));
        _host.CustomTransports.Add(Scheme, connections);
        _host.Listeners[0].SASL.EnableAnonymousMechanism = true;
        // The Azure clients' name for "no SASL, a token over the connection instead".
        _host.Listeners[0].SASL.EnableMechanism("MSSBCBS", new TokenLater());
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

    /// <summary>The topics that were created.</summary>
    public ConcurrentQueue<string> Created { get; } = [];

    /// <summary>The topics there are, or null when there is every one.</summary>
    public HashSet<string>? Existing { get; set; }

    /// <summary>The largest message a link takes, 256 KB as in the standard tier.</summary>
    public ulong MaxMessageSize { get; set; } = 256 * 1024;

    /// <summary>What a transfer is answered with in place of being taken, by its size.</summary>
    public Func<int, Error?> Refuse { get; set; } = _ => null;

    /// <summary>Whether a transfer is never answered.</summary>
    public bool Hang { get; set; }

    /// <summary>Raised for every message that is taken.</summary>
    public event Action<Received>? Taken;

    public void Dispose()
    {
        _http.Close();
        _host.Close();
    }

    /// <summary>What a client connects to a port of this machine with.</summary>
    public static string ConnectionStringFor(int port) => $"Endpoint=sb://127.0.0.1:{port};SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=SAS_KEY_VALUE;UseDevelopmentEmulator=true;";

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

            var topic = context.Request.Url!.AbsolutePath.Trim('/');
            var exists = Created.Contains(topic);
            if (context.Request.HttpMethod == "PUT")
            {
                if (!exists) Created.Enqueue(topic);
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
                        $"""<entry xmlns="http://www.w3.org/2005/Atom"><title type="text">{topic}</title><content type="application/xml"><TopicDescription xmlns="http://schemas.microsoft.com/netservices/2010/10/servicebus/connect" /></content></entry>"""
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
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
        private volatile bool _closed;

        public Connections()
        {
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
                return new Transport(new(socket, ownsSocket: true));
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

    private sealed class Transport(NetworkStream stream) : IAsyncTransport
    {
        public void SetConnection(Connection connection) { }

        public void Send(ByteBuffer buffer) => stream.Write(buffer.Buffer, buffer.Offset, buffer.Length);

        public async Task SendAsync(IList<ByteBuffer> bufferList, int listSize)
        {
            foreach (var buffer in bufferList) await stream.WriteAsync(buffer.Buffer.AsMemory(buffer.Offset, buffer.Length));
        }

        public int Receive(byte[] buffer, int offset, int count) => stream.Read(buffer, offset, count);

        public async Task<int> ReceiveAsync(byte[] buffer, int offset, int count) => await stream.ReadAsync(buffer.AsMemory(offset, count));

        public void Close() => stream.Dispose();
    }

    private sealed class Topics(FakeServiceBus owner) : ILinkProcessor
    {
        public void Process(AttachContext attachContext)
        {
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
