using HotChocolate.Execution;
using HotChocolate.Execution.Configuration;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Rocket.Surgery.LaunchPad.Validation;

namespace Rocket.Surgery.LaunchPad.HotChocolate;

/// <summary>
///     Sends the warnings and information the validators of a request gathered (<see cref="ValidationNotices" />) with its result, as the
///     <see cref="ExtensionName" /> extension: a list of the failures, each with its path, code, message, severity and placeholder values.
///     A batch of variables has the notices of all its sets in its first result. The parts of a deferred result and the events of a subscription
///     have none.
/// </summary>
[PublicAPI]
public static class ValidationNoticesMiddleware
{
    /// <summary>The extension of a result the notices are sent in.</summary>
    public const string ExtensionName = "validationNotices";

    private const string Key = "Rocket.Surgery.LaunchPad.ValidationNotices";

    /// <summary>
    ///     Adds the middleware around the execution of the operation.
    /// </summary>
    /// <param name="builder">The GraphQL builder.</param>
    /// <returns>The GraphQL builder.</returns>
    public static IRequestExecutorBuilder UseValidationNotices(this IRequestExecutorBuilder builder) =>
        builder.UseRequest(
            static next => async context =>
            {
                // A resolver has a scope of its own: the notices reach it as the ones of the request being handled. They are of this operation
                // alone, and not of the HTTP request around it, which for a WebSocket is that of every operation of the connection.
                var limits = context.RequestServices.GetService<IOptions<ValidationLimits>>()?.Value ?? new();
                var notices = ValidationNotices.Begin(limits);

                // One operation can send many requests, and the patterns of all of them share the time.
                using var scope = limits.Begin();
                await next(context).ConfigureAwait(false);

                // The sets of variables of a batch run side by side and share the notices, so all of them go with the first result.
                var result = context.Result is OperationResultBatch batch ? batch.Results.OfType<OperationResult>().FirstOrDefault() : context.Result as OperationResult;
                if (result is null || notices.IsEmpty) return;
                result.Extensions = ( result.Extensions ?? [] ).Add(ExtensionName, Describe(notices.ToList()));
            },
            Key,
            before: WellKnownRequestMiddleware.OperationExecutionMiddleware
        );

    private static List<Dictionary<string, object?>> Describe(IReadOnlyList<ValidationFailure> notices)
    {
        var described = new List<Dictionary<string, object?>>(notices.Count);
        foreach (var notice in notices)
        {
            described.Add(
                new(StringComparer.Ordinal)
                {
                    ["path"] = notice.Path,
                    ["code"] = notice.Code,
                    ["message"] = notice.Message,
                    ["severity"] = notice.Severity.ToString(),
                    ["arguments"] = notice.ToValidationError().Arguments.ToDictionary(static argument => argument.Key, static object? (argument) => argument.Value, StringComparer.Ordinal),
                }
            );
        }

        return described;
    }
}
