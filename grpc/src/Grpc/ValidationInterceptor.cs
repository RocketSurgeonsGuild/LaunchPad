using Grpc.Core;
using Grpc.Core.Interceptors;

using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation;

namespace Rocket.Surgery.LaunchPad.Grpc;

/// <summary>
///     Answers a <see cref="ValidationFailedException" /> as the generated services answer the <see cref="UnprocessableEntity" /> case of a
///     union: an <see cref="StatusCode.InvalidArgument" /> <see cref="RpcException" /> whose detail lists the errors, with the name of the case
///     in the <c>case</c> trailer and the errors as JSON in the <see cref="FailuresTrailer" /> trailer (<see cref="ValidationErrors" />). The
///     warnings of a call (<see cref="ValidationNotices" />) are in the <see cref="NoticesTrailer" /> trailer, whether it succeeds or not.
/// </summary>
/// <remarks>
///     The trailers with failures are binary (their names end in <c>-bin</c>): a path such as <c>Stages[2].Thrust</c> is not a valid metadata
///     key, and a message need not be ASCII.
/// </remarks>
internal sealed class ValidationInterceptor(IOptions<ValidationLimits>? limits = null) : Interceptor
{
    /// <summary>The trailer of a rejected call: its errors, as UTF-8 JSON.</summary>
    public const string FailuresTrailer = "validation-failures-bin";

    /// <summary>The trailer of a call with warnings or information, as UTF-8 JSON.</summary>
    public const string NoticesTrailer = "validation-notices-bin";

    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request,
        ServerCallContext context,
        UnaryServerMethod<TRequest, TResponse> continuation
    )
    {
        var notices = ValidationNotices.Begin(limits?.Value);
        try
        {
            return await continuation(request, context).ConfigureAwait(false);
        }
        catch (ValidationFailedException exception)
        {
            notices.Add(exception.Result);
            throw ToRpcException(exception);
        }
        finally
        {
            AddNotices(context, notices);
        }
    }

    public override async Task ServerStreamingServerHandler<TRequest, TResponse>(
        TRequest request,
        IServerStreamWriter<TResponse> responseStream,
        ServerCallContext context,
        ServerStreamingServerMethod<TRequest, TResponse> continuation
    )
    {
        var notices = ValidationNotices.Begin(limits?.Value);
        try
        {
            await continuation(request, responseStream, context).ConfigureAwait(false);
        }
        catch (ValidationFailedException exception)
        {
            notices.Add(exception.Result);
            throw ToRpcException(exception);
        }
        finally
        {
            AddNotices(context, notices);
        }
    }

    internal static RpcException ToRpcException(ValidationFailedException exception)
    {
        var rejected = exception.Result.ToUnprocessableEntity();
        var trailers = new Metadata { { "case", nameof(UnprocessableEntity) } };
        if (ValidationErrors.ToUtf8Json(rejected.Errors) is { } failures) trailers.Add(FailuresTrailer, failures);
        return new(new(StatusCode.InvalidArgument, ValidationErrors.Describe(rejected.Detail, rejected.Errors) ?? ""), trailers);
    }

    private static void AddNotices(ServerCallContext context, ValidationNotices notices)
    {
        if (!notices.IsEmpty) context.ResponseTrailers.Add(NoticesTrailer, ValidationJson.ToUtf8Bytes(notices.ToList(), notices.Limits));
    }
}
