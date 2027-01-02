using System.Runtime.CompilerServices;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Sample.Core.Operations;

/// <summary>
///     For hand-written callers (the Blazor and Razor Pages UIs, the proto-first gRPC services) that read a union response themselves. Generated
///     operation hosts answer union responses on their own.
/// </summary>
[PublicAPI]
public static class UnionExtensions
{
    /// <summary>Splits a union response, or its <c>Value</c>, into its value case or its problem, so the caller answers the problem in its own way.</summary>
    /// <typeparam name="T">The value case.</typeparam>
    /// <param name="value">The union, or its <c>Value</c>.</param>
    /// <param name="result">The value case, when the response is one.</param>
    /// <param name="problem">The error case, when the response is one.</param>
    /// <returns><see langword="true" /> for the value case, <see langword="false" /> for an error case.</returns>
    /// <exception cref="InvalidOperationException">The value is neither <typeparamref name="T" /> nor an <see cref="IProblemDetailsData" />: the caller asked for the wrong case.</exception>
    public static bool TryGetValue<T>(this object? value, [MaybeNullWhen(false)] out T result, [NotNullWhen(false)] out IProblemDetailsData? problem)
    {
        // A union is boxed as itself, so its case is read here and the caller needs no Value.
        switch (value is IUnion union ? union.Value : value)
        {
            case IProblemDetailsData error:
                result = default;
                problem = error;
                return false;
            case T found:
                result = found;
                problem = null;
                return true;
            default:
                throw new InvalidOperationException($"Expected a {typeof(T).Name} or a problem, got {value?.GetType().Name ?? "null"}");
        }
    }

    /// <summary>The message to show for a problem: its detail, or else its title, or else the name of its case.</summary>
    /// <param name="problem">The problem.</param>
    public static string Message(this IProblemDetailsData problem) => problem.Detail ?? problem.Title ?? problem.GetType().Name;
}
