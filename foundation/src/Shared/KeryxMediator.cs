// Compiled into Rocket.Surgery.LaunchPad.Analyzers. The API generators, the JSON context manifest, validation, idempotency and authorization all
// read it, so they recognise the same requests. Plain data: no Roslyn types.
namespace Rocket.Surgery.LaunchPad.Mediators;

/// <summary>How a request interface answers: one response, none, or a stream of items.</summary>
internal enum MediatorRequestShape
{
    Unary = 1,
    Void = 2,
    Stream = 3,
}

/// <summary>
///     One kind of request the mediator declares: the metadata name of its marker interface, its shape and which type argument is the response.
/// </summary>
internal sealed record MediatorRequestInterface(string MetadataName, MediatorRequestShape Shape, int ResponseTypeArgumentIndex);

/// <summary>Keryx, the mediator LaunchPad dispatches through: its requests and its sender, by name (ADR-0012).</summary>
internal static class KeryxMediator
{
    /// <summary>The mediator's name, as diagnostics say it.</summary>
    public const string Name = "Keryx";

    /// <summary>The sender the generated servers inject. A project that has this type references Keryx.</summary>
    public const string SenderType = "Keryx.ISender";

    /// <summary>The sender's method for a request that is answered once or not at all, which returns a <c>ValueTask</c>.</summary>
    public const string SendMethod = "Send";

    /// <summary>The sender's method for a stream request, which returns the stream itself.</summary>
    public const string StreamMethod = "Stream";

    /// <summary>
    ///     The metadata name of the value case of a union response that answers with nothing (LaunchPad's own: Keryx has no unit type); it
    ///     makes the operation void and carries no JSON.
    /// </summary>
    public const string UnitType = "Rocket.Surgery.LaunchPad.Foundation.NoContent";

    /// <summary>
    ///     The interfaces of a request. One with no response is an <c>IRequest</c>, an interface of its own: sending it answers a plain
    ///     <c>ValueTask</c>.
    /// </summary>
    public static IReadOnlyList<MediatorRequestInterface> Requests { get; } =
    [
        new("Keryx.IRequest`1", MediatorRequestShape.Unary, 0),
        new("Keryx.IRequest", MediatorRequestShape.Void, 0),
        new("Keryx.IStreamRequest`1", MediatorRequestShape.Stream, 0),
    ];
}
