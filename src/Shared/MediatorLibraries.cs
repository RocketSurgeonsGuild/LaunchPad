// Compiled into Rocket.Surgery.LaunchPad.Analyzers, where the API generators' mediator profile and the JSON context manifest both read it,
// so both recognise the same mediator requests. Plain data: no Roslyn types.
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

/// <summary>The mediator LaunchPad supports, detected by the types it references.</summary>
internal sealed record MediatorLibrary(string Name, string[] DetectedBy, MediatorRequestInterface[] Requests);

/// <summary>The mediator LaunchPad dispatches through: Keryx.</summary>
internal static class MediatorLibraries
{
    // A request with no response is an IRequest, an interface of its own: Keryx has no unit type, and sending one answers a plain ValueTask.
    public static MediatorLibrary Keryx { get; } = new(
        "Keryx",
        ["Keryx.ISender"],
        [
            new("Keryx.IRequest`1", MediatorRequestShape.Unary, 0),
            new("Keryx.IRequest", MediatorRequestShape.Void, 0),
            new("Keryx.IStreamRequest`1", MediatorRequestShape.Stream, 0),
        ]
    );

    /// <summary>The sender the generated servers inject, and its methods.</summary>
    public const string SenderType = "Keryx.ISender";

    public const string SendMethod = "Send";
    public const string StreamMethod = "Stream";

    /// <summary>
    ///     The metadata name of the value case of a union response that answers with nothing (LaunchPad's own: Keryx has no unit type); it
    ///     makes the operation void and carries no JSON.
    /// </summary>
    public const string UnitType = "Rocket.Surgery.LaunchPad.Foundation.NoContent";

    public static IReadOnlyList<string> UnitTypes { get; } = [UnitType];
}
