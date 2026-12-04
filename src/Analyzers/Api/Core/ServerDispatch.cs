using Rocket.Surgery.LaunchPad.Analyzers.Api.Code;
using static Rocket.Surgery.LaunchPad.Analyzers.Api.Core.ApiSyntax;

namespace Rocket.Surgery.LaunchPad.Analyzers.Api.Core;

/// <summary>How a server reaches the mediator for one operation: the injected sender and the call.</summary>
internal static class ServerDispatch
{
    public const string SenderParameter = "__sender";

    /// <summary>The injected service's type, or null when the profile can't dispatch this operation (Keryx's sender dispatches every kind).</summary>
    public static string? ServiceType(ProfileModel profile, OperationModel operation) => profile.SenderType;

    /// <summary>
    ///     The un-awaited call that sends <paramref name="request" />: a ValueTask for unary and void operations, and for a stream either
    ///     the stream itself or (<c>Awaited</c>) an awaitable that produces it. Keryx's <c>Stream</c> returns the stream itself.
    /// </summary>
    public static (CodeExpression Call, bool Awaited) Send(ProfileModel profile, OperationModel operation, CodeExpression request, CodeExpression cancellationToken) =>
        (Invoke(Member(Id(SenderParameter), operation.Kind == RequestKind.Stream ? profile.StreamMethod : profile.SendMethod), request, cancellationToken), false);

    /// <summary>The stream a stream operation produces: the call itself, or the awaited call.</summary>
    public static CodeExpression Stream((CodeExpression Call, bool Awaited) send) => send.Awaited ? Await(send.Call) : send.Call;
}
