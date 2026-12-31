// Which members IPropertyTracking<T> writes. Its generator writes them, and the API generators, which can't see what another generator writes,
// work out the same members for themselves: one definition, so they agree on them.
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Analyzers.Members;

/// <summary>Which properties a type that implements <c>IPropertyTracking&lt;T&gt;</c> gets for the changes it tracks.</summary>
internal static class TrackedMembers
{
    /// <summary>
    ///     The properties of <paramref name="target" /> that <paramref name="type" /> gets an <c>Assigned&lt;T&gt;</c> for: those that can be changed
    ///     and that it doesn't have itself.
    /// </summary>
    public static ImmutableArray<IPropertySymbol> Of(Compilation compilation, INamedTypeSymbol type, INamedTypeSymbol target)
    {
        var excluded = InheritFromMembers.Excluded(target).ToImmutableHashSet(StringComparer.OrdinalIgnoreCase);
        var own = type
                 .MemberNames
                 .Concat(InheritFromMembers.SettableProperties(compilation, type).Select(static z => z.Name))
                 .Except(excluded)
                 .ToImmutableHashSet(StringComparer.OrdinalIgnoreCase);
        return
        [
            .. target
              .SettableProperties()
              .Concat(InheritFromMembers.SettableProperties(compilation, target))
              .Where(z => !own.Contains(z.Name))
               // only works for `set`able properties not init only
              .Where(z => target.IsRecord || z is { SetMethod.IsInitOnly: false, GetMethod.IsReadOnly: false, })
               // nor for one the type can't read or set
              .Where(z => CanCall(z.GetMethod) && CanCall(z.SetMethod)),
        ];

        bool CanCall(IMethodSymbol? accessor) => accessor is null || compilation.IsSymbolAccessibleWithin(accessor, type);
    }
}
