using Rocket.Surgery.LaunchPad.Analyzers.Core.Code;
using Rocket.Surgery.LaunchPad.Mediators;
using static Rocket.Surgery.LaunchPad.Analyzers.Core.ApiSyntax;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;

/// <summary>How a server reaches the mediator: Keryx's sender, which it takes from the services, and the call for one operation.</summary>
internal static class ServerDispatch
{
    public const string SenderParameter = "__sender";

    /// <summary>The sender's type, as generated code names it.</summary>
    public const string SenderType = "global::" + KeryxMediator.SenderType;

    /// <summary>
    ///     The call that sends <c>__request</c>, with the token named <paramref name="cancellationToken" />: a ValueTask for a request that is
    ///     answered once or not at all, and the stream itself for a stream.
    /// </summary>
    public static CodeExpression Send(OperationModel operation, string cancellationToken) =>
        Invoke(
            Member(Id(SenderParameter), operation.Kind == MediatorRequestShape.Stream ? KeryxMediator.StreamMethod : KeryxMediator.SendMethod),
            Id("__request"),
            Id(cancellationToken)
        );
}
