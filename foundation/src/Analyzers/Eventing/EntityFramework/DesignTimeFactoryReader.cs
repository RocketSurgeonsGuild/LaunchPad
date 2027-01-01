using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.LaunchPad.Analyzers.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Eventing.EntityFramework;

/// <summary>
///     Reads an <c>IDesignTimeDbContextFactory</c>: the DbContexts it makes, whether it applies the application's joints, and what the joints would
///     add to such a DbContext.
/// </summary>
internal static class DesignTimeFactoryReader
{
    public const string AddLaunchPadEvents = "AddLaunchPadEvents";
    public const string AddLaunchPadInbox = "AddLaunchPadInbox";
    public const string OnModelCreating = "OnModelCreating";
    public const string CreateDbContext = "CreateDbContext";

    /// <summary>The options builder that applies the joints, a template Foundation writes into an application that uses Entity Framework Core.</summary>
    public const string JointBuilder = "JointDbContextOptionsBuilder";

    public const string JointBuilderNamespace = "Rocket.Surgery.LaunchPad.EntityFramework";
    public const string DbContext = "Microsoft.EntityFrameworkCore.DbContext";
    private const string FactoryInterface = "Microsoft.EntityFrameworkCore.Design.IDesignTimeDbContextFactory`1";
    private const string OutboxExtensions = EventNames.OutboxNamespace + ".OutboxModelBuilderExtensions";
    private const string InboxExtensions = EventNames.InboxNamespace + ".InboxModelBuilderExtensions";

    // The template with which Primitives configures every DbContext of an application, and the method a DbContext can call itself.
    private const string PrimitivesExtensions = "Rocket.Surgery.LaunchPad.Primitives.Generated.LaunchPadPrimitivesEntityFramework";
    private const string ConfigureDomainPrimitives = "ConfigureDomainPrimitives";
    private const string PrimitivesNamespace = "Rocket.Surgery.LaunchPad.Primitives";

    /// <summary>The DbContexts a class makes for Entity Framework Core's tools, which make the factory themselves.</summary>
    public static IEnumerable<INamedTypeSymbol> Contexts(INamedTypeSymbol type, Compilation compilation)
    {
        return type is not { TypeKind: TypeKind.Class, IsAbstract: false, IsGenericType: false } || compilation.GetTypeByMetadataName(FactoryInterface) is not { } factory
            ? []
            : type.AllInterfaces.Where(i => SymbolEqualityComparer.Default.Equals(i.OriginalDefinition, factory)).Select(i => i.TypeArguments[0]).OfType<INamedTypeSymbol>();
    }

    /// <summary>Whether the project is an application, whose factories can apply its joints.</summary>
    public static bool HasJointBuilder(Compilation compilation) =>
        compilation.Assembly.GetTypeByMetadataName($"{JointBuilderNamespace}.{JointBuilder}`1") is { };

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

    /// <summary>
    ///     What the application's joints add to a DbContext that it doesn't add itself, as a sentence names it: the outbox and inbox of an event host, the
    ///     mapping of its domain primitives, and what a joint of the project configures.
    /// </summary>
    public static IEnumerable<string> LeftOut(INamedTypeSymbol context, Compilation compilation, CancellationToken cancellationToken)
    {
        var missing = MissingTables(context, compilation, cancellationToken);
        foreach (var (host, tables) in Hosts(context, compilation, cancellationToken))
        {
            // Each of the two once, with the first host that has it.
            if (( tables & missing ) is not EventTables.None and var ofHost) yield return $"{Describe(ofHost)} of {host.Name}";
            missing &= ~tables;
        }

        if (compilation.Assembly.GetTypeByMetadataName(PrimitivesExtensions) is { }
         && Overrides(context, "ConfigureConventions", IsConfigureDomainPrimitives, null, compilation, cancellationToken) is not true
         && HasDomainPrimitives(context, cancellationToken))
        {
            yield return "the mapping of its domain primitives";
        }

        foreach (var joint in Registrations.Joints(compilation, cancellationToken))
        {
            if (Registrations.Calls(joint, compilation, cancellationToken).Any(c => Registrations.IsFor(c.Method, "ConfigureDbContext", context))) yield return $"what {joint.ContainingType.Name} configures";
        }
    }

