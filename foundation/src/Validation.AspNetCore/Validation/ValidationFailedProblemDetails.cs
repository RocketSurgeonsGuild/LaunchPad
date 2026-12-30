using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using Rocket.Surgery.LaunchPad.Validation;

namespace Rocket.Surgery.LaunchPad.AspNetCore.Validation;

/// <summary>
///     The problem details for a request LaunchPad's validators rejected: the errors grouped by the path of the member they are about,
///     and the warnings and information that came with them.
/// </summary>
[PublicAPI]
public sealed class ValidationFailedProblemDetails : ProblemDetails
{
    /// <summary>
    ///     Creates the problem details for the result of a <see cref="ValidationFailedException" />.
    /// </summary>
    /// <param name="exception">The exception.</param>
    /// <returns>The problem details.</returns>
    public static ValidationFailedProblemDetails From(ValidationFailedException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return From(exception.Result);
    }

    /// <summary>
    ///     Creates the problem details for a result.
    /// </summary>
    /// <param name="result">The result of a validation.</param>
    /// <returns>The problem details.</returns>
    public static ValidationFailedProblemDetails From(ValidationResult result) => new()
    {
        Status = StatusCodes.Status422UnprocessableEntity,
        Title = "One or more validation errors occurred.",
        Errors = result
                .Errors.GroupBy(static failure => failure.Path, StringComparer.Ordinal)
                .ToDictionary(static group => group.Key, static group => group.Select(ValidationFailureDetail.From).ToArray(), StringComparer.Ordinal),
        Notices = [.. result.Failures.Where(static failure => failure.Severity != ValidationSeverity.Error).Select(ValidationFailureDetail.From),],
    };

    /// <summary>
    ///     The errors, by the path of the member each is about (empty for the request as a whole).
    /// </summary>
    public IDictionary<string, ValidationFailureDetail[]> Errors { get; init; } = new Dictionary<string, ValidationFailureDetail[]>(StringComparer.Ordinal);

    /// <summary>
    ///     The warnings and the information: what the validators had to say that did not reject the request.
    /// </summary>
    public ValidationFailureDetail[] Notices { get; init; } = [];
}

/// <summary>
///     One rule a request did not meet.
/// </summary>
/// <param name="Path">The member the rule is about, from the request: <c>Stages[2].Thrust</c>.</param>
/// <param name="Code">The rule's code, which stays the same whatever the message says.</param>
/// <param name="Message">The message.</param>
/// <param name="Severity">How serious it is: <c>Error</c>, <c>Warning</c> or <c>Info</c>.</param>
/// <param name="Arguments">The values of the message's placeholders, as text, for a client that writes the message itself.</param>
[PublicAPI]
public sealed record ValidationFailureDetail(string Path, string Code, string Message, string Severity, IDictionary<string, string?> Arguments)
{
    /// <summary>
    ///     Creates the detail of a failure.
    /// </summary>
    /// <param name="failure">The failure.</param>
    /// <returns>The detail.</returns>
    public static ValidationFailureDetail From(ValidationFailure failure)
    {
        ArgumentNullException.ThrowIfNull(failure);
        var arguments = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var argument in failure.Arguments)
        {
            arguments[argument.Key] = ValidationJson.Format(argument.Value);
        }

        return new(failure.Path, failure.Code, failure.Message, failure.Severity.ToString(), arguments);
    }
}
