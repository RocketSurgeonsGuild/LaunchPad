using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Generation;

namespace Rocket.Surgery.LaunchPad.Validation.Analyzers.Model;

/// <summary>
///     Reads where else the rules of a type come from: its base classes and interfaces, the types <c>[InheritFrom]</c> copies members
///     from, the type a <c>[Mutable]</c> view model is of, and, for each of them, the validators referenced assemblies wrote.
/// </summary>
internal static class LinkReader
{
    /// <summary>The links of a type this compilation declares.</summary>
    public static LinkModel Read(INamedTypeSymbol type, Compilation compilation)
    {
        var validators = ReferencedValidators.For(compilation);
        var isA = ImmutableArray.CreateBuilder<SourceLinkModel>();
        AddIsA(isA, type, validators);

        var inherits = ImmutableArray.CreateBuilder<InheritLinkModel>();
        MutableLinkModel? mutable = null;
        foreach (var attribute in type.GetAttributes())
        {
            if (InheritFromMembers.IsInheritFrom(attribute) && InheritFromMembers.Source(attribute) is { } source)
            {
                var copied = CopiedOf(InheritFromMembers.Copied(compilation, type, attribute));
                if (copied.Length == 0) continue;
                inherits.Add(
                    new(
                        validators.Link(source),
                        source.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
                        copied,
                        LocationModel.Create(attribute.ApplicationSyntaxReference?.GetSyntax().GetLocation())
                    )
                );
            }
            else if (mutable is null && MutableMembers.IsMutable(attribute) && MutableMembers.Target(attribute) is { } target)
            {
                var sources = ImmutableArray.CreateBuilder<SourceLinkModel>();
                AddIsA(sources, target, validators);
                var self = validators.Link(target);
                sources.Add(self);
                mutable = new(
                    Key(target),
                    self.Referenced.Length > 0,
                    TargetReader.IsKnownAsync(target, compilation),
                    sources.ToImmutable(),
                    CopiedOf(MutableMembers.ViewModelProperties(target, compilation))
                );
            }
        }

        return new(
            LocationModel.Create(type.Locations.FirstOrDefault()),
            isA.ToImmutable(),
            inherits.ToImmutable(),
            mutable,
            type.GetMembers().Where(static z => z is IPropertySymbol { IsStatic: false, IsIndexer: false } or IFieldSymbol { IsStatic: false, IsImplicitlyDeclared: false }).Select(Copied).ToEquatableArray()
        );
    }

    /// <summary>
    ///     The links of a type another assembly declares, which this one adds rules to: the validators that assembly, and the others
    ///     referenced, wrote for it, and its base classes and interfaces.
    /// </summary>
    public static LinkModel ReadForeign(INamedTypeSymbol type, Compilation compilation, Location? location)
    {
        var validators = ReferencedValidators.For(compilation);
        var isA = ImmutableArray.CreateBuilder<SourceLinkModel>();
        isA.Add(validators.Link(type));
        AddIsA(isA, type, validators);
        return new(LocationModel.Create(location), isA.ToImmutable(), EquatableArray<InheritLinkModel>.Empty, null, EquatableArray<CopiedMemberModel>.Empty);
    }

    /// <summary>What <c>Include</c> takes the rules of: the members the two types share by name and type.</summary>
    public static InheritLinkModel ReadInclude(INamedTypeSymbol target, INamedTypeSymbol other, Compilation compilation, Location? location)
    {
        var shared = new List<CopiedMemberModel>();
        var members = ValidationSymbols.Members(target).ToDictionary(static z => z.Name, StringComparer.Ordinal);
        foreach (var member in ValidationSymbols.Members(other))
        {
            if (members.TryGetValue(member.Name, out var mine)
             && SymbolEqualityComparer.Default.Equals(ValidationSymbols.TypeOf(mine), ValidationSymbols.TypeOf(member)))
            {
                shared.Add(Copied(mine));
            }
        }

        return new(
            ReferencedValidators.For(compilation).Link(other),
            other.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
            shared.ToEquatableArray(),
            LocationModel.Create(location)
        );
    }

    public static string Key(ITypeSymbol type) => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    private static EquatableArray<CopiedMemberModel> CopiedOf(ImmutableArray<ISymbol> members) => members.Select(Copied).ToEquatableArray();

    private static EquatableArray<CopiedMemberModel> CopiedOf(List<IPropertySymbol> members) => members.Select(Copied).ToEquatableArray();

    private static CopiedMemberModel Copied(ISymbol member) => new(member.Name, ValidationSymbols.TypeOf(member).ToDisplayString(ValidationSymbols.Annotated));

    // The base classes, the farthest first, then the interfaces by name: the order their rules run in.
    private static void AddIsA(ImmutableArray<SourceLinkModel>.Builder into, INamedTypeSymbol type, ReferencedValidators validators)
    {
        var bases = new List<INamedTypeSymbol>();
        for (var current = type.BaseType; current is { SpecialType: SpecialType.None, TypeKind: TypeKind.Class }; current = current.BaseType)
        {
            bases.Insert(0, current);
        }

        foreach (var @base in bases)
        {
            into.Add(validators.Link(@base));
        }

        foreach (var @interface in type.AllInterfaces.Where(static z => z.SpecialType == SpecialType.None).OrderBy(Key, StringComparer.Ordinal))
        {
            into.Add(validators.Link(@interface));
        }
    }
}

