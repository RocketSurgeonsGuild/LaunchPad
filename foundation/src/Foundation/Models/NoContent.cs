namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     The value case of a union response that answers with nothing: <c>union DeleteRocketResult(NoContent, NotFound)</c>. HTTP 204, gRPC
///     <c>Empty</c>, GraphQL <c>true</c>.
/// </summary>
/// <remarks>An operation that cannot fail needs no union: its request is an <c>IRequest</c>, which has no response.</remarks>
[PublicAPI]
public readonly record struct NoContent
{
    /// <summary>The value.</summary>
    public static NoContent Value => default;
}
