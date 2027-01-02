using System.Collections.ObjectModel;

using Grpc.Core;

using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation;

using Sample.Core.Operations;

namespace Sample.Grpc.Services;

/// <summary>
///     Answers a union response in a proto-first gRPC service: its value case is returned, and its error case is answered with the gRPC status of
///     the case and the trailers the generated gRPC servers answer it with.
/// </summary>
internal static class GrpcUnionExtensions
{
    /// <summary>The value case of a union response's <c>Value</c>; an error case ends the call with its gRPC status.</summary>
    /// <typeparam name="T">The value case.</typeparam>
    /// <param name="value">The union's <c>Value</c>.</param>
    public static T ValueOrStatus<T>(this object? value) =>
        value.TryGetValue<T>(out var result, out var problem) ? result : throw ToRpcException(problem);

    // As the generated services answer: the name of the case in a trailer, and the failures of a request in the trailer LaunchPad.Grpc's ValidationInterceptor uses too.
    private static RpcException ToRpcException(IProblemDetailsData problem)
    {
        var errors = problem switch
        {
            UnprocessableEntity rejected => rejected.Errors,
            Invalid invalid => invalid.Errors,
            _ => ReadOnlyDictionary<string, ValidationError[]>.Empty,
        };
        var trailers = new Metadata { { "case", problem.GetType().Name } };
        if (ValidationErrors.ToUtf8Json(errors) is { } failures) trailers.Add("validation-failures-bin", failures);
        return new(new(StatusCodeOf(problem), ValidationErrors.Describe(problem.Message(), errors) ?? ""), trailers);
    }

    private static StatusCode StatusCodeOf(IProblemDetailsData problem) => problem switch
    {
        NotFound => StatusCode.NotFound,
        Invalid or UnprocessableEntity => StatusCode.InvalidArgument,
        Unauthorized => StatusCode.Unauthenticated,
        Forbidden => StatusCode.PermissionDenied,
        Conflict => StatusCode.FailedPrecondition,
        PreconditionFailed => StatusCode.Aborted,
        _ => StatusCode.Unknown,
    };
}