/// <summary>
///     The validators the referenced assemblies wrote, found by the type they validate: the one of the assembly that declares the type, by
///     its name, and those other assemblies contributed, by their <c>[assembly: ContributedValidator]</c>.
/// </summary>
internal sealed class ReferencedValidators
{
    private static readonly ConditionalWeakTable<Compilation, ReferencedValidators> Cache = new();

    public static ReferencedValidators For(Compilation compilation) => Cache.GetValue(compilation, static z => new(z));

    private readonly Compilation _compilation;
    private readonly HashSet<IAssemblySymbol> _validating = [with(SymbolEqualityComparer.Default)];
    private readonly Dictionary<ITypeSymbol, List<INamedTypeSymbol>> _contributed = [with(SymbolEqualityComparer.Default)];
    private readonly Dictionary<ITypeSymbol, SourceLinkModel> _links = [with(SymbolEqualityComparer.Default)];

    private ReferencedValidators(Compilation compilation)
    {
        _compilation = compilation;
        foreach (var assembly in compilation.SourceModule.ReferencedAssemblySymbols.OrderBy(static z => z.Name, StringComparer.Ordinal))
        {
            // Only an assembly that references the validation runtime can hold a validator.
            if (!ReferencesRuntime(assembly)) continue;
            _validating.Add(assembly);
            foreach (var attribute in assembly.GetAttributes())
            {
                if (!ValidationSymbols.Is(attribute.AttributeClass, ValidationSymbols.RuntimeNamespace, "ContributedValidatorAttribute")
                 || attribute.ConstructorArguments is not [{ Value: INamedTypeSymbol type }, { Value: INamedTypeSymbol validator }])
                {
                    continue;
                }

                if (!_contributed.TryGetValue(type, out var list)) _contributed.Add(type, list = []);
                list.Add(validator);
            }
        }
    }

    private static bool ReferencesRuntime(IAssemblySymbol assembly) =>
        assembly.Modules.Any(static module => module.ReferencedAssemblies.Any(static z => z.Name == ValidationSymbols.RuntimeNamespace));

    /// <summary>A type and the validators referenced assemblies wrote for it.</summary>
    public SourceLinkModel Link(INamedTypeSymbol type)
    {
        lock (_links)
        {
            if (_links.TryGetValue(type, out var existing)) return existing;
            var sources = new List<SourceModel>();
            if (_validating.Contains(type.ContainingAssembly) && !TargetReader.IsGeneric(type))
            {
                var @namespace = TargetReader.NamespaceOf(type);
                var name = ( @namespace.Length == 0 ? "" : @namespace + "." ) + TargetReader.ValidatorName(type);
                if (type.ContainingAssembly.GetTypeByMetadataName(name) is { } own && Read(type, own) is { } read) sources.Add(read);
            }

            if (_contributed.TryGetValue(type, out var contributed))
            {
                foreach (var validator in contributed)
                {
                    if (Read(type, validator) is { } read) sources.Add(read);
                }
            }

            var link = new SourceLinkModel(LinkReader.Key(type), sources.ToEquatableArray());
            _links.Add(type, link);
            return link;
        }
    }

    // The manifest: the validator's [GeneratedValidator], its ValidateDeclared, and the [GeneratedRule] of each rule method.
    private SourceModel? Read(INamedTypeSymbol target, INamedTypeSymbol validator)
    {
        if (!validator.GetAttributes().Any(static z => ValidationSymbols.Is(z.AttributeClass, ValidationSymbols.RuntimeNamespace, "GeneratedValidatorAttribute")))
        {
            return null;
        }

        if (!_compilation.IsSymbolAccessibleWithin(validator, _compilation.Assembly)) return null;

        var members = new List<SourceMemberModel>();
        IMethodSymbol? declared = null;
        foreach (var method in validator.GetMembers().OfType<IMethodSymbol>())
        {
            if (method.DeclaredAccessibility != Accessibility.Public) continue;
            if (method.Name is "ValidateDeclared" or "ValidateDeclaredAsync")
            {
                declared = method;
                continue;
            }

            foreach (var attribute in method.GetAttributes())
            {
                if (!ValidationSymbols.Is(attribute.AttributeClass, ValidationSymbols.RuntimeNamespace, "GeneratedRuleAttribute")
                 || attribute.ConstructorArguments is not [{ Value: string member }, { Kind: TypedConstantKind.Array, Values: var rules }])
                {
                    continue;
                }

                var readsValue = attribute.NamedArguments.FirstOrDefault(static z => z.Key == "ReadsValue").Value.Value is true;
                var reads = attribute.NamedArguments.FirstOrDefault(static z => z.Key == "Reads").Value is { Kind: TypedConstantKind.Array, IsNull: false, Values: var names }
                    ? names.Select(static z => z.Value as string ?? "").ToEquatableArray()
                    : EquatableArray<string>.Empty;
                var index = readsValue ? 1 : 0;
                members.Add(
                    new(
                        member,
                        method.Name,
                        member.Length > 0 && method.Parameters.Length > index ? method.Parameters[index].Type.ToDisplayString(ValidationSymbols.Annotated) : "",
                        method.IsStatic,
                        !method.ReturnsVoid,
                        readsValue,
                        reads,
                        rules.Select(static z => z.Value as string ?? "").ToEquatableArray()
                    )
                );
            }
        }

        return new(
            LinkReader.Key(target),
            validator.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            declared?.IsStatic ?? true,
            TargetReader.IsPublic(validator),
            declared is not null,
            declared is { ReturnsVoid: false },
            TargetReader.ImplementsSynchronous(validator),
            members.ToEquatableArray()
        );
    }
}
