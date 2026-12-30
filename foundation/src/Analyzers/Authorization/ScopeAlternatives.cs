using System.Collections.Immutable;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Authorization;

/// <summary>
///     The access rules of a request as the scopes a client can ask for: a caller who has every scope of one alternative meets the rules that name
///     scopes. What a document publishes.
/// </summary>
/// <param name="Alternatives">Each a set of scopes that is enough. Empty where no rule names a scope that can be published.</param>
/// <param name="IsCut">There are more than <see cref="Most" />, and these are the first. Each of them is enough all the same.</param>
internal sealed record ScopeAlternatives(ImmutableArray<ImmutableArray<string>> Alternatives, bool IsCut)
{
    public const int Most = 16;

    /// <summary>
    ///     Combines the rules of a request, all of which have to pass. Each <c>[RequireScope]</c> adds its scopes to every alternative, and each
    ///     <c>[RequireAnyScope]</c> multiplies them.
    /// </summary>
    /// <remarks>
    ///     A <c>[RequireAnyScope]</c> with a name the generator can't read is left out: the caller may have that one, whom a gateway that goes by the
    ///     document would refuse. What a <c>[RequireScope]</c> names is needed, whatever else it asks.
    /// </remarks>
    public static ScopeAlternatives Of(IEnumerable<AccessRuleModel> rules)
    {
        var all = rules.ToImmutableArray();
        var some = all.Where(rule => rule is { Kind: AccessRuleKind.AnyScope, IsReadable: true, Names.IsEmpty: false }).ToImmutableArray();
        // Any one of a single scope is that scope.
        var needed = all.Where(rule => rule.Kind == AccessRuleKind.AllScopes).Concat(some.Where(rule => rule.Names.Length == 1)).SelectMany(rule => rule.Names).Distinct(StringComparer.Ordinal).ToImmutableArray();
        ImmutableArray<ImmutableArray<string>> alternatives = [needed];
        var isCut = false;
        // A rule with few scopes often meets one that has these and more, so it goes first and the number stays small.
        foreach (var rule in some.OrderBy(rule => rule.Names.Length))
        {
            // An alternative that has one of the scopes already meets the rule as it is.
            var multiplied = alternatives.SelectMany(scopes => scopes.Any(rule.Names.Contains) ? [scopes] : rule.Names.Select(scope => scopes.Add(scope))).ToImmutableArray();
            alternatives = [.. multiplied.Where((scopes, index) => !multiplied.Where((other, at) => at != index && IsEnough(other, scopes, at < index)).Any())];
            if (alternatives.Length <= Most) continue;

            // Cut here and not at the end, as a few rules more would make millions.
            isCut = true;
            alternatives = [.. alternatives.Take(Most)];
        }

        return new([.. alternatives.Where(scopes => !scopes.IsEmpty)], isCut);
    }

    // Whether an alternative asks for nothing the longer one doesn't. Of two that ask for the same, the first stays.
    private static bool IsEnough(ImmutableArray<string> shorter, ImmutableArray<string> longer, bool isFirst) =>
        ( shorter.Length < longer.Length || ( isFirst && shorter.Length == longer.Length ) ) && shorter.All(longer.Contains);
}
