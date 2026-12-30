using HotChocolate;

using Rocket.Surgery.LaunchPad.Foundation;

using Sample.Core.Operations;

namespace Sample.Graphql;

/// <summary>
///     Answers the error case of a union response in a hand-written field (<see cref="PagedQueries" />) as a generated field answers it: a
///     GraphQL error with the case's code (the table of LaunchPad's API generators), the case name in <c>extensions.case</c>, and a validation
///     case's failures in <c>extensions.errors</c>.
/// </summary>
public static class ProblemErrors
{
    /// <summary>The value case of a union response's <c>Value</c>; an error case is thrown as its GraphQL error.</summary>
    /// <typeparam name="T">The value case.</typeparam>
    /// <param name="value">The union's <c>Value</c>.</param>
    public static T ValueOrError<T>(this object? value) => value.TryGetValue<T>(out var result, out var problem) ? result : throw ToGraphQLException(problem);

    /// <summary>The GraphQL error of <paramref name="problem" />.</summary>
    /// <param name="problem">The error case.</param>
    public static GraphQLException ToGraphQLException(Problem problem)
    {
        ArgumentNullException.ThrowIfNull(problem);
        var error = ErrorBuilder.New().SetMessage(problem.Message()).SetCode(Code(problem)).SetExtension("case", problem.GetType().Name);
        var failures = problem switch
        {
            UnprocessableEntity { Errors.Count: > 0 } rejected => rejected.Errors,
            Invalid { Errors.Count: > 0 } invalid => invalid.Errors,
            _ => null,
        };
        if (failures is { }) error.SetExtension("errors", failures.ToDictionary(z => z.Key, object? (z) => z.Value.Select(Failure).ToArray(), StringComparer.Ordinal));
        return new(error.Build());
    }

    // Hot Chocolate writes dictionaries of objects.
    private static object Failure(ValidationError error) => new Dictionary<string, object?>(StringComparer.Ordinal)
    {
        ["code"] = error.Code,
        ["message"] = error.Message,
        ["arguments"] = error.Arguments.ToDictionary(z => z.Key, object? (z) => z.Value, StringComparer.Ordinal),
    };

    private static string Code(Problem problem) => problem switch
    {
        NotFound => "NOT_FOUND",
        Unauthorized => "UNAUTHENTICATED",
        Forbidden => "FORBIDDEN",
        Conflict => "CONFLICT",
        PreconditionFailed => "PRECONDITION_FAILED",
        UnprocessableEntity or Invalid => "BAD_USER_INPUT",
        _ => "INTERNAL_SERVER_ERROR",
    };
}
