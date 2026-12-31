using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Mediator;
using Rocket.Surgery.LaunchPad.Analyzers.Members;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;

/// <summary>
///     Reads which members of a request the server fills whatever a caller sends, <c>[ApiIgnore]</c> and <c>[ApiService]</c>, and how. A transport
///     that reads a request as one value, a body, a message or an argument, gets everything of it that its serializer can set, so these members are
///     filled afterwards. One that can't be is reported, as is one of a type further inside the request, which nothing fills.
/// </summary>
internal static class FillingReader
{
    // What tells a serializer to set a member that it leaves alone otherwise.
    private static readonly ImmutableHashSet<string> SerializerAttributes = ["DataMemberAttribute", "ProtoMemberAttribute", "JsonIncludeAttribute", "JsonObjectCreationHandlingAttribute"];

    /// <summary>What the server fills in a type; null, without a diagnostic, where that is nothing. False where a member can't be filled.</summary>
    /// <param name="operation">The operation.</param>
    /// <param name="type">The request, or its input.</param>
    /// <param name="isRead">
    ///     Whether the type was read from the call or made from what was. The server makes it itself otherwise, and only the services another generator
    ///     writes a member for are missing.
    /// </param>
    /// <param name="filling">What is filled.</param>
    public static bool TryRead(OperationContext operation, INamedTypeSymbol type, bool isRead, out RequestFilling? filling)
    {
        filling = null;
        var compilation = operation.Host.Compilation;
        var supportsWith = type.IsRecord || type.IsValueType;
        var members = Members(compilation, type);
        var marked = isRead
            ? members.Where(m => IsMarked(m, type)).ToArray()
            : [.. members.Where(m => m.Mark is BindingSource.Service && TypeMember.Of(type).All(seen => seen.Name != m.Name))];
        // A change that is tracked for a member the server fills isn't the caller's to make either. It is left as if it wasn't made.
        string[] tracked = isRead ? [.. Tracked(compilation, type).Where(static m => m.Mark is { }).Select(static m => m.Name).Where(name => marked.All(m => m.Name != name)).Distinct()] : [];
        string[] blockers =
        [
            .. marked.Where(m => !CanSet(m)).Select(static m => m.Name),
            .. members.Where(m => tracked.Contains(m.Name) && !CanSet(m)).Select(static m => m.Name),
            .. isRead ? Hidden(type, members).Select(static m => m.Name) : [],
        ];
        if (marked.Length == 0 && tracked.Length == 0 && blockers.Length == 0) return true;

        // What a member is without the caller is read from a request of its own.
        string[] defaults = [.. marked.Where(static m => m.Mark is BindingSource.Ignored).Select(static m => m.Name), .. tracked];
        string[] filled = [.. marked.Select(static m => m.Name), .. tracked];
        var constructor = type.IsAbstract ? null : Constructor(compilation, type, members, filled);
        if (defaults.Length > 0 && constructor is null) blockers = [.. blockers, .. defaults];
        foreach (var blocker in blockers.Distinct()) operation.Report(ApiDiagnostics.RequestNotConstructible, type.ToDisplayString(), operation.Name, blocker);
        if (blockers.Length > 0) return false;

        filling = new(
            type.FullyQualified(),
            supportsWith,
            marked.Select(static m => new FilledMember(m.Name, m.Mark is BindingSource.Service ? NotNull(m.Member.Type) : null, m.Member.Type.NullableAnnotation == NullableAnnotation.Annotated))
                  .Concat(tracked.Select(static name => new FilledMember(name, null, false)))
                  .ToEquatableArray(),
            ( constructor?.Parameters ?? [] ).Select(p => new RequestArgument(IsFilled(p.Name) ? null : Named(members, p.Name)!.Name, ParameterDefault.Of(p))).ToEquatableArray(),
            ( SetsRequiredMembers(constructor) ? [] : Required(type, members).Select(m => new RequiredMember(m.Name, !IsFilled(m.Name) && m is IFieldSymbol or IPropertySymbol { GetMethod.DeclaredAccessibility: Accessibility.Public })) ).ToEquatableArray()
        );
        return true;

        bool CanSet(Marked member) => member.Member is { Symbol.GetMethod.DeclaredAccessibility: Accessibility.Public } own && ( own.CanAssign || supportsWith && own.CanInit );

        bool IsFilled(string name) => filled.Contains(name, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    ///     Whether everything that is marked in what a caller sends is a member of the request itself, the only one that is filled. A diagnostic
    ///     says which isn't.
    /// </summary>
    /// <param name="operation">The operation.</param>
    /// <param name="type">What the transport carries.</param>
    public static bool HasOnlyOwnMembers(OperationContext operation, INamedTypeSymbol type)
    {
        var compilation = operation.Host.Compilation;
        var succeeded = true;
        var pending = new Stack<ITypeSymbol>();

        // The request, and what can be sent in its place. Such a type has the members the request has, which are filled, and more.
        var own = new HashSet<ISymbol>(SelfAndBases(type), SymbolEqualityComparer.Default);
        var requests = new Stack<INamedTypeSymbol>([type]);
        var seen = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        while (requests.Count > 0)
        {
            var request = requests.Pop();
            if (!seen.Add(request)) continue;
            if (!SymbolEqualityComparer.Default.Equals(request, type)) Report(MarkedMembers(compilation, request).Where(m => !Overridden(m.Symbol).Any(o => own.Contains(o.ContainingType))));
            foreach (var next in Sent(compilation, request)) pending.Push(next);
            foreach (var derived in Derived(request)) requests.Push(derived);
        }

        // Definitions and the arguments of what is made of them, as a type can have a member of a larger type made of its own definition.
        var visited = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        while (pending.Count > 0)
        {
            var current = pending.Pop();
            if (current is IArrayTypeSymbol array) pending.Push(array.ElementType);
            if (current is not INamedTypeSymbol named) continue;
            foreach (var argument in named.TypeArguments.Where(static a => a.TypeKind != TypeKind.TypeParameter)) pending.Push(argument);
            var definition = named.OriginalDefinition;
            if (!visited.Add(definition) || IsOfFramework(definition)) continue;

            Report(MarkedMembers(compilation, definition));
            foreach (var next in Sent(compilation, definition).Concat(Derived(definition))) pending.Push(next);
        }

        return succeeded;

        void Report(IEnumerable<(IPropertySymbol Symbol, BindingSource Mark)> members)
        {
            foreach (var (symbol, mark) in members)
            {
                operation.Report(ApiDiagnostics.FilledMemberInsideRequest, operation.Name, symbol.ContainingType.ToDisplayString(), symbol.Name, mark == BindingSource.Service ? "ApiService" : "ApiIgnore");
                succeeded = false;
            }
        }
    }

    // A member of a type, and what fills it.
    private readonly record struct Marked(TypeMember Member, BindingSource? Mark)
    {
        public string Name => Member.Name;
    }

    // Whether the server has to fill a member: one that nobody can set is its own already.
    private static bool IsMarked(Marked member, INamedTypeSymbol type) => member.Mark is BindingSource.Service || member.Mark is { } && CanBeSent(member.Member.Symbol, type);

    // Every marked member of a type, however it is declared.
    private static IEnumerable<(IPropertySymbol Symbol, BindingSource Mark)> MarkedMembers(Compilation compilation, INamedTypeSymbol type)
    {
        var members = Members(compilation, type);
        return members
              .Where(m => IsMarked(m, type))
              .Concat(Tracked(compilation, type).Where(m => m.Mark is { } && members.All(z => z.Name != m.Name || z.Mark is null)))
              .Select(static m => (m.Member.Symbol, m.Mark!.Value))
              .Concat(Hidden(type, members).Select(static p => (p, MemberOrigin.Withheld(p)!.Value)));
    }

    // The public members of a type, with those [InheritFrom] gives it or a base class: another generator writes them, so this one doesn't see them in
    // the same project. In an assembly they are there, with the attributes of what they were copied from.
    private static List<Marked> Members(Compilation compilation, INamedTypeSymbol type)
    {
        var members = TypeMember.Of(type).Select(static m => new Marked(m, MemberOrigin.Withheld(m.Symbol))).ToList();
        foreach (var declaring in SelfAndBases(type))
        {
            foreach (var attribute in InheritFromMembers.Attributes(declaring))
            {
                foreach (var property in InheritFromMembers.Copied(compilation, declaring, attribute).OfType<IPropertySymbol>().Where(static p => p is { DeclaredAccessibility: Accessibility.Public, GetMethod: { } }))
                {
                    Add(new(TypeMember.Of(property, null), MemberOrigin.Withheld(property)));
                }
            }

            if (InheritFromMembers.AddedBase(compilation, declaring) is not { } @base) continue;
            foreach (var member in TypeMember.Of(@base)) Add(new(member with { Parameter = null, ConstructorIndex = -1 }, MemberOrigin.Withheld(member.Symbol)));
        }

        return members;

        void Add(Marked member)
        {
            if (members.All(m => m.Name != member.Name)) members.Add(member);
        }
    }

    private static Marked? Find(List<Marked> members, string name) => members.Where(m => m.Name == name).Select(static m => (Marked?)m).FirstOrDefault();

    // The members of the type whose changes a type or a base class of it tracks, for which it has an Assigned<T>: one its generator still has to write,
    // or, in an assembly that is referenced, one it wrote.
    private static IEnumerable<Marked> Tracked(Compilation compilation, INamedTypeSymbol type)
    {
        foreach (var declaring in SelfAndBases(type))
        {
            if (TrackingInterfaces.PropertyTrackingTarget(declaring) is not { } target) continue;
            var names = TrackedMembers.Of(compilation, declaring, target).Select(static m => m.Name)
                                      .Concat(declaring.GetMembers().OfType<IPropertySymbol>().Where(static p => p.Type is INamedTypeSymbol { Name: "Assigned", Arity: 1 }).Select(static p => p.Name))
                                      .ToImmutableHashSet(StringComparer.Ordinal);
            foreach (var member in Members(compilation, target).Where(m => names.Contains(m.Name))) yield return member;
        }
    }

    // The marked properties the server has no way to set, and that a serializer may set: one without a getter, one that isn't public, and one that a
    // member of a derived type hides.
    private static IEnumerable<IPropertySymbol> Hidden(INamedTypeSymbol type, List<Marked> members) =>
        SelfAndBases(type)
           .SelectMany(static t => t.GetMembers())
           .OfType<IPropertySymbol>()
           .Where(static p => !p.IsStatic && ( p.DeclaredAccessibility == Accessibility.Public || HasSerializerAttribute(p) ) && MemberOrigin.Withheld(p) is { })
           .Where(p => !members.Any(m => m.Mark is { } && Overridden(m.Member.Symbol).Contains(p, SymbolEqualityComparer.Default)));

    // The types of what a caller can set in a type.
    private static IEnumerable<ITypeSymbol> Sent(Compilation compilation, INamedTypeSymbol type)
    {
        var members = Members(compilation, type);
        return
        [
            .. members.Where(m => m.Mark is null && CanBeSent(m.Member.Symbol, type)).Select(static m => m.Member.Type),
            .. Tracked(compilation, type).Where(static m => m.Mark is null).Select(static m => m.Member.Type),
            .. SelfAndBases(type)
              .SelectMany(static t => t.GetMembers())
              .Where(static m => !m.IsStatic && ( m.DeclaredAccessibility == Accessibility.Public || HasSerializerAttribute(m) ))
              .Select(
                   m => m switch
                   {
                       IFieldSymbol field => field.Type,
                       IPropertySymbol { IsIndexer: false } property when MemberOrigin.Withheld(property) is null && members.All(z => !SymbolEqualityComparer.Default.Equals(z.Member.Symbol, property)) && CanBeSent(property, type) => property.Type,
                       _ => null,
                   }
               )
              .OfType<ITypeSymbol>(),
            // The items of a type that is a collection.
            .. type.AllInterfaces.Where(static i => i is { OriginalDefinition.SpecialType: SpecialType.System_Collections_Generic_IEnumerable_T } or { MetadataName: "IAsyncEnumerable`1" }).SelectMany(static i => i.TypeArguments),
            .. UnionResults.Cases(type) ?? [],
        ];
    }

    // The types an attribute of a serializer names as derived ones, such as [JsonDerivedType], and those of a closed class, which System.Text.Json
    // can find by itself.
    private static IEnumerable<INamedTypeSymbol> Derived(INamedTypeSymbol type)
    {
        var named = type
                   .GetAttributes()
                   .SelectMany(static a => a.ConstructorArguments)
                   .Where(static a => a.Kind == TypedConstantKind.Type)
                   .Select(static a => a.Value)
                   .OfType<INamedTypeSymbol>()
                   .Where(t => !IsType(t) && ( SelfAndBases(t.OriginalDefinition).Any(IsType) || t.OriginalDefinition.AllInterfaces.Any(IsType) ));
        return type.IsClosed ? named.Concat(AssemblyTypes.Of(type.ContainingAssembly, CancellationToken.None).Where(t => t.BaseType is { } @base && IsType(@base))) : named;

        bool IsType(INamedTypeSymbol other) => SymbolEqualityComparer.Default.Equals(other.OriginalDefinition, type.OriginalDefinition);
    }

    // Whether a serializer can put something into a member: through a setter or a constructor, or, as protobuf-net does, into the field behind it. A
    // property that is computed has none of these. The compiler doesn't show the private setter of a type in another assembly, which such a field
    // stands for as well.
    private static bool CanBeSent(IPropertySymbol member, INamedTypeSymbol type) =>
        Overridden(member).Any(static p => p.SetMethod is { } || HasSerializerAttribute(p) || IsAutomatic(p))
     || type.InstanceConstructors.Any(c => c.Parameters.Any(p => string.Equals(p.Name, member.Name, StringComparison.OrdinalIgnoreCase)));

    private static bool HasSerializerAttribute(ISymbol member) =>
        member.GetAttributes().Any(static a => a.AttributeClass is { } attribute && SerializerAttributes.Contains(attribute.Name));

    // In an assembly the compiler marks the accessor it wrote; in source there is the field it writes.
    private static bool IsAutomatic(IPropertySymbol member) =>
        member.GetMethod?.GetAttributes().Any(static a => a.AttributeClass is { Name: "CompilerGeneratedAttribute" }) == true
     || member.ContainingType.GetMembers().OfType<IFieldSymbol>().Any(f => SymbolEqualityComparer.Default.Equals(f.AssociatedSymbol, member));

    // A property and those it overrides.
    private static IEnumerable<IPropertySymbol> Overridden(IPropertySymbol member)
    {
        for (var current = member; current is { }; current = current.OverriddenProperty) yield return current;
    }

    // The public constructor that sets the most members and takes what they hold.
    private static IMethodSymbol? Constructor(Compilation compilation, INamedTypeSymbol type, List<Marked> members, string[] filled) =>
        type.InstanceConstructors
            .Where(static c => c.DeclaredAccessibility == Accessibility.Public)
            .Where(
                 c => c.Parameters.All(
                     p => p.RefKind is RefKind.None or RefKind.In
                      && Named(members, p.Name) is { } member
                      && ( filled.Contains(p.Name, StringComparer.OrdinalIgnoreCase) || compilation.HasImplicitConversion(member.Type, p.Type) )
                 )
             )
            .OrderByDescending(static c => c.Parameters.Length)
            .FirstOrDefault();

    // A member of exactly this name, or else of one that differs in case only.
    private static TypeMember? Named(List<Marked> members, string parameter) =>
        ( Find(members, parameter) ?? members.Where(m => string.Equals(m.Name, parameter, StringComparison.OrdinalIgnoreCase)).Select(static m => (Marked?)m).FirstOrDefault() )?.Member;

    private static IEnumerable<ISymbol> Required(INamedTypeSymbol type, List<Marked> members) =>
        members
           .Select(static m => (ISymbol)m.Member.Symbol)
           .Concat(SelfAndBases(type).SelectMany(static t => t.GetMembers()).Where(static m => m is IFieldSymbol or IPropertySymbol { GetMethod: null }))
           .Where(static m => m is IPropertySymbol { IsRequired: true } or IFieldSymbol { IsRequired: true });

    private static bool SetsRequiredMembers(IMethodSymbol? constructor) =>
        constructor?.GetAttributes().Any(static a => a.AttributeClass?.ToDisplayString() == "System.Diagnostics.CodeAnalysis.SetsRequiredMembersAttribute") == true;

    private static IEnumerable<INamedTypeSymbol> SelfAndBases(INamedTypeSymbol type)
    {
        for (var current = type; current is { SpecialType: not SpecialType.System_Object }; current = current.BaseType) yield return current;
    }

    private static bool IsOfFramework(INamedTypeSymbol type)
    {
        var outermost = type.ContainingNamespace;
        while (outermost is { ContainingNamespace: { IsGlobalNamespace: false } containing }) outermost = containing;
        return outermost is { Name: "System" };
    }

    private static string NotNull(ITypeSymbol type) => type.WithNullableAnnotation(NullableAnnotation.NotAnnotated).FullyQualified();
}
