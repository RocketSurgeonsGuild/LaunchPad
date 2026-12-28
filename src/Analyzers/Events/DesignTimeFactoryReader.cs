using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Rocket.Surgery.LaunchPad.Analyzers.Events;

/// <summary>
///     Says whether the <c>IDesignTimeDbContextFactory</c> of a DbContext leaves the outbox out of its migrations: unless the factory applies the
///     application's joints, with a <c>JointDbContextOptionsBuilder</c>, only the context itself can add the tables, with
///     <c>modelBuilder.AddLaunchPadEvents()</c>.
/// </summary>
internal static class DesignTimeFactoryReader
{
    public const string Method = "AddLaunchPadEvents";

    /// <summary>The options builder that applies the joints, a template Foundation writes into an application that uses Entity Framework Core.</summary>
    public const string JointBuilder = "JointDbContextOptionsBuilder";

    public const string JointBuilderNamespace = "Rocket.Surgery.LaunchPad.EntityFramework";
    private const string FactoryInterface = "Microsoft.EntityFrameworkCore.Design.IDesignTimeDbContextFactory`1";
    private const string DbContext = "Microsoft.EntityFrameworkCore.DbContext";
    private const string OnModelCreating = "OnModelCreating";
    private const string CreateDbContext = "CreateDbContext";
    private const string Extensions = EventNames.OutboxPackage + ".EventsModelBuilderExtensions";

    /// <summary>The DbContexts a class makes for Entity Framework Core's tools, which make the factory themselves.</summary>
    public static IEnumerable<INamedTypeSymbol> Contexts(INamedTypeSymbol type, Compilation compilation)
    {
        return type is not { TypeKind: TypeKind.Class, IsAbstract: false, IsGenericType: false } || compilation.GetTypeByMetadataName(FactoryInterface) is not { } factory
            ? []
            : type.AllInterfaces.Where(i => SymbolEqualityComparer.Default.Equals(i.OriginalDefinition, factory)).Select(i => i.TypeArguments[0]).OfType<INamedTypeSymbol>();
    }

    /// <summary>Whether a factory of the project makes the options with the application's joints, in <c>CreateDbContext</c> or what it calls.</summary>
    public static bool AppliesTheJoints(INamedTypeSymbol factory, Compilation compilation, CancellationToken cancellationToken)
    {
        HashSet<ISymbol> seen = [with(SymbolEqualityComparer.Default)];
        for (var type = factory; type is { }; type = type.BaseType)
        {
            if (type.GetMembers().OfType<IMethodSymbol>().Any(m => m.Name.EndsWith(CreateDbContext, StringComparison.Ordinal) && Reaches(m, IsJointBuilder, null, compilation, seen, cancellationToken))) return true;
        }

        return false;
    }

    private static bool IsJointBuilder(IMethodSymbol method) =>
        method is { MethodKind: MethodKind.Constructor, ContainingType: { Name: JointBuilder } type } && type.ContainingNamespace.ToDisplayString() == JointBuilderNamespace;

    /// <summary>Whether <paramref name="context" /> doesn't add the outbox to its model. What can't be seen in a referenced assembly counts as adding it.</summary>
    public static bool LeavesOutTheOutbox(INamedTypeSymbol context, Compilation compilation, CancellationToken cancellationToken)
    {
        for (var type = context; type is { } && type.ToDisplayString() != DbContext; type = type.BaseType)
        {
            // A base class's OnModelCreating counts only where this one doesn't replace it; one that calls it is followed below.
            if (type.GetMembers(OnModelCreating).OfType<IMethodSymbol>().FirstOrDefault(m => m.IsOverride) is { } method)
            {
                return !Reaches(method, IsAddLaunchPadEvents, EventNames.OutboxPackage, compilation, [with(SymbolEqualityComparer.Default)], cancellationToken);
            }
        }

        return true;
    }

    private static bool IsAddLaunchPadEvents(IMethodSymbol method) => method.Name == Method && method.ContainingType?.ToDisplayString() == Extensions;

    /// <summary>
    ///     Whether a method calls the one <paramref name="isTarget" /> knows. The methods it calls are followed, since an application may have split it up.
    /// </summary>
    /// <param name="method">The method to look in.</param>
    /// <param name="isTarget">Knows the method or constructor to look for.</param>
    /// <param name="package">The assembly the target is in: a method of another assembly that references it counts, as its body can't be read.</param>
    /// <param name="compilation">The compilation.</param>
    /// <param name="seen">The methods looked in so far.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    private static bool Reaches(IMethodSymbol method, Func<IMethodSymbol, bool> isTarget, string? package, Compilation compilation, HashSet<ISymbol> seen, CancellationToken cancellationToken)
    {
        method = ( method.ReducedFrom ?? method ).OriginalDefinition;
        if (isTarget(method)) return true;
        if (!seen.Add(method)) return false;
        if (!SymbolEqualityComparer.Default.Equals(method.ContainingAssembly, compilation.Assembly))
        {
            return package is { } && method.ContainingAssembly.Modules.Any(m => m.ReferencedAssemblies.Any(r => r.Name == package));
        }

        foreach (var reference in method.DeclaringSyntaxReferences)
        {
            var declaration = reference.GetSyntax(cancellationToken);
#pragma warning disable RS1030 // Only for a context that has a factory, which is one or two in an application.
            var model = compilation.GetSemanticModel(declaration.SyntaxTree);
#pragma warning restore RS1030
            foreach (var call in declaration.DescendantNodes().Where(node => node is InvocationExpressionSyntax or BaseObjectCreationExpressionSyntax))
            {
                if (model.GetSymbolInfo(call, cancellationToken).Symbol is IMethodSymbol called && Reaches(called, isTarget, package, compilation, seen, cancellationToken)) return true;
            }
        }

        return false;
    }
}
