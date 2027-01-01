using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Authorization;
using Rocket.Surgery.LaunchPad.Analyzers.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Mediator;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;

/// <summary>
///     What a serializer can set in a type though a server in another project doesn't see it: the compiler shows other projects what is public or
///     protected, and a reference assembly has nothing else. So a type is read twice where it is declared, with all that is there and with what
///     others see, and the difference is what no server could fill or report.
/// </summary>
internal sealed class UnseenMembers
{
    private readonly IAssemblySymbol _assembly;

    // The types of the project that are a part of what a caller sends: its requests, their inputs, and all that is inside them.
    private readonly Lazy<HashSet<ISymbol>> _sent;

    // Whether anything the types of the project have is marked, which is no in most projects.
    private readonly Lazy<bool> _hasMarked;

    /// <summary>Reads the types of a project.</summary>
    /// <param name="assembly">The project.</param>
    public UnseenMembers(IAssemblySymbol assembly)
    {
        _assembly = assembly;
        _hasMarked = new(
            () => ServerFilled.IsUsedIn(assembly) && FillingReader.MarkedInside(new(Types().SelectMany(static t => FillingReader.SelfAndBases(t).SelectMany(FillingReader.Arguments).Prepend(t)))).Any()
        );
        _sent = new(
            () =>
            [
                .. FillingReader
                  .Inside(new(Types().Where(static t => FillingReader.IsRequestOrInput(t) && !AccessStatements.IsDelivered(t))))
                  .SelectMany(FillingReader.SelfAndBases)
                  .Select(static t => t.OriginalDefinition),
            ],
            LazyThreadSafetyMode.ExecutionAndPublication
        );
    }

    /// <summary>The members the server fills that can be set unseen, each with the member of the type that has it, which can be the same one.</summary>
    /// <param name="type">A type of the project.</param>
    public IEnumerable<(IPropertySymbol Marked, ISymbol Through)> Of(INamedTypeSymbol type)
    {
        if (!_hasMarked.Value) return [];
        // What a base class of the same project has, with all it inherits, is reported there.
        var known = new HashSet<ISymbol>(
            FillingReader.SelfAndBases(type).Skip(1).Where(IsOfProject).Take(1).SelectMany(t => All(t.OriginalDefinition)).Select(static m => m.Through.OriginalDefinition),
            SymbolEqualityComparer.Default
        );
        return All(type).Where(m => !known.Contains(m.Through.OriginalDefinition));
    }

    private IEnumerable<INamedTypeSymbol> Types() => AssemblyTypes.Of(_assembly, CancellationToken.None);

    private bool IsOfProject(INamedTypeSymbol type) => SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, _assembly);

    private IEnumerable<(IPropertySymbol Marked, ISymbol Through)> All(INamedTypeSymbol type) => Own(type).Concat(Inside(type));

    private static IEnumerable<(IPropertySymbol Marked, ISymbol Through)> Own(INamedTypeSymbol type)
    {
        var seen = new HashSet<ISymbol>(FillingReader.MarkedMembers(type, true).Select(static m => m.Symbol), SymbolEqualityComparer.Default);
        return FillingReader.MarkedMembers(type).Where(m => !seen.Contains(m.Symbol)).Select(static m => (m.Symbol, (ISymbol)m.Symbol));
    }

    private IEnumerable<(IPropertySymbol Marked, ISymbol Through)> Inside(INamedTypeSymbol type)
    {
        var isSent = _sent.Value.Contains(type);
        var seen = new HashSet<ISymbol>(FillingReader.Sent(type, true).Select(static m => m.Member), SymbolEqualityComparer.Default);
        foreach (var (member, sent) in FillingReader.Sent(type).Where(m => !seen.Contains(m.Member)))
        {
            // A type that has a request, as a view model does, isn't sent with it: a request is what a caller sends.
            foreach (var (marked, _) in FillingReader.MarkedInside(new([sent]), !isSent)) yield return (marked, member);
        }

        if (!isSent) yield break;

        // What a base class of another project has of its type arguments can't be seen here either. One that has the response, or the request itself, may
        // have it for that.
        var answered = new HashSet<ISymbol>(Requests.Of(type)?.Response is { } response ? Parts(response) : [], SymbolEqualityComparer.Default);
        foreach (var @base in FillingReader.SelfAndBases(type).Skip(1).TakeWhile(t => !IsOfProject(t) || FillingReader.Arguments(t).Any()).Where(t => !IsOfProject(t) && !FillingReader.IsOfFramework(t)))
        {
            foreach (var argument in FillingReader.Arguments(@base).Where(a => !answered.Contains(a) && !SymbolEqualityComparer.Default.Equals(a.OriginalDefinition, type)))
            {
                foreach (var (marked, _) in FillingReader.MarkedInside(new([argument]))) yield return (marked, type);
            }
        }
    }

    // A type, and the types it is made of.
    private static IEnumerable<ITypeSymbol> Parts(ITypeSymbol type) =>
        type switch
        {
            IArrayTypeSymbol array => Parts(array.ElementType).Prepend(type),
            INamedTypeSymbol named => FillingReader.Arguments(named).SelectMany(Parts).Prepend(type),
            _ => [type],
        };
}
