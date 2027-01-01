// Which members [InheritFrom] and [Mutable] write. Their generators write these members, and the validator generator, which can't see
// what another generator writes, works out the same members for itself: one definition, so they agree on which members a type gets.
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.LaunchPad.Analyzers.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Members;

/// <summary>Which members <c>[InheritFrom]</c> copies from one type onto another.</summary>
internal static class InheritFromMembers
{
    public static bool IsInheritFrom(AttributeData attribute) =>
        attribute.AttributeClass is { Name: "InheritFromAttribute", ContainingNamespace: var ns, } && ns.ToDisplayString() == "Rocket.Surgery.LaunchPad.Foundation";

    /// <summary>The attributes of a type, one for each type it copies from: naming one again changes nothing.</summary>
    public static ImmutableArray<AttributeData> Attributes(INamedTypeSymbol target)
    {
        if (!target.MayHave("InheritFrom")) return [];
        var sources = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        return [.. target.GetAttributes().Where(attribute => IsInheritFrom(attribute) && ( Source(attribute) is not { } source || sources.Add(source) ))];
    }

    /// <summary>
    ///     The type the attribute copies from: its type argument, or the type its constructor is given. Null for one that has no members to copy,
    ///     and for a generic type without its type arguments.
    /// </summary>
    public static INamedTypeSymbol? Source(AttributeData attribute) =>
        Named(attribute) is INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Struct or TypeKind.Interface } source && !ContainingTypes.SelfAndAround(source).Any(static z => z.IsUnboundGenericType)
            ? source
            : null;

    /// <summary>What the attribute names, whatever it is.</summary>
    public static ITypeSymbol? Named(AttributeData attribute) => attribute switch
    {
        { AttributeClass.TypeArguments: [var argument], } => argument,
        { ConstructorArguments: [{ Kind: TypedConstantKind.Type, Value: ITypeSymbol argument, },], } => argument,
        _ => null,
    };

    /// <summary>The members left out: those the attribute's <c>Exclude</c> names, and those the source marks as not generated.</summary>
    public static ImmutableHashSet<string> Excluded(INamedTypeSymbol source, AttributeData attribute)
    {
        var builder = ImmutableHashSet.CreateBuilder<string>();
        if (attribute is { NamedArguments: [{ Key: "Exclude", Value: { Kind: TypedConstantKind.Array, IsNull: false, Values: var values, }, },], })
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
            if (attribute.AttributeClass?.Name is "ExcludeFromGenerationAttribute") return true;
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
    ///     are declared by its parameters, which are not copied. Neither are constructors and operators, nor what an interface or an abstract class
    ///     leaves to others to write, except a property, which gets a value of its own. A nested type isn't copied either, except an enum or a
    ///     delegate that only the source can name (<see cref="IsCopiedType" />).
    /// </summary>
    public static ImmutableArray<MemberDeclarationSyntax> Declarations(Compilation compilation, INamedTypeSymbol target, INamedTypeSymbol source, AttributeData attribute)
    {
        var excluded = Excluded(source, attribute);
        return
        [
            .. source
              .DeclaringSyntaxReferences.Select(static z => z.GetSyntax())
              .OfType<TypeDeclarationSyntax>()
              .SelectMany(static z => z.Members)
              .Where(
                   z => z switch
                   {
                       BaseFieldDeclarationSyntax field => field.Declaration.Variables.Any(variable => !excluded.Contains(variable.Identifier.ValueText)),
                       PropertyDeclarationSyntax property => !excluded.Contains(property.Identifier.ValueText) && !( property.Modifiers.Any(SyntaxKind.StaticKeyword) && property.Modifiers.Any(SyntaxKind.AbstractKeyword) ),
                       EventDeclarationSyntax @event => !excluded.Contains(@event.Identifier.ValueText),
                       MethodDeclarationSyntax method => !excluded.Contains(method.Identifier.ValueText) && ( method.Body is { } || method.ExpressionBody is { } || method.Modifiers.Any(SyntaxKind.PartialKeyword) || method.Modifiers.Any(SyntaxKind.ExternKeyword) ),
                       IndexerDeclarationSyntax indexer => indexer.ExpressionBody is { } || indexer.AccessorList?.Accessors.All(static accessor => accessor.Body is { } || accessor.ExpressionBody is { }) == true,
                       EnumDeclarationSyntax type => !excluded.Contains(type.Identifier.ValueText) && IsCopiedNestedType(type.Identifier.ValueText, 0),
                       DelegateDeclarationSyntax type => !excluded.Contains(type.Identifier.ValueText) && IsCopiedNestedType(type.Identifier.ValueText, type.Arity),
                       _ => false,
                   }
               ),
        ];

        bool IsCopiedNestedType(string name, int arity) => source.GetTypeMembers(name, arity).Any(z => IsCopiedType(compilation, target, source, z));
    }

    /// <summary>Whether a type is an enum or a delegate in the source that the target can't name there, so it gets one of its own.</summary>
    public static bool IsCopiedType(Compilation compilation, INamedTypeSymbol target, INamedTypeSymbol source, INamedTypeSymbol type) =>
        type.TypeKind is TypeKind.Enum or TypeKind.Delegate
     && SymbolEqualityComparer.Default.Equals(type.ContainingType?.OriginalDefinition, source.OriginalDefinition)
     && !compilation.IsSymbolAccessibleWithin(type, target);

    /// <summary>
    ///     The instance properties and fields one <c>[InheritFrom]</c> gives <paramref name="target" />: from the same assembly, those the
    ///     source's declarations write out; from another assembly, those that can be rebuilt from metadata. Nothing, where the target already
    ///     derives from the source.
    /// </summary>
    public static ImmutableArray<ISymbol> Copied(Compilation compilation, INamedTypeSymbol target, AttributeData attribute)
    {
        if (Source(attribute) is not { } source || compilation.HasImplicitConversion(target, source)) return [];
        var excluded = Excluded(source, attribute);
        if (IsFromOtherAssembly(target, source))
        {
            return
            [
                .. source
                  .GetMembers()
                  .Where(z => !excluded.Contains(z.Name) && ( z is IPropertySymbol property && IsCopiedFromMetadata(property) || z is IFieldSymbol field && IsCopiedFromMetadata(field) )),
            ];
        }

        var declarations = Declarations(compilation, target, source, attribute).Select(static z => (z.SyntaxTree, z.Span)).ToImmutableHashSet();
        return
        [
            .. source
              .GetMembers()
              .Where(
                   z => z is IPropertySymbol { IsStatic: false, IsIndexer: false } or IFieldSymbol { IsStatic: false, IsConst: false, AssociatedSymbol: null }
                     && !excluded.Contains(z.Name)
                     && z.DeclaringSyntaxReferences.Any(
                            reference => reference.GetSyntax().FirstAncestorOrSelf<MemberDeclarationSyntax>() is { } declaration && declarations.Contains(( declaration.SyntaxTree, declaration.Span ))
                        )
               ),
        ];
    }

    /// <summary>
    ///     The base class a type gets from the types it copies from, or null: it has one of its own, or none of them has one it can derive from.
    /// </summary>
    public static INamedTypeSymbol? AddedBase(Compilation compilation, INamedTypeSymbol target)
    {
        if (HasBase(target)) return null;
        foreach (var attribute in Attributes(target))
        {
            if (Source(attribute) is { TypeKind: TypeKind.Class } source
             && HasBase(source)
             && source.BaseType is { } @base
             && @base.IsRecord == target.IsRecord
             && !compilation.HasImplicitConversion(target, source)
             && compilation.IsSymbolAccessibleWithin(@base, target)
             && CanBeMadeWithoutArguments(compilation, target, @base))
            {
                return @base;
            }
        }

        return null;
    }

    private static bool HasBase(INamedTypeSymbol type) => type.BaseType is { SpecialType: not ( SpecialType.System_Object or SpecialType.System_ValueType ) };

    /// <summary>Whether <paramref name="target" /> can call one of the constructors of a type without arguments, and the compiler knows which.</summary>
    public static bool CanBeMadeWithoutArguments(Compilation compilation, INamedTypeSymbol target, INamedTypeSymbol type)
    {
        IMethodSymbol[] candidates =
        [
            .. type.InstanceConstructors.Where(z => z.Parameters.All(static parameter => parameter.IsOptional || parameter.IsParams) && compilation.IsSymbolAccessibleWithin(z, target, type)),
        ];
        var ofAnyNumber = candidates.Count(static z => z.Parameters.Any(static parameter => parameter.IsParams));
        if (candidates.Any(static z => z.Parameters.IsEmpty) || candidates.Length - ofAnyNumber == 1 || candidates.Length == 1) return true;
        if (candidates is [] || target.DeclaringSyntaxReferences is not [{ } reference, ..] || reference.GetSyntax() is not TypeDeclarationSyntax declaration) return false;

        // What makes one of several better than the others is the compiler's to know. An abstract class has a constructor it would take all the same.
        var position = declaration.OpenBraceToken.IsKind(SyntaxKind.None) ? declaration.Identifier.SpanStart : declaration.OpenBraceToken.SpanStart;
        var creation = SyntaxFactory.ParseExpression("new " + type.FullyQualified() + "()");
        var made = compilation.GetSemanticModel(declaration.SyntaxTree).GetSpeculativeSymbolInfo(position, creation, SpeculativeBindingOption.BindAsExpression);
        return made.Symbol is { } || made.CandidateReason is CandidateReason.NotCreatable;
    }

    /// <summary>
    ///     The properties and fields the <c>With</c> of one <c>[InheritFrom]</c> takes from the value it is given, properties first: what the source
    ///     has, its base classes and interfaces included, that <paramref name="target" /> can read there and set on itself. A value that can be null
    ///     isn't taken for a member that can't.
    /// </summary>
    public static ImmutableArray<ISymbol> Taken(Compilation compilation, INamedTypeSymbol target, AttributeData attribute)
    {
        if (Source(attribute) is not { } source) return [];
        var excluded = Excluded(source, attribute);
        var settable = Settable(compilation, target).ToDictionary(static z => z.Member.Name, static z => z.Member, StringComparer.Ordinal);
        return
        [
            .. Visible(compilation, target, source, source, [])
              .Where(z => IsData(z) && !excluded.Contains(z.Name) && CanRead(compilation, target, source, z))
              // What is copied is the same on both sides.
              .Where(z => settable.TryGetValue(z.Name, out var member) && ( SymbolEqualityComparer.Default.Equals(z, member) || Fits(compilation, z, member) ))
              .OrderBy(static z => z is IFieldSymbol),
        ];
    }

    /// <summary>Whether the value of a property or field can be assigned to the other one, without a warning about null either.</summary>
    public static bool Fits(Compilation compilation, ISymbol member, ISymbol to) =>
        compilation.HasImplicitConversion(TypeOf(member), TypeOf(to)) && KeepsNull(TypeRead(member), TypeSet(to));

    // [MaybeNull] string is string? to those who read it, and [AllowNull] string to those who set it.
    private static ITypeSymbol TypeRead(ISymbol member) => WithNull(TypeOf(member), AttributesOf(member), "MaybeNullAttribute", "NotNullAttribute");

    private static ITypeSymbol TypeSet(ISymbol member) => WithNull(TypeOf(member), AttributesOf(member), "AllowNullAttribute", "DisallowNullAttribute");

    /// <summary>The attributes of a property or field. In metadata, those that say what can be null are on the accessors of a property.</summary>
    public static ImmutableArray<AttributeData> AttributesOf(ISymbol member)
    {
        var attributes = member.GetAttributes();
        if (member is not IPropertySymbol property) return attributes;
        ImmutableArray<AttributeData> ofAccessors = [.. property.GetMethod?.GetReturnTypeAttributes() ?? [], .. property.SetMethod?.Parameters.LastOrDefault()?.GetAttributes() ?? []];
        return
        [
            .. attributes,
            .. ofAccessors.Where(
                z => z.AttributeClass is { Name: "MaybeNullAttribute" or "NotNullAttribute" or "AllowNullAttribute" or "DisallowNullAttribute" } type
                 && IsOfCompiler(z)
                 && attributes.All(other => !SymbolEqualityComparer.Default.Equals(other.AttributeClass, type))
            ),
        ];
    }

    // LaunchPad's validation has a [NotNull] too, which says nothing to the compiler.
    private static bool IsOfCompiler(AttributeData attribute) =>
        attribute.AttributeClass?.ContainingNamespace is { Name: "CodeAnalysis", ContainingNamespace: { Name: "Diagnostics", ContainingNamespace.Name: "System" } };

    private static ITypeSymbol WithNull(ITypeSymbol type, ImmutableArray<AttributeData> attributes, string canBeNull, string isNotNull) =>
        type.IsValueType ? type
        : attributes.Any(z => z.AttributeClass?.Name == canBeNull && IsOfCompiler(z)) ? type.WithNullableAnnotation(NullableAnnotation.Annotated)
        : attributes.Any(z => z.AttributeClass?.Name == isNotNull && IsOfCompiler(z)) ? type.WithNullableAnnotation(NullableAnnotation.NotAnnotated)
        : type;

    // Whether what is null in the one can be null in the other: neither the value, nor what is in it.
    private static bool KeepsNull(ITypeSymbol from, ITypeSymbol to)
    {
        if (!from.IsValueType && from.NullableAnnotation == NullableAnnotation.Annotated && to.NullableAnnotation == NullableAnnotation.NotAnnotated) return false;
        if (to is IArrayTypeSymbol toArray) return from is not IArrayTypeSymbol array || KeepsNull(array.ElementType, toArray.ElementType);
        if (to is not INamedTypeSymbol { IsGenericType: true } toType) return true;
        var fromType = SelfAndBases(from).Concat(from.AllInterfaces).FirstOrDefault(z => SymbolEqualityComparer.Default.Equals(z.OriginalDefinition, toType.OriginalDefinition));
        return fromType is null
            || toType.TypeParameters.Select(
                          (parameter, i) => (In: parameter.Variance != VarianceKind.Out, Out: parameter.Variance != VarianceKind.In, From: fromType.TypeArguments[i], To: toType.TypeArguments[i])
                      )
                     .All(static z => ( !z.Out || KeepsNull(z.From, z.To) ) && ( !z.In || KeepsNull(z.To, z.From) ));
    }

    private static IEnumerable<INamedTypeSymbol> SelfAndBases(ITypeSymbol type)
    {
        for (var current = type as INamedTypeSymbol; current is { }; current = current.BaseType) yield return current;
    }

    /// <summary>
    ///     The properties and fields a class keeps in the <c>With</c> of one <c>[InheritFrom]</c>, which makes a new one: all it can read and set but those
    ///     it takes from the value. What it copied from there and can't read there, such as the field behind a property, isn't kept either, as the
    ///     value's own property sets it.
    /// </summary>
    public static ImmutableArray<ISymbol> Kept(Compilation compilation, INamedTypeSymbol target, AttributeData attribute)
    {
        var fromValue = Taken(compilation, target, attribute).Concat(Copied(compilation, target, attribute)).Select(static z => z.Name).ToImmutableHashSet(StringComparer.Ordinal);
        return [.. Settable(compilation, target).Where(z => !fromValue.Contains(z.Member.Name) && CanRead(compilation, target, target, z.Member)).OrderBy(static z => z.Depth).ThenBy(static z => z.Member is IFieldSymbol).Select(static z => z.Member)];
    }

    // What the type can set on itself once it has its copies: its own members (0), the copied ones (1) and those of its base classes (2). A member
    // hides one of the same name further up, whatever it is.
    private static IEnumerable<(ISymbol Member, int Depth)> Settable(Compilation compilation, INamedTypeSymbol target)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var member in target.GetMembers())
        {
            if (seen.Add(member.Name) && IsSettable(member, false)) yield return (member, 0);
        }

        foreach (var attribute in Attributes(target))
        {
            foreach (var member in Copied(compilation, target, attribute))
            {
                if (seen.Add(member.Name) && IsSettable(member, true)) yield return (member, 1);
            }
        }

        // The other members that are copied, such as methods, can't be set but hide what the base classes have.
        foreach (var attribute in Attributes(target))
        {
            if (Source(attribute) is not { } source || IsFromOtherAssembly(target, source) || compilation.HasImplicitConversion(target, source)) continue;
            foreach (var declaration in Declarations(compilation, target, source, attribute)) seen.UnionWith(Names(declaration));
        }

        var @base = AddedBase(compilation, target) ?? target.BaseType;
        foreach (var member in @base is null ? [] : Visible(compilation, target, @base, target, seen))
        {
            if (IsSettable(member, false)) yield return (member, 2);
        }

        // The setter of a copy is the target's own, whoever can call that of the source.
        bool IsSettable(ISymbol member, bool isCopy) => IsData(member) && !IsForNobody(member) && member switch
        {
            IPropertySymbol { SetMethod: { } } when isCopy => true,
            IPropertySymbol property => Accessor(property, static z => z.SetMethod) is { } setter && compilation.IsSymbolAccessibleWithin(setter, target, target),
            IFieldSymbol field => !field.IsReadOnly,
            _ => false,
        };
    }

    /// <summary>Whether a property, field or event of this name hides something the target has from its base class.</summary>
    public static bool HidesBase(Compilation compilation, INamedTypeSymbol target, string name) =>
        ( AddedBase(compilation, target) ?? target.BaseType ) is { } @base
     && SelfAndBases(@base).SelectMany(z => z.GetMembers(name)).Any(z => compilation.IsSymbolAccessibleWithin(z, target, target));

    private static IEnumerable<string> Names(MemberDeclarationSyntax declaration) => declaration switch
    {
        BaseFieldDeclarationSyntax field => field.Declaration.Variables.Select(static z => z.Identifier.ValueText),
        PropertyDeclarationSyntax property => [property.Identifier.ValueText],
        EventDeclarationSyntax @event => [@event.Identifier.ValueText],
        MethodDeclarationSyntax method => [method.Identifier.ValueText],
        _ => [],
    };

    // The members of a type and of those it has members from that code in the target sees through an instance of another: a member hides one of the
    // same name further up, unless that code can't use it.
    private static IEnumerable<ISymbol> Visible(Compilation compilation, INamedTypeSymbol target, INamedTypeSymbol type, INamedTypeSymbol through, HashSet<string> seen) =>
        Hierarchy(type).Where(z => compilation.IsSymbolAccessibleWithin(z, target, through) && seen.Add(z.Name));

    // Whether code in the target can read the member of an instance of a type.
    private static bool CanRead(Compilation compilation, INamedTypeSymbol target, INamedTypeSymbol through, ISymbol member) =>
        !IsForNobody(member)
     && ( member is not IPropertySymbol property || Accessor(property, static z => z.GetMethod) is { } getter && compilation.IsSymbolAccessibleWithin(getter, target, through) );

    // An override that writes one accessor has the other of the property it overrides.
    private static IMethodSymbol? Accessor(IPropertySymbol property, Func<IPropertySymbol, IMethodSymbol?> accessor)
    {
        for (var current = property; current is { }; current = current.OverriddenProperty)
        {
            if (accessor(current) is { } method) return method;
        }

        return null;
    }

    /// <summary>Whether the compiler has an error that can't be turned off for whoever uses a member.</summary>
    /// <param name="member">The member.</param>
    public static bool IsForNobody(ISymbol member) => member.GetAttributes().Any(
        static attribute => attribute is { AttributeClass: { Name: "ObsoleteAttribute", ContainingNamespace.Name: "System" }, ConstructorArguments: [_, { Value: true }] }
    );

    // The members of a type and of those it has members from, its own first.
    private static IEnumerable<ISymbol> Hierarchy(INamedTypeSymbol type)
    {
        for (var current = type; current is { SpecialType: not ( SpecialType.System_Object or SpecialType.System_ValueType ) }; current = current.BaseType)
        {
            foreach (var member in current.GetMembers()) yield return member;
        }

        if (type.TypeKind != TypeKind.Interface) yield break;
        // One that extends another can hide its members.
        foreach (var member in type.AllInterfaces.OrderByDescending(static z => z.AllInterfaces.Length).SelectMany(static z => z.GetMembers())) yield return member;
    }

    // A property or a field that holds something of an instance and has a name to set it by.
    private static bool IsData(ISymbol member) =>
        member is IPropertySymbol { IsStatic: false, IsIndexer: false, RefKind: RefKind.None, CanBeReferencedByName: true }
            or IFieldSymbol { IsStatic: false, IsConst: false, IsFixedSizeBuffer: false, RefKind: RefKind.None, AssociatedSymbol: null, CanBeReferencedByName: true };

    private static ITypeSymbol TypeOf(ISymbol member) => member is IPropertySymbol property ? property.Type : ( (IFieldSymbol)member ).Type;

    /// <summary>
    ///     The properties with a setter a type has through its <c>[InheritFrom]</c> attributes and doesn't declare: those that are copied, or that it
    ///     has from the source as its base class.
    /// </summary>
    public static ImmutableArray<IPropertySymbol> SettableProperties(Compilation compilation, INamedTypeSymbol target)
    {
        var properties = ImmutableArray.CreateBuilder<IPropertySymbol>();
        foreach (var attribute in Attributes(target))
        {
            if (Source(attribute) is not { } source) continue;
            var excluded = Excluded(source, attribute);
            properties.AddRange(
                compilation.HasImplicitConversion(target, source)
                    // of another assembly's type, only what the type itself can read and write
                    ? source.SettableProperties().Where(z => !excluded.Contains(z.Name) && ( !IsFromOtherAssembly(target, source) || IsCopiedFromMetadata(z) ))
                    : Copied(compilation, target, attribute).OfType<IPropertySymbol>().Where(static z => z is { IsReadOnly: false, CanBeReferencedByName: true })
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
