// Which members [InheritFrom] and [Mutable] write. Their generators write these members, and the validator generator, which can't see
// what another generator writes, works out the same members for itself: one definition, so they agree on which members a type gets.
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Rocket.Surgery.LaunchPad.Analyzers;

/// <summary>Which members <c>[InheritFrom]</c> copies from one type onto another.</summary>
internal static class InheritFromMembers
{
    public static bool IsInheritFrom(AttributeData attribute) =>
        attribute.AttributeClass is { Name: "InheritFromAttribute", ContainingNamespace: var ns, } && ns.ToDisplayString() == "Rocket.Surgery.LaunchPad.Foundation";

    /// <summary>The type the attribute copies from: its type argument, or the type its constructor is given.</summary>
    public static INamedTypeSymbol? Source(AttributeData attribute) => attribute switch
    {
        { AttributeClass.TypeArguments: [INamedTypeSymbol argument,], } => argument,
        { ConstructorArguments: [{ Kind: TypedConstantKind.Type, Value: INamedTypeSymbol argument, },], } => argument,
        _ => null,
    };

    /// <summary>The members left out: those the attribute's <c>Exclude</c> names, and those the source marks as not generated.</summary>
    public static ImmutableHashSet<string> Excluded(INamedTypeSymbol source, AttributeData attribute)
    {
        var builder = ImmutableHashSet.CreateBuilder<string>();
        if (attribute is { NamedArguments: [{ Key: "Exclude", Value: { Kind: TypedConstantKind.Array, Values: { Length: > 0, } values, }, },], })
        {
            foreach (var value in values)
            {
                if (value.Value is string name) builder.Add(name);
            }
        }

        foreach (var member in source.GetMembers())
        {
            if (IsExcludedFromGeneration(member)) builder.Add(member.Name);
        }

        return builder.ToImmutable();
    }

    public static bool IsExcludedFromGeneration(ISymbol member)
    {
        foreach (var attribute in member.GetAttributes())
        {
            if (attribute.AttributeClass?.Name is "ExcludeFromGenerationAttribute" or "GenerationIgnoreAttribute") return true;
        }

        return false;
    }

    /// <summary>
    ///     A type declared in the compilation is copied from its syntax; a type from any other assembly is rebuilt from its symbols.
    ///     This is decided by assembly rather than by <see cref="ISymbol.DeclaringSyntaxReferences" />, so a project reference gives the same
    ///     output in the IDE (where it is a compilation reference with syntax) as in the build (where it is a metadata reference).
    /// </summary>
    public static bool IsFromOtherAssembly(INamedTypeSymbol target, INamedTypeSymbol source) =>
        !SymbolEqualityComparer.Default.Equals(target.ContainingAssembly, source.ContainingAssembly);

    /// <summary>
    ///     The property shape that can be rebuilt from metadata: a public instance auto property with a getter and a setter or init accessor.
    /// </summary>
    public static bool IsCopiedFromMetadata(IPropertySymbol property) =>
        property is
        {
            DeclaredAccessibility: Accessibility.Public, IsStatic: false, IsIndexer: false, CanBeReferencedByName: true, GetMethod: not null,
            SetMethod: not null,
        }
     && !IsCompilerGenerated(property);

    public static bool IsCopiedFromMetadata(IFieldSymbol field) =>
        field is
        {
            DeclaredAccessibility: Accessibility.Public, IsStatic: false, IsConst: false, IsReadOnly: false, CanBeReferencedByName: true,
            AssociatedSymbol: null,
        }
     && !IsCompilerGenerated(field);

