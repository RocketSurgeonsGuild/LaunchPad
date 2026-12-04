using HotChocolate.Collections.Immutable;
using HotChocolate.Execution;
using HotChocolate.Execution.Configuration;

using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Validation;

namespace Rocket.Surgery.LaunchPad.HotChocolate.Validation;

/// <summary>
///     Sends the warnings and information the validators of a request gathered (<see cref="ValidationNotices" />) with its result, as the
///     <see cref="ExtensionName" /> extension: a list of the failures, each with its path, code, message, severity and placeholder values.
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
                // A resolver has a scope of its own: the notices reach it as the ones of the request being handled.
                var notices = ValidationNotices.Current ?? ValidationNotices.Begin();
                await next(context).ConfigureAwait(false);
                if (context.Result is not OperationResult result || notices.IsEmpty) return;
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
            var arguments = new Dictionary<string, object?>(StringComparer.Ordinal);
            foreach (var argument in notice.Arguments)
            {
                arguments[argument.Key] = ValidationJson.Format(argument.Value);
            }

            described.Add(
                new(StringComparer.Ordinal)
                {
                    ["path"] = notice.Path,
                    ["code"] = notice.Code,
                    ["message"] = notice.Message,
                    ["severity"] = notice.Severity.ToString(),
                    ["arguments"] = arguments,
                }
            );
        }

        return described;
    }
}
