using System.Buffers;

using Microsoft.AspNetCore.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Protocol;

namespace Rocket.Surgery.LaunchPad.Events.Producers.SignalR;

/// <summary>
///     The MessagePack protocol the application added, which is given the arguments of an event as MessagePack instead of having to serialize them.
///     Its serializer would need attributes on the events, or would generate code for them at run time. Every other message is the protocol's own.
/// </summary>
internal sealed class EventMessagePackProtocol(IHubProtocol protocol) : IHubProtocol
{
    /// <summary>The name of SignalR's MessagePack protocol on the wire.</summary>
    public const string ProtocolName = "messagepack";

    public string Name => protocol.Name;

    public int Version => protocol.Version;

    public TransferFormat TransferFormat => protocol.TransferFormat;

    public bool IsVersionSupported(int version) => protocol.IsVersionSupported(version);

    public bool TryParseMessage(ref ReadOnlySequence<byte> input, IInvocationBinder binder, [NotNullWhen(true)] out HubMessage? message) => protocol.TryParseMessage(ref input, binder, out message);

    public void WriteMessage(HubMessage message, IBufferWriter<byte> output) => protocol.WriteMessage(Convert(message), output);

    public ReadOnlyMemory<byte> GetMessageBytes(HubMessage message) => protocol.GetMessageBytes(Convert(message));

    // Only an event host sends these arguments, and it sends nothing else with them.
    private static HubMessage Convert(HubMessage message) =>
        message is InvocationMessage { Arguments: [EventArgument, ..] } invocation
            ? new InvocationMessage(invocation.InvocationId, invocation.Target, Array.ConvertAll(invocation.Arguments, ConvertArgument), invocation.StreamIds) { Headers = invocation.Headers }
            : message;

    private static object? ConvertArgument(object? argument) => argument is EventArgument json ? new RawResult(new(MessagePackJson.Write(json.Json))) : argument;
}

/// <summary>
///     Finds the application's protocols as before, with its MessagePack protocol as an <see cref="EventMessagePackProtocol" />. The protocol is
///     found when SignalR asks for it, so it doesn't matter whether the application adds it before or after its event hosts.
/// </summary>
internal sealed class EventHubProtocolResolver : IHubProtocolResolver
{
    private readonly IHubProtocolResolver _resolver;
    private readonly IHubProtocol? _original;
    private readonly EventMessagePackProtocol? _messagePack;

    public EventHubProtocolResolver(IHubProtocolResolver resolver)
    {
        _resolver = resolver;
        _original = resolver.GetProtocol(EventMessagePackProtocol.ProtocolName, null);
        _messagePack = _original is null ? null : new(_original);
        AllProtocols = [.. resolver.AllProtocols.Select(ForEvents)];
    }

    public IReadOnlyList<IHubProtocol> AllProtocols { get; }

    public IHubProtocol? GetProtocol(string protocolName, IReadOnlyList<string>? supportedProtocols) =>
        _resolver.GetProtocol(protocolName, supportedProtocols) is { } protocol ? ForEvents(protocol) : null;

    private IHubProtocol ForEvents(IHubProtocol protocol) => ReferenceEquals(protocol, _original) ? _messagePack! : protocol;
}