    public static bool IsCompilerGenerated(ISymbol symbol)
    {
        if (symbol.IsImplicitlyDeclared) return true;
        foreach (var attribute in symbol.GetAttributes())
        {
            if (attribute.AttributeClass is { Name: "CompilerGeneratedAttribute", ContainingNamespace: var ns, }
             && ns.ToDisplayString() == "System.Runtime.CompilerServices")
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    ///     The members one <c>[InheritFrom]</c> copies from a type of the same assembly, as they are written there. A positional record's properties
    ///     are declared by its parameters, which are not copied, and neither are nested types.
    /// </summary>
    public static ImmutableArray<MemberDeclarationSyntax> Declarations(INamedTypeSymbol source, AttributeData attribute)
    {
        var excluded = Excluded(source, attribute);
        return
        [
            .. source
              .DeclaringSyntaxReferences.Select(static z => z.GetSyntax())
              .OfType<TypeDeclarationSyntax>()
              .SelectMany(static z => z.Members)
              .Where(z => z is not TypeDeclarationSyntax && ( z is not PropertyDeclarationSyntax property || !excluded.Contains(property.Identifier.ValueText) )),
        ];
    }

    /// <summary>
    ///     The instance properties and fields one <c>[InheritFrom]</c> gives <paramref name="target" />: from the same assembly, those the
    ///     source's declarations write out; from another assembly, those that can be rebuilt from metadata. Nothing, where the target already
    ///     derives from the source.
    /// </summary>
    public static ImmutableArray<ISymbol> Copied(Compilation compilation, INamedTypeSymbol target, AttributeData attribute)
    {
        if (Source(attribute) is not { } source || compilation.HasImplicitConversion(target, source)) return [];
        if (IsFromOtherAssembly(target, source))
        {
            var excluded = Excluded(source, attribute);
            return
            [
                .. source
                  .GetMembers()
                  .Where(z => !excluded.Contains(z.Name) && ( z is IPropertySymbol property && IsCopiedFromMetadata(property) || z is IFieldSymbol field && IsCopiedFromMetadata(field) )),
            ];
        }

        var declarations = Declarations(source, attribute).Select(static z => (z.SyntaxTree, z.Span)).ToImmutableHashSet();
        return
        [
            .. source
              .GetMembers()
              .Where(
                   z => z is IPropertySymbol { IsStatic: false, IsIndexer: false } or IFieldSymbol { IsStatic: false, IsConst: false, AssociatedSymbol: null }
                     && z.DeclaringSyntaxReferences.Any(
                            reference => reference.GetSyntax().FirstAncestorOrSelf<MemberDeclarationSyntax>() is { } declaration && declarations.Contains(( declaration.SyntaxTree, declaration.Span ))
                        )
               ),
        ];
    }

    /// <summary>
    ///     The properties with a setter a type has through its <c>[InheritFrom]</c> attributes and doesn't declare: those that are copied, or that it
    ///     has from the source as its base class.
    /// </summary>
    public static ImmutableArray<IPropertySymbol> Settable(Compilation compilation, INamedTypeSymbol target)
    {
        var properties = ImmutableArray.CreateBuilder<IPropertySymbol>();
        foreach (var attribute in target.GetAttributes().Where(IsInheritFrom))
        {
            if (Source(attribute) is not { } source) continue;
            var excluded = Excluded(source, attribute);
            properties.AddRange(
                compilation.HasImplicitConversion(target, source)
                    // of another assembly's type, only what the type itself can read and write
                    ? source.SettableProperties().Where(z => !excluded.Contains(z.Name) && ( !IsFromOtherAssembly(target, source) || IsCopiedFromMetadata(z) ))
                    : Copied(compilation, target, attribute).OfType<IPropertySymbol>().Where(static z => !z.IsReadOnly)
            );
        }

        return properties.ToImmutable();
    }

    /// <summary>The names of the members the <c>[InheritFrom]</c> attributes of a type leave out.</summary>
    public static IEnumerable<string> Excluded(INamedTypeSymbol target) =>
        target.GetAttributes().Where(IsInheritFrom).SelectMany(static attribute => Source(attribute) is { } source ? Excluded(source, attribute) : []);
}

/// <summary>Which properties the view model of a <c>[Mutable]</c> type has.</summary>
internal static class MutableMembers
{
    public static bool IsMutable(AttributeData attribute) =>
        attribute.AttributeClass is { Name: "MutableAttribute", ContainingNamespace: var ns, } && ns.ToDisplayString() == "Rocket.Surgery.LaunchPad.Foundation";

    /// <summary>The type the view model is of: the attribute's type argument, or the type its constructor is given.</summary>
    public static INamedTypeSymbol? Target(AttributeData attribute) => attribute switch
    {
        { AttributeClass.TypeArguments: [INamedTypeSymbol argument,], } => argument,
        { ConstructorArguments: [{ Kind: TypedConstantKind.Type, Value: INamedTypeSymbol argument, },], } => argument,
        _ => null,
    };

    /// <summary>The public instance properties of the type and its base types, the type's own first; a property a derived type hides is read once.</summary>
    private static List<IPropertySymbol> Properties(INamedTypeSymbol type, Compilation compilation)
    {
        var properties = new List<IPropertySymbol>();
        for (var current = type; current is { SpecialType: not SpecialType.System_Object and not SpecialType.System_ValueType, }; current = current.BaseType)
        {
            foreach (var member in current.GetMembers())
            {
                if (member is not IPropertySymbol { IsStatic: false, IsIndexer: false, DeclaredAccessibility: Accessibility.Public, GetMethod: { }, } property)
                {
                    continue;
                }

                if (!compilation.IsSymbolAccessibleWithin(property.GetMethod, compilation.Assembly)) continue;
                if (FindProperty(properties, property.Name) is { }) continue;
                properties.Add(property);
            }
        }

        return properties;
    }

    /// <summary>
    ///     The accessible constructor with the most parameters that each name a property: a positional record's primary constructor, say. A copy
    ///     constructor is left out.
    /// </summary>
    private static IMethodSymbol? Constructor(INamedTypeSymbol type, List<IPropertySymbol> properties, Compilation compilation)
    {
        IMethodSymbol? best = null;
        foreach (var constructor in type.InstanceConstructors)
        {
            if (!compilation.IsSymbolAccessibleWithin(constructor, compilation.Assembly)) continue;
            if (best is { } && constructor.Parameters.Length <= best.Parameters.Length) continue;
            var matches = true;
            foreach (var parameter in constructor.Parameters)
            {
                if (SymbolEqualityComparer.Default.Equals(parameter.Type, type) || FindProperty(properties, parameter.Name) is null)
                {
                    matches = false;
                    break;
                }
            }

            if (matches) best = constructor;
        }

        return best;
    }

    private static IPropertySymbol? FindProperty(List<IPropertySymbol> properties, string name)
    {
        foreach (var property in properties)
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase)) return property;
        }

