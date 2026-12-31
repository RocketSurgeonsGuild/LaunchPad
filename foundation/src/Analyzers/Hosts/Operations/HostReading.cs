
namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;

/// <summary>
///     An operation host as it was read: the model its server is written from, and what only its diagnostics need, which is where things are.
/// </summary>
/// <remarks>
///     The two are apart because a line typed above a host moves every position below it. The server is written from <see cref="Host" />
///     alone, so it isn't written again then, while the diagnostics are reported from here, at their new place.
/// </remarks>
/// <param name="Host">The model, without a position.</param>
/// <param name="Diagnostics">What was wrong with the host or an operation when it was read.</param>
/// <param name="Location">Where the host is declared.</param>
/// <param name="OperationLocations">Where each of the host's operations is listed, in the order of the model's.</param>
internal sealed record HostReading<THost>(THost Host, EquatableArray<DiagnosticInfo> Diagnostics, LocationInfo Location, EquatableArray<LocationInfo> OperationLocations)
    where THost : HostModel, IEquatable<THost>
{
    /// <summary>The host's operations, each with the place it is listed at.</summary>
    /// <param name="operations">The operations of <see cref="Host" />.</param>
    public IEnumerable<(TOperation Operation, LocationInfo Location)> Locate<TOperation>(EquatableArray<TOperation> operations)
        where TOperation : IEquatable<TOperation> =>
        operations.Zip(OperationLocations, static (operation, location) => (operation, location));
}
