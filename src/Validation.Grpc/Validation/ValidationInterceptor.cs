using Grpc.Core;
using Grpc.Core.Interceptors;

using Rocket.Surgery.LaunchPad.Validation;

namespace Rocket.Surgery.LaunchPad.Grpc.Validation;

/// <summary>
///     Turns a <see cref="ValidationFailedException" /> into an <see cref="StatusCode.InvalidArgument" /> <see cref="RpcException" />: the
///     detail lists each error, and the <see cref="FailuresTrailer" /> trailer carries every failure as JSON, with its path, code, severity
///     and placeholder values. A call that succeeds sends the warnings its validations gathered (<see cref="ValidationNotices" />) in the
///     <see cref="NoticesTrailer" /> trailer, the same way.
/// </summary>
/// <remarks>
///     The trailers are binary (their names end in <c>-bin</c>): a path such as <c>Stages[2].Thrust</c> is not a valid metadata key, and a
///     message need not be ASCII. Their value is the UTF-8 JSON <see cref="ValidationJson" /> writes.
/// </remarks>
internal sealed class ValidationInterceptor : Interceptor
{
    /// <summary>The trailer of a rejected call: every failure, as UTF-8 JSON.</summary>
    public const string FailuresTrailer = "validation-failures-bin";

    /// <summary>The trailer of a successful call: its warnings and information, as UTF-8 JSON.</summary>
    public const string NoticesTrailer = "validation-notices-bin";

    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request,
        ServerCallContext context,
        UnaryServerMethod<TRequest, TResponse> continuation
    )
    {
        var notices = ValidationNotices.Current ?? ValidationNotices.Begin();
        try
        {
            var response = await continuation(request, context).ConfigureAwait(false);
            AddNotices(context, notices);
            return response;
        }
        catch (ValidationFailedException exception)
        {
            throw ToRpcException(exception);
        }
    }

    public override async Task ServerStreamingServerHandler<TRequest, TResponse>(
        TRequest request,
        IServerStreamWriter<TResponse> responseStream,
        ServerCallContext context,
        ServerStreamingServerMethod<TRequest, TResponse> continuation
    )
    {
        var notices = ValidationNotices.Current ?? ValidationNotices.Begin();
        try
        {
            await continuation(request, responseStream, context).ConfigureAwait(false);
            AddNotices(context, notices);
        }
        catch (ValidationFailedException exception)
        {
            throw ToRpcException(exception);
        }
    }

    internal static RpcException ToRpcException(ValidationFailedException exception)
    {
        var result = exception.Result;
        var trailers = new Metadata { { FailuresTrailer, ValidationJson.ToUtf8Bytes(result.Failures) }, };
        var detail = string.Join(
            Environment.NewLine,
            result.Errors.Select(static failure => failure.Path.Length == 0 ? failure.Message : $"{failure.Path}: {failure.Message}")
        );
        return new(new(StatusCode.InvalidArgument, detail), trailers);
    }

    private static void AddNotices(ServerCallContext context, ValidationNotices notices)
    {
        if (!notices.IsEmpty) context.ResponseTrailers.Add(NoticesTrailer, ValidationJson.ToUtf8Bytes(notices.ToList()));
    }
}