        return null;
    }

    /// <summary>
    ///     The properties of the type the view model has: each one the type can be made with, through its constructor or a setter the compilation
    ///     can reach. Another one couldn't come back from the view model.
    /// </summary>
    public static MutableTarget Of(INamedTypeSymbol type, Compilation compilation)
    {
        var properties = Properties(type, compilation);
        ImmutableArray<IPropertySymbol> arguments =
            Constructor(type, properties, compilation) is { } constructor ? [.. constructor.Parameters.Select(parameter => FindProperty(properties, parameter.Name)!)] : [];
        return new(
            [
                .. properties
                  .Select(property => (Property: property, InConstructor: arguments.Any(argument => ReferenceEquals(argument, property))))
                  .Where(z => z.InConstructor || z.Property.SetMethod is { } setter && compilation.IsSymbolAccessibleWithin(setter, compilation.Assembly)),
            ],
            arguments
        );
    }
}

/// <summary>What a view model has of its type.</summary>
/// <param name="Properties">The properties, and whether the type's constructor takes each.</param>
/// <param name="ConstructorArguments">The property each parameter of the constructor sets, in its order.</param>
internal sealed record MutableTarget(ImmutableArray<(IPropertySymbol Property, bool InConstructor)> Properties, ImmutableArray<IPropertySymbol> ConstructorArguments);