    /// <summary>What the event hosts of the application, and of the libraries it references, keep in a DbContext that doesn't add it to its model.</summary>
    public static EventTables MissingTables(INamedTypeSymbol context, Compilation compilation, CancellationToken cancellationToken) =>
        LeftOut(context, Hosts(context, compilation, cancellationToken).Aggregate(EventTables.None, static (all, h) => all | h.Tables), compilation, cancellationToken);

    /// <summary>
    ///     The ones of <paramref name="tables" /> that <paramref name="context" /> doesn't add to its model. What can't be seen in a referenced
    ///     assembly counts as adding it.
    /// </summary>
    public static EventTables LeftOut(INamedTypeSymbol context, EventTables tables, Compilation compilation, CancellationToken cancellationToken)
    {
        if (tables.HasFlag(EventTables.Outbox) && Overrides(context, OnModelCreating, IsAddLaunchPadEvents, EventNames.OutboxPackage, compilation, cancellationToken) is true) tables &= ~EventTables.Outbox;
        if (tables.HasFlag(EventTables.Inbox) && Overrides(context, OnModelCreating, IsAddLaunchPadInbox, EventNames.InboxPackage, compilation, cancellationToken) is true) tables &= ~EventTables.Inbox;
        return tables;
    }

    /// <summary>What a DbContext has, as a sentence names it.</summary>
    public static string Describe(EventTables tables) =>
        tables is EventTables.Outbox ? "the outbox" : tables is EventTables.Inbox ? "the inbox" : "the outbox and the inbox";

    /// <summary>The calls that add them to a model, each of a method in its own package.</summary>
    public static string AddTables(EventTables tables) =>
        tables is EventTables.Outbox ? $"{AddLaunchPadEvents}()" : tables is EventTables.Inbox ? $"{AddLaunchPadInbox}()" : $"{AddLaunchPadEvents}().{AddLaunchPadInbox}()";

    private static IEnumerable<(INamedTypeSymbol Host, EventTables Tables)> Hosts(INamedTypeSymbol context, Compilation compilation, CancellationToken cancellationToken)
    {
        foreach (var type in AssemblyTypes.Of(compilation.Assembly, cancellationToken).Concat(ReferencedHosts(compilation, cancellationToken)))
        {
            if (EventHostReader.EventsContext(type, compilation, cancellationToken) is var (dbContext, tables) && SymbolEqualityComparer.Default.Equals(dbContext, context)) yield return (type, tables);
        }
    }

    private static IEnumerable<INamedTypeSymbol> ReferencedHosts(Compilation compilation, CancellationToken cancellationToken) =>
        compilation.SourceModule.ReferencedAssemblySymbols
                   .Where(static a => EventNames.StoreAssemblies.Any(a.References))
                   .SelectMany(a => AssemblyTypes.Of(a, cancellationToken));

    // Whether the override a DbContext has of a method reaches a call, or null when it has none.
    private static bool? Overrides(INamedTypeSymbol context, string name, Func<IMethodSymbol, bool> isTarget, string? assembly, Compilation compilation, CancellationToken cancellationToken)
    {
        for (var type = context; type is { } && type.ToDisplayString() != DbContext; type = type.BaseType)
        {
            // A base class's override counts only where this one doesn't replace it; one that calls it is followed below.
            if (type.GetMembers(name).OfType<IMethodSymbol>().FirstOrDefault(m => m.IsOverride) is { } method)
            {
                return Reaches(method, isTarget, assembly, compilation, [with(SymbolEqualityComparer.Default)], cancellationToken);
            }
        }

        return null;
    }

