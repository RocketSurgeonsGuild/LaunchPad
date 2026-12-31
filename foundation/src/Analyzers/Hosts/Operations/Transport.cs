using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;

/// <summary>
///     What a transport adds to the reading of its hosts (<see cref="HostReader" />), which is the same for all of them otherwise: which settings
///     decide its addresses, what it can't carry, and its models of an operation and a host, with what only it needs.
/// </summary>
/// <typeparam name="THost">The transport's model of a host.</typeparam>
/// <typeparam name="TOperation">The transport's model of an operation.</typeparam>
internal abstract class Transport<THost, TOperation>
    where THost : HostModel<TOperation>, IEquatable<THost>
    where TOperation : OperationModel, IEquatable<TOperation>
{
    /// <summary>Whether a host of a kind is the transport's.</summary>
    public abstract bool Serves(HostKind kind);

    /// <summary>
    ///     Whether what decides where a host is served can be read. Without that, with a diagnostic, the host serves nothing
    ///     (<see cref="AddressReader" />).
    /// </summary>
    public abstract bool CanReadAddress(HostContext host);

    /// <summary>The same for an operation, which is then left out.</summary>
    public abstract bool CanReadAddress(OperationContext operation);

    /// <summary>Where an operation is served, for a transport with routes and verbs; null for one that carries the request as one value.</summary>
    public virtual OperationAddress? Address(OperationContext operation, List<TypeMember> members) => null;

    /// <summary>Reports the types of an operation the transport can't carry as they are.</summary>
    public virtual void CheckTypes(OperationContext operation, INamedTypeSymbol wireType, ResponseTypes response) { }

    /// <summary>The transport's model of an operation, or null, with a diagnostic, for one it can't serve.</summary>
    public abstract TOperation? Operation(OperationRead read);

    /// <summary>Reports what is wrong between the operations of a host.</summary>
    public virtual void CheckOperations(HostContext host, List<(TOperation Operation, LocationInfo Location)> operations) { }

    /// <summary>The transport's model of a host.</summary>
    public abstract THost Host(HostContext host, HostModel shared, EquatableArray<TOperation> operations);

    /// <summary>The hosts of a project once all of them are read, for what an operation needs of another.</summary>
    public virtual HostReading<THost>[] Complete(HostReading<THost>[] readings) => readings;
}
