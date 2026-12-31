using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Mediator;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;

/// <summary>
///     What a serializer can set in a type though a server in another project doesn't see it: the compiler shows other projects what is public or
///     protected, and a reference assembly has nothing else. So a type is read twice where it is declared, with all that is there and with what
///     others see, and the difference is what no server could fill or report.
/// </summary>
internal static class UnseenMembers
{
    /// <summary>The members the server fills that can be set unseen, each with the member of the type that has it, which can be the same one.</summary>
    /// <param name="type">A type of the project.</param>
    /// <param name="assembly">The project.</param>
    public static IEnumerable<(IPropertySymbol Marked, ISymbol Through)> Of(INamedTypeSymbol type, IAssemblySymbol assembly)
    {
        // What a base class of the same project has by itself is reported there.
        var inherited = type.BaseType is { } @base && SymbolEqualityComparer.Default.Equals(@base.ContainingAssembly, assembly) ? Of(@base.OriginalDefinition, assembly) : [];
        var known = new HashSet<ISymbol>(inherited.Select(static m => m.Through.OriginalDefinition), SymbolEqualityComparer.Default);
        return Own(type).Concat(Inside(type, assembly)).Where(m => !known.Contains(m.Through.OriginalDefinition));
    }

    private static IEnumerable<(IPropertySymbol Marked, ISymbol Through)> Own(INamedTypeSymbol type)
    {
        var seen = new HashSet<ISymbol>(FillingReader.MarkedMembers(type, true).Select(static m => m.Symbol), SymbolEqualityComparer.Default);
        return FillingReader.MarkedMembers(type).Where(m => !seen.Contains(m.Symbol)).Select(static m => (m.Symbol, (ISymbol)m.Symbol));
    }

    private static IEnumerable<(IPropertySymbol Marked, ISymbol Through)> Inside(INamedTypeSymbol type, IAssemblySymbol assembly)
    {
        var request = Requests.Of(type);
        var seen = new HashSet<ISymbol>(FillingReader.Sent(type, true).Select(static m => m.Member), SymbolEqualityComparer.Default);
        foreach (var (member, sent) in FillingReader.Sent(type).Where(m => !seen.Contains(m.Member)))
        {
            // A type that has a request, as a view model does, isn't sent with it: a request is what a caller sends.
            foreach (var (marked, _) in FillingReader.MarkedInside(new([sent]), request is null)) yield return (marked, member);
        }

        // What a base class of another project has of its type arguments can't be seen here either.
        foreach (var @base in FillingReader.SelfAndBases(type).Where(t => t.IsGenericType && !SymbolEqualityComparer.Default.Equals(t.ContainingAssembly, assembly)))
        {
            foreach (var argument in @base.TypeArguments.Where(a => !SymbolEqualityComparer.Default.Equals(a, request?.Response)))
            {
                foreach (var (marked, _) in FillingReader.MarkedInside(new([argument]), true)) yield return (marked, type);
            }
        }
    }
}
