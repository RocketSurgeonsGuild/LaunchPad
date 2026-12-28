using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Rocket.Surgery.LaunchPad.Analyzers.Events;

/// <summary>
///     Says whether the <c>IDesignTimeDbContextFactory</c> of a DbContext leaves the outbox out of its migrations: the factory makes the context
///     without the application's joints, so only the context itself can add the tables, with <c>modelBuilder.AddLaunchPadEvents()</c>.
/// </summary>
internal static class DesignTimeFactoryReader
{
    public const string Method = "AddLaunchPadEvents";
    private const string FactoryInterface = "Microsoft.EntityFrameworkCore.Design.IDesignTimeDbContextFactory`1";
    private const string DbContext = "Microsoft.EntityFrameworkCore.DbContext";
    private const string OnModelCreating = "OnModelCreating";
    private const string Extensions = EventNames.OutboxPackage + ".EventsModelBuilderExtensions";

    /// <summary>The DbContexts a class makes for Entity Framework Core's tools, which make the factory themselves.</summary>
    public static IEnumerable<INamedTypeSymbol> Contexts(INamedTypeSymbol type, Compilation compilation)
    {
        return  type is not { TypeKind: TypeKind.Class, IsAbstract: false, IsGenericType: false } || compilation.GetTypeByMetadataName(FactoryInterface) is not { } factory 
            ?   []  
            :  type.AllInterfaces.Where(i => SymbolEqualityComparer.Default.Equals(i.OriginalDefinition, factory)).Select(i => i.TypeArguments[0]).OfType<INamedTypeSymbol>();
    }

    /// <summary>Whether <paramref name="context" /> doesn't add the outbox to its model. What can't be seen in a referenced assembly counts as adding it.</summary>
    public static bool LeavesOutTheOutbox(INamedTypeSymbol context, Compilation compilation, CancellationToken cancellationToken)
    {
        for (var type = context; type is { } && type.ToDisplayString() != DbContext; type = type.BaseType)
        {
            // A base class's OnModelCreating counts only where this one doesn't replace it; one that calls it is followed below.
            if (type.GetMembers(OnModelCreating).OfType<IMethodSymbol>().FirstOrDefault(m => m.IsOverride) is { } method)
            {
                return !Adds(method, compilation, [with(SymbolEqualityComparer.Default)], cancellationToken);
            }
        }

        return true;
    }

    // Follows the methods OnModelCreating calls, since an application may have split it up.
    private static bool Adds(IMethodSymbol method, Compilation compilation, HashSet<ISymbol> seen, CancellationToken cancellationToken)
    {
        method = ( method.ReducedFrom ?? method ).OriginalDefinition;
        if (method.Name == Method && method.ContainingType?.ToDisplayString() == Extensions) return true;
        if (!seen.Add(method)) return false;
        if (!SymbolEqualityComparer.Default.Equals(method.ContainingAssembly, compilation.Assembly))
        {
            // Its body can't be read, but an assembly that calls the method references the package it is in.
            return method.ContainingAssembly.Modules.Any(m => m.ReferencedAssemblies.Any(r => r.Name == EventNames.OutboxPackage));
        }

        foreach (var reference in method.DeclaringSyntaxReferences)
        {
            var declaration = reference.GetSyntax(cancellationToken);
#pragma warning disable RS1030 // Only for a context that has a factory, which is one or two in an application.
            var model = compilation.GetSemanticModel(declaration.SyntaxTree);
#pragma warning restore RS1030
            foreach (var invocation in declaration.DescendantNodes().OfType<InvocationExpressionSyntax>())
            {
                if (model.GetSymbolInfo(invocation, cancellationToken).Symbol is IMethodSymbol called && Adds(called, compilation, seen, cancellationToken)) return true;
            }
        }

        return false;
    }
}
