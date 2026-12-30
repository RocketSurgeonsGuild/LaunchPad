using Grpc.Core;

using Rocket.Surgery.LaunchPad.Foundation;

using Sample.Core.Operations;

namespace Sample.Grpc.Services;

/// <summary>
///     Answers a union response in a proto-first gRPC service: its value case is returned, and its error case is answered with the gRPC status of
///     the case, the same status the generated gRPC servers answer it with.
/// </summary>
internal static class GrpcUnionExtensions
{
    /// <summary>The value case of a union response's <c>Value</c>; an error case ends the call with its gRPC status.</summary>
    /// <typeparam name="T">The value case.</typeparam>
    /// <param name="value">The union's <c>Value</c>.</param>
    public static T ValueOrStatus<T>(this object? value) =>
        value.TryGetValue<T>(out var result, out var problem) ? result : throw ToRpcException(problem);

    // A validation failure lists each failure in the detail, and carries one trailer per failure, keyed by the lower-cased property name.
    private static RpcException ToRpcException(Problem problem)
    {
        if (problem is not UnprocessableEntity { Errors.Count: > 0 } rejected) return new(new(StatusCodeOf(problem), problem.Message()));

        var trailers = new Metadata();
        var failures = new List<string>();
        foreach (var (property, errors) in rejected.Errors)
        {
            foreach (var error in errors)
            {
                trailers.Add(property.ToLowerInvariant(), error.Message);
                failures.Add($"Property {property} failed validation. {error.Message}");
            }
        }

        return new(new(StatusCode.InvalidArgument, string.Join(Environment.NewLine, failures)), trailers);
    }

    private static StatusCode StatusCodeOf(Problem problem) => problem switch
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
