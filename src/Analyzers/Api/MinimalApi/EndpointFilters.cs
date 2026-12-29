using Microsoft.CodeAnalysis.Operations;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Api.MinimalApi;

/// <summary>
///     Whether a filter may answer in place of a handler. ASP.NET Core then asks for the metadata of what the filter returns, which the source
///     doesn't tell, and only an OpenAPI document still describes what the handler does.
/// </summary>
internal static class EndpointFilters
{
    /// <summary>Whether a method adds a filter: <c>AddEndpointFilter</c> or <c>AddEndpointFilterFactory</c>.</summary>
    public static bool Adds(string method) => method.StartsWith("AddEndpointFilter", StringComparison.Ordinal);

    /// <summary>Whether the endpoint a call maps may have a filter: its own, or one of a group it is in.</summary>
    /// <param name="call">The call that maps the endpoint.</param>
    /// <param name="hasSharedFilters">Whether the project adds a filter to a group or to an endpoint in a variable.</param>
    public static bool MayApplyTo(IInvocationOperation call, bool hasSharedFilters)
    {
        Microsoft.CodeAnalysis.IOperation current = call;
        while (current.Parent is { } parent && parent is IArgumentOperation or IConversionOperation or IInvocationOperation)
        {
            // An extension of the application's own may add one.
            if (parent is IInvocationOperation { TargetMethod: var method }
             && ( Adds(method.Name) || method.ContainingNamespace?.ToDisplayString().StartsWith("Microsoft.", StringComparison.Ordinal) != true ))
            {
                return true;
            }

            current = parent;
        }

        if (!hasSharedFilters) return false;
        var routes = call.Arguments.FirstOrDefault(a => a.Parameter?.Ordinal == 0)?.Value;
        while (routes is IConversionOperation conversion) routes = conversion.Operand;
        // The application itself takes no filters, so only a group or an endpoint that goes somewhere else can have a shared one.
        return routes?.Type is not { } type || !type.Is("Microsoft.AspNetCore.Builder.WebApplication") || current.Parent is not IExpressionStatementOperation;
    }
}
