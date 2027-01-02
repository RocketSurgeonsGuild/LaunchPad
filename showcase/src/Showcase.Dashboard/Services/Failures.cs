using System.Text.Json;

using Grpc.Core;

using Refit;

using StrawberryShake;

using ProblemDetails = Showcase.Dashboard.LaunchSite.ProblemDetails;

namespace Showcase.Dashboard.Services;

/// <summary>
///     What a page shows when a service says no. Each service answers in its own transport's shape (a gRPC status, problem details, GraphQL
///     errors) and all three mean the same few things.
/// </summary>
internal static class Failures
{
    /// <summary>Whether <paramref name="exception" /> is a call that failed, and not a mistake of the dashboard's own.</summary>
    public static bool IsFailedCall(this Exception exception) =>
        exception is RpcException or ApiException or ApiRequestException or HttpRequestException or GraphQLClientException or TaskCanceledException;

    /// <summary>The message to show for a failed call.</summary>
    public static string ToMessage(this Exception exception) =>
        exception switch
        {
            RpcException { StatusCode: StatusCode.PermissionDenied } => "Your role doesn't allow that at the factory.",
            RpcException { StatusCode: StatusCode.Unauthenticated } => "The factory doesn't know who you are. Sign in again.",
            RpcException { StatusCode: StatusCode.Unavailable } => "The factory can't be reached.",
            // A call that never left: gRPC reports it as an internal error with the connection's exception.
            RpcException { Status.DebugException: HttpRequestException } => "The factory can't be reached.",
            RpcException rpc => rpc.Status.Detail is { Length: > 0 } detail ? detail : rpc.StatusCode.ToString(),
            ApiException { StatusCode: System.Net.HttpStatusCode.Forbidden } => "Your role doesn't allow that at the launch site.",
            ApiException { StatusCode: System.Net.HttpStatusCode.Unauthorized } => "The launch site doesn't know who you are. Sign in again.",
            ApiException api => Problem(api),
            GraphQLClientException graph => graph.Message,
            // Refit's own exception for a request that got no answer
            ApiRequestException or HttpRequestException or TaskCanceledException => "The service can't be reached.",
            _ => exception.Message,
        };

    /// <summary>The message of what a GraphQL operation answered, or <see langword="null" /> when it worked.</summary>
    public static string? ToMessage(this IOperationResult result)
    {
        if (result.Errors.Count == 0) return null;
        var error = result.Errors[0];
        return error.Code switch
        {
            "AUTH_NOT_AUTHORIZED" => "Your role doesn't allow that in the control room.",
            "AUTH_NOT_AUTHENTICATED" => "The control room doesn't know who you are. Sign in again.",
            _ => error.Message,
        };
    }

    // The launch site answers an error case as problem details, and a broken rule with the errors of each member.
    private static string Problem(ApiException api)
    {
        if (api.Content is { Length: > 0 } content)
        {
            try
            {
                if (api.StatusCode == System.Net.HttpStatusCode.UnprocessableEntity
                 && JsonSerializer.Deserialize(content, LaunchSiteJson.Default.UnprocessableEntityProblem) is { Errors.Count: > 0 } invalid)
                {
                    return string.Join(" ", invalid.Errors.SelectMany(static member => member.Value).Select(static error => error.Message));
                }

                if (JsonSerializer.Deserialize(content, LaunchSiteJson.Default.ProblemDetails) is { } problem) return problem.Detail ?? problem.Title ?? api.Message;
            }
            catch (JsonException)
            {
                // not problem details: the status says what there is to say
            }
        }

        return api.StatusCode == System.Net.HttpStatusCode.PreconditionFailed ? "Somebody else changed it first. Reload and try again." : api.ReasonPhrase ?? api.StatusCode.ToString();
    }
}
