using System.Runtime.Serialization;
using Keryx;
using Rocket.Surgery.LaunchPad.Foundation;
namespace Api.Functional.Keryx.Contracts;

// A caller who is refused, for not being signed in or for not being allowed: as a case of the response, and thrown by each kind of request
// that can't answer with one. Each request names the status it is refused with. Served only by the Refusals* hosts.

public readonly union RefusalResult(RocketModel, Unauthorized, Forbidden);

public static class Refusal
{
    public const int Unauthorized = 401;
    public const int Forbidden = 403;
    public const string NotSignedIn = "who are you?";
    public const string NotAllowed = "not yours";

    public static Exception Exception(int status) => status == Forbidden ? new NotAuthorizedException(NotAllowed) : new NotAuthenticatedException(NotSignedIn);
}

public static partial class AnswerRefusal
{
    [DataContract] public readonly record struct Request([property: DataMember(Order = 1)] int Status) : IRequest<RefusalResult>;

    public sealed partial class Handler
    {
        private ValueTask<RefusalResult> Handle(Request request, CancellationToken cancellationToken) =>
            new(request.Status == Refusal.Forbidden ? new Forbidden(Refusal.NotAllowed) : new Unauthorized(Refusal.NotSignedIn));
    }
}

public static partial class ThrowRefusal
{
    [DataContract] public readonly record struct Request([property: DataMember(Order = 1)] int Status) : IRequest<RocketModel>;

    public sealed partial class Handler
    {
        private ValueTask<RocketModel> Handle(Request request, CancellationToken cancellationToken) => throw Refusal.Exception(request.Status);
    }
}

public static partial class ThrowRefusalWithoutResponse
{
    [DataContract] public readonly record struct Request([property: DataMember(Order = 1)] int Status) : IRequest;

    public sealed partial class Handler
    {
        private ValueTask Handle(Request request, CancellationToken cancellationToken) => throw Refusal.Exception(request.Status);
    }
}

public static partial class StreamRefusal
{
    [DataContract] public readonly record struct Request([property: DataMember(Order = 1)] int Status) : IStreamRequest<RocketModel>;

    public sealed partial class Handler
    {
        private async IAsyncEnumerable<RocketModel> Handle(Request request, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await Task.Yield();
            if (Refusal.Exception(request.Status) is { } refusal) throw refusal;
            yield break;
        }
    }
}
