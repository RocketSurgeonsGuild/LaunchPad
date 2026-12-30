using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Analyzers.Events;

/// <summary>
///     The requests an application derives from <c>Received&lt;T&gt;</c>, of its own project and of the libraries it references: a handler is in
///     the assembly of its request, and either can be the application's.
/// </summary>
internal sealed class ReceivedRequests
{
    private readonly INamedTypeSymbol _host;
    private readonly Compilation _compilation;
    private readonly INamedTypeSymbol _received;
    private readonly ImmutableArray<(INamedTypeSymbol Request, ITypeSymbol Event)> _requests;

    private ReceivedRequests(INamedTypeSymbol host, INamedTypeSymbol received, Compilation compilation, ImmutableArray<(INamedTypeSymbol, ITypeSymbol)> requests)
    {
        _host = host;
        _received = received;
        _compilation = compilation;
        _requests = requests;
    }

    /// <summary>Finds them, or null when the package that has <c>Received&lt;T&gt;</c> isn't referenced.</summary>
    public static ReceivedRequests? Find(INamedTypeSymbol host, Compilation compilation, CancellationToken cancellationToken)
    {
        if (compilation.GetTypeByMetadataName(EventNames.Received) is not { } received) return null;
        var assemblies = compilation.SourceModule.ReferencedAssemblySymbols
                                    .Where(a => a.Modules.Any(m => m.ReferencedAssemblies.Any(r => r.Name == received.ContainingAssembly.Name)))
                                    .Prepend(compilation.Assembly);
        return new(
            host,
            received,
            compilation,
            [
                .. assemblies.SelectMany(a => EventHostReader.Types(a.GlobalNamespace, cancellationToken))
                             // An abstract one is a base class of the application's own.
                             .Where(t => t is { TypeKind: TypeKind.Class, IsAbstract: false })
                             .Select(t => (t, Event(t, received)!))
                             .Where(pair => pair.Item2 is { }),
            ]
        );
    }

    /// <summary>The one request of an event, or what is wrong.</summary>
    public INamedTypeSymbol? Single(INamedTypeSymbol type, out (DiagnosticDescriptor Descriptor, string Detail) problem)
    {
        problem = default;
        INamedTypeSymbol[] all = [.. _requests.Where(r => SymbolEqualityComparer.Default.Equals(r.Event, type)).Select(r => r.Request)];
        INamedTypeSymbol[] usable = [.. all.Where(r => NotUsable(r, type) is null)];
        if (usable is [var only]) return only;

        problem = (usable.Length, all) switch
        {
            (0, []) => (EventDiagnostics.ReceivedRequestNotFound, "no request is derived from Received<T> for it"),
            (0, [var first, ..]) => (EventDiagnostics.ReceivedRequestNotFound, $"{first.ToDisplayString()} can't be used: {NotUsable(first, type)}"),
            _ => (EventDiagnostics.ReceivedRequestNotUnique, string.Join(", ", usable.Select(r => r.ToDisplayString()).OrderBy(n => n, StringComparer.Ordinal))),
        };
        return null;
    }

    // Why the generated code can't make a request, or null when it can.
    private string? NotUsable(INamedTypeSymbol request, INamedTypeSymbol type)
    {
        for (var current = request; current is { }; current = current.ContainingType)
        {
            if (current.IsGenericType) return "it is generic";
        }

        if (request.IsFileLocal || !_compilation.IsSymbolAccessibleWithin(request, _host)) return "the event host can't reach it";
        if (request.InstanceConstructors.FirstOrDefault(
                c => _compilation.IsSymbolAccessibleWithin(c, _host)
                 && c.Parameters is [{ RefKind: RefKind.None or RefKind.In } first, .. var others]
                 && SymbolEqualityComparer.Default.Equals(first.Type, type)
                 && others.All(p => p.IsOptional || p.IsParams)
            ) is not { } constructor)
        {
            return "it has no constructor that takes the event alone";
        }

        var setsRequired = constructor.GetAttributes().Any(a => a.AttributeClass is { Name: "SetsRequiredMembersAttribute" });
        for (var current = request; current is { SpecialType: SpecialType.None }; current = current.BaseType)
        {
            // Received<T> has all of them itself, for the generated code to set.
            if (!SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, _received)
             && current.GetMembers().FirstOrDefault(m => m.Name is "Id" or "Source" or "Subscription" or "Time" or "DeliveryCount") is { } hiding)
            {
                return $"its {hiding.Name} hides the one LaunchPad sets";
            }

            if (!setsRequired && current.GetMembers().Any(m => m is IPropertySymbol { IsRequired: true } or IFieldSymbol { IsRequired: true })) return "it has required members, which only the application could set";
        }

        return null;
    }

    private static ITypeSymbol? Event(INamedTypeSymbol type, INamedTypeSymbol received)
    {
        for (var current = type.BaseType; current is { }; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, received)) return current.TypeArguments[0];
        }

        return null;
    }
}