    // Whether an entity of the DbSets, or a type one of them reaches, has a member that is a domain primitive.
    private static bool HasDomainPrimitives(INamedTypeSymbol context, CancellationToken cancellationToken)
    {
        HashSet<ITypeSymbol> seen = [with(SymbolEqualityComparer.Default)];
        Queue<ITypeSymbol> types = new();
        for (var type = context; type is { } && type.ToDisplayString() != DbContext; type = type.BaseType)
        {
            foreach (var set in type.GetMembers().OfType<IPropertySymbol>().Select(p => p.Type).OfType<INamedTypeSymbol>().Where(t => t is { Name: "DbSet", TypeArguments.Length: 1 }))
            {
                types.Enqueue(set.TypeArguments[0]);
            }
        }

        while (types.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var type = types.Dequeue();
            if (!seen.Add(type)) continue;
            if (type is INamedTypeSymbol named && named.AllInterfaces.Any(i => i.Name == "IDomainPrimitive" && i.ContainingNamespace.ToDisplayString() == PrimitivesNamespace)) return true;
            // The elements of a collection, the value of a nullable one.
            foreach (var argument in ( type as INamedTypeSymbol )?.TypeArguments ?? []) types.Enqueue(argument);
            if (type is IArrayTypeSymbol array) types.Enqueue(array.ElementType);
            if (IsFramework(type)) continue;
            for (var declaring = type; declaring is { } && !IsFramework(declaring); declaring = declaring.BaseType)
            {
                foreach (var property in declaring.GetMembers().OfType<IPropertySymbol>().Where(p => p is { IsStatic: false, IsIndexer: false, DeclaredAccessibility: Accessibility.Public }))
                {
                    types.Enqueue(property.Type);
                }
            }
        }

        return false;
    }

    private static bool IsFramework(ITypeSymbol type) =>
        type.SpecialType != SpecialType.None || type.ContainingAssembly is not { Name: var name } || name.StartsWith("System.", StringComparison.Ordinal) || name.StartsWith("Microsoft.", StringComparison.Ordinal);

    private static bool IsJointBuilder(IMethodSymbol method) =>
        method is { MethodKind: MethodKind.Constructor, ContainingType: { Name: JointBuilder } type } && type.ContainingNamespace.ToDisplayString() == JointBuilderNamespace;

    private static bool IsAddLaunchPadEvents(IMethodSymbol method) => method.Name == AddLaunchPadEvents && method.ContainingType?.ToDisplayString() == OutboxExtensions;

    private static bool IsAddLaunchPadInbox(IMethodSymbol method) => method.Name == AddLaunchPadInbox && method.ContainingType?.ToDisplayString() == InboxExtensions;

    private static bool IsConfigureDomainPrimitives(IMethodSymbol method) => method.Name == ConfigureDomainPrimitives && method.ContainingType?.ToDisplayString() == PrimitivesExtensions;

    /// <summary>
    ///     Whether a method calls the one <paramref name="isTarget" /> knows. The methods it calls are followed, since an application may have split it up.
    /// </summary>
    /// <param name="method">The method to look in.</param>
    /// <param name="isTarget">Knows the method or constructor to look for.</param>
    /// <param name="assembly">The assembly the target is in: a method of another assembly that references it counts, as its body can't be read.</param>
    /// <param name="compilation">The compilation.</param>
    /// <param name="seen">The methods looked in so far.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    private static bool Reaches(IMethodSymbol method, Func<IMethodSymbol, bool> isTarget, string? assembly, Compilation compilation, HashSet<ISymbol> seen, CancellationToken cancellationToken)
    {
        method = ( method.ReducedFrom ?? method ).OriginalDefinition;
        if (isTarget(method)) return true;
        if (!seen.Add(method)) return false;
        if (!SymbolEqualityComparer.Default.Equals(method.ContainingAssembly, compilation.Assembly))
        {
            return assembly is { } && method.ContainingAssembly.References(assembly);
        }

        foreach (var reference in method.DeclaringSyntaxReferences)
        {
            var declaration = reference.GetSyntax(cancellationToken);
            var model = Registrations.Model(compilation, declaration);
            foreach (var call in declaration.DescendantNodes().Where(node => node is InvocationExpressionSyntax or BaseObjectCreationExpressionSyntax))
            {
                if (model.GetSymbolInfo(call, cancellationToken).Symbol is IMethodSymbol called && Reaches(called, isTarget, assembly, compilation, seen, cancellationToken)) return true;
            }
        }

        return false;
    }
}
