using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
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

    // The collections of .NET nothing can be added to.
    private static readonly string[] ReadOnlyCollections = ["ReadOnly", "Immutable", "Frozen"];

    /// <summary>What the server fills in a type; null, without a diagnostic, where that is nothing. False where a member can't be filled.</summary>
    /// <param name="operation">The operation.</param>
    /// <param name="type">The request, or its input.</param>
    /// <param name="isRead">
    ///     Whether the type was read from the call or made from what was. The server makes it itself otherwise, without anything of the caller's for
    ///     these members, so there is nothing to fill.
    /// </param>
    /// <param name="filling">What is filled.</param>
    public static bool TryRead(OperationContext operation, INamedTypeSymbol type, bool isRead, out RequestFilling? filling)
    {
        filling = null;
        var compilation = operation.Host.Compilation;
        var supportsWith = type.IsRecord || type.IsValueType;
        var members = Members(type);
        // An optional value of an input isn't its request's yet: what Create() makes of it is filled.
        var marked = members.Where(m => m.Change != Change.Optional && IsMarked(m, type)).ToArray();
        if (!isRead) return KnowsDefaults(operation, type, marked, TypeMember.ConstructorOf(type, [.. members.Select(static m => m.Member.Symbol)]), true);

        (string Name, string Why)[] blockers =
        [
            .. marked.Select(m => (m.Name, Why: WhyNotSet(m.Member, supportsWith))).Where(static m => m.Why is { }).Select(static m => (m.Name, m.Why!)),
            .. Hidden(type, members).Select(p => (p.Name, WhyHidden(p, type))),
        ];
        foreach (var (name, why) in blockers.Distinct()) operation.Report(ApiDiagnostics.RequestNotConstructible, type.ToDisplayString(), operation.Name, name + why);
        if (blockers.Length > 0) return false;
        if (marked.Length == 0) return true;

        // What a member is without the caller is read from a request of its own.
        var constructor = type.IsAbstract ? null : Constructor(compilation, type, members, marked);
        if (!KnowsDefaults(operation, type, marked, constructor, false)) return false;

        filling = new(
            type.FullyQualified(),
            supportsWith,
            marked.Select(static m => new FilledMember(m.Name, m.IsService ? NotNull(m.Member.Type) : null, m.Member.Type.NullableAnnotation == NullableAnnotation.Annotated)).ToEquatableArray(),
            ( constructor?.Parameters ?? [] ).Select(Argument).ToEquatableArray(),
            ( SetsRequiredMembers(constructor) ? [] : Required(type, members).Select(RequiredOf) ).ToEquatableArray()
        );
        return true;

        RequestArgument Argument(IParameterSymbol parameter)
        {
            var member = Named(members, parameter.Name)!.Value;
            var isFilled = marked.Contains(member);
            return new(isFilled && !member.IsService ? null : member.Name, ParameterDefault.Of(parameter), isFilled && member.IsService, NeedsCast(parameter, member) ? parameter.Type.FullyQualifiedNullable() : null);
        }

        // Where another constructor takes as many, or any number, the value could fit that one as well.
        bool NeedsCast(IParameterSymbol parameter, Marked member) =>
            parameter.Type.TypeKind != TypeKind.Dynamic
         && !SymbolEqualityComparer.Default.Equals(parameter.Type, member.Member.Type)
         && type.InstanceConstructors.Any(c => c.DeclaredAccessibility != Accessibility.Private && !SymbolEqualityComparer.Default.Equals(c, constructor) && ( c.Parameters.Length >= constructor!.Parameters.Length || c.Parameters.Any(static p => p.IsParams) ));

        RequiredMember RequiredOf(ISymbol member) =>
            new(member.Name, member is IFieldSymbol or IPropertySymbol { GetMethod.DeclaredAccessibility: Accessibility.Public }, marked.Any(m => m.Name == member.Name && m.IsService));
    }

    // Whether the server can tell what each member that is left out is without the caller. A diagnostic says why it can't.
    private static bool KnowsDefaults(OperationContext operation, INamedTypeSymbol type, Marked[] marked, IMethodSymbol? constructor, bool isMade)
    {
        var succeeded = true;
        foreach (var member in marked.Where(static m => !m.IsService))
        {
            var why = member.Member.Symbol.IsRequired && !SetsRequiredMembers(constructor)
                    ? "it is required, so whoever makes the request has to say what it is; take required away, or mark the constructor that sets it [SetsRequiredMembers]"
                : isMade ? null
                : Derived(type).Any() ? $"a caller can send a type derived from {type.Name}, which may give it another one; list an operation for each of these types instead"
                : constructor is null ? $"it can't make a {type.Name} to ask; give it a public constructor whose parameters are members with a public getter"
                : null;
            if (why is null) continue;
            operation.Report(ApiDiagnostics.FilledMemberWithoutDefault, type.ToDisplayString(), member.Name, operation.Name, why);
            succeeded = false;
        }

        return succeeded;
    }

    // Null for a member the server can set.
    private static string? WhyNotSet(TypeMember member, bool supportsWith) =>
        Overridden(member.Symbol).Any(InheritFromMembers.IsForNobody) ? ", which nobody may use, as it is [Obsolete] as an error; remove the member, or make that a warning"
        : member.Symbol.GetMethod is { DeclaredAccessibility: Accessibility.Public } && ( member.CanAssign || supportsWith && member.CanInit ) ? null
        : MemberOrigin.Withheld(member.Symbol) is BindingSource.Service && !IsWritten(member.Symbol) ? $"; give it a public {( supportsWith ? "init" : "set" )} accessor, or remove the attribute from what the request computes"
        : IsWritten(member.Symbol) ? $"; give it a public getter and a public {( supportsWith ? "init" : "set" )} accessor"
        : $", and a serializer can add to what it returns; give it a public {( supportsWith ? "init" : "set" )} accessor, or mark it [JsonIgnore]";

    private static string WhyHidden(IPropertySymbol member, INamedTypeSymbol type) =>
        member is { DeclaredAccessibility: Accessibility.Public, GetMethod: { } } && !SymbolEqualityComparer.Default.Equals(member.ContainingType, type)
            ? $" of {member.ContainingType.Name}, as a member of the same name hides it; give one of them another name"
            : "; make it public, with a public getter";

    /// <summary>
    ///     Whether everything that is marked in what a caller sends is a member of the request itself, the only one that is filled. A diagnostic
    ///     says which isn't.
    /// </summary>
    /// <param name="operation">The operation.</param>
    /// <param name="type">What the transport carries.</param>
    public static bool HasOnlyOwnMembers(OperationContext operation, INamedTypeSymbol type)
    {
        var reported = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        var pending = new Stack<ITypeSymbol>();

        // The request, and what can be sent in its place. Such a type has the members the request has, which are filled, and more.
        var own = new HashSet<ISymbol>(SelfAndBases(type), SymbolEqualityComparer.Default);
        var requests = new Stack<INamedTypeSymbol>([type]);
        var seen = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        while (requests.Count > 0)
        {
            var request = requests.Pop();
            if (!seen.Add(request)) continue;
            if (!SymbolEqualityComparer.Default.Equals(request, type)) Report(MarkedMembers(request).Where(m => !Overridden(m.Symbol).Any(o => own.Contains(o.ContainingType))));
            foreach (var (_, next) in Sent(request)) pending.Push(next);
            foreach (var derived in Derived(request)) requests.Push(derived);
        }

        Report(MarkedInside(pending));
        return reported.Count == 0;

        void Report(IEnumerable<(IPropertySymbol Symbol, BindingSource Mark)> members)
        {
            foreach (var (symbol, mark) in members)
            {
                // A type that is derived has the members of its base as well.
                if (!reported.Add(symbol.OriginalDefinition)) continue;
                operation.Report(ApiDiagnostics.FilledMemberInsideRequest, operation.Name, symbol.ContainingType.ToDisplayString(), symbol.Name, mark == BindingSource.Service ? "ApiService" : "ApiIgnore");
            }
        }
    }

    /// <summary>The marked members of types that are inside a request, and of all that is inside those.</summary>
    /// <param name="pending">The types.</param>
    /// <param name="leavesOutRequests">Whether a request among them, or the input of one, is no part of what is sent.</param>
    public static IEnumerable<(IPropertySymbol Symbol, BindingSource Mark)> MarkedInside(Stack<ITypeSymbol> pending, bool leavesOutRequests = false) =>
        Inside(pending, leavesOutRequests).SelectMany(static t => MarkedMembers(t));

    /// <summary>The definitions of types, and of all that is inside them.</summary>
    /// <param name="pending">The types.</param>
    /// <param name="leavesOutRequests">Whether a request among them, or the input of one, is no part of what is sent.</param>
    public static IEnumerable<INamedTypeSymbol> Inside(Stack<ITypeSymbol> pending, bool leavesOutRequests = false)
    {
        // Definitions and the arguments of what is made of them, as a type can have a member of a larger type made of its own definition.
        var visited = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        while (pending.Count > 0)
        {
            var current = pending.Pop();
            if (current is IArrayTypeSymbol array) pending.Push(array.ElementType);
            if (current is not INamedTypeSymbol named) continue;
            foreach (var argument in Arguments(named)) pending.Push(argument);
            var definition = named.OriginalDefinition;
            if (!visited.Add(definition) || IsOfFramework(definition) || leavesOutRequests && IsRequestOrInput(definition)) continue;

            yield return definition;
            foreach (var next in Sent(definition).Select(static m => m.Type).Concat(Derived(definition))) pending.Push(next);
        }
    }

    /// <summary>What the type parameters of a type are, with those of the types around it.</summary>
    /// <param name="type">The type.</param>
    public static IEnumerable<ITypeSymbol> Arguments(INamedTypeSymbol type)
    {
        for (var current = type; current is { }; current = current.ContainingType)
        {
            foreach (var argument in current.TypeArguments.Where(static a => a.TypeKind != TypeKind.TypeParameter)) yield return argument;
        }
    }

    /// <summary>Whether a type is a request, or an input that makes one.</summary>
    /// <param name="type">The type.</param>
    public static bool IsRequestOrInput(INamedTypeSymbol type) =>
        Requests.Of(type) is { }
     || type.GetMembers("Create").OfType<IMethodSymbol>().Any(static m => m is { IsStatic: false, Parameters.Length: 0, DeclaredAccessibility: Accessibility.Public } && Requests.Of(m.ReturnType) is { });

    /// <summary>Whether a member is a change of another type's member, which LaunchPad's generators write.</summary>
    private enum Change
    {
        None,

        /// <summary>The <c>Assigned&lt;T&gt;</c> of a type that tracks changes.</summary>
        Tracked,

        /// <summary>The <c>Optional&lt;T&gt;</c> of a GraphQL input that makes such a type.</summary>
        Optional,
    }

    // A member of a type, what fills it, and the property that says so: its own, or the one whose changes it is.
    private readonly record struct Marked(TypeMember Member, BindingSource? Mark, IPropertySymbol Source, Change Change)
    {
        public string Name => Member.Name;

        // A change of a service isn't one: it is left as if it wasn't made.
        public bool IsService => Mark is BindingSource.Service && Change == Change.None;
    }

    // Whether the server has to fill a member: one that nobody can set is its own already.
    private static bool IsMarked(Marked member, INamedTypeSymbol type, bool isElsewhere = false) => member.IsService || member.Mark is { } && CanBeSent(member.Member.Symbol, type, isElsewhere);

    // Whether a project sees something of another one.
    private static bool IsSeen(ISymbol member, bool isElsewhere) => !isElsewhere || member.DeclaredAccessibility is Accessibility.Public or Accessibility.Protected or Accessibility.ProtectedOrInternal;

    /// <summary>Every marked member of a type that a serializer may set, however it is declared.</summary>
    /// <param name="type">The type.</param>
    /// <param name="isElsewhere">Whether only what other projects see of the type counts.</param>
    public static IEnumerable<(IPropertySymbol Symbol, BindingSource Mark)> MarkedMembers(INamedTypeSymbol type, bool isElsewhere = false)
    {
        var members = Members(type);
        return members
              .Where(m => IsMarked(m, type, isElsewhere))
              .Select(static m => (m.Source, m.Mark!.Value))
              .Concat(Hidden(type, members, isElsewhere).Select(static p => MarkOf(p)).Select(static z => (z.Source, z.Mark!.Value)));
    }

    // The public members of a type. Those another generator writes are among them (GeneratedParts).
    private static List<Marked> Members(INamedTypeSymbol type) => MembersOf.GetValue(type, static z => ReadMembers(z));

    // What is read of one type is asked several times: what is marked in it, what is sent with it, and both as another project sees them.
    private static readonly ConditionalWeakTable<INamedTypeSymbol, List<Marked>> MembersOf = new();

    private static List<Marked> ReadMembers(INamedTypeSymbol type) =>
        [
            .. TypeMember.Of(type).Select(
                static m =>
                {
                    var (mark, source, change) = MarkOf(m.Symbol);
                    return new Marked(m, mark, source, change);
                }
            ),
        ];

    // What a property is marked with. A change that is tracked for a member the server fills isn't the caller's to make either.
    private static (BindingSource? Mark, IPropertySymbol Source, Change Change) MarkOf(IPropertySymbol property)
    {
        var (current, change) = (property, Change.None);
        // An input makes a type that tracks the changes of another.
        for (var i = 0; i < 2 && MemberOrigin.Withheld(current) is null; i++)
        {
            var (target, kind) = current.Type switch
            {
                INamedTypeSymbol { Name: "Assigned", Arity: 1 } => (TrackingInterfaces.PropertyTrackingTarget(current.ContainingType), Change.Tracked),
                INamedTypeSymbol { Name: "Optional", Arity: 1 } => (TrackingInterfaces.OptionalTrackingTarget(current.ContainingType), Change.Optional),
                _ => (null, Change.None),
            };
            if (target is null || TypeMember.Of(target).FirstOrDefault(m => m.Name == current.Name) is not { } member) break;
            current = member.Symbol;
            if (change == Change.None) change = kind;
        }

        return (MemberOrigin.Withheld(current), current, change);
    }

    // The marked properties the server has no way to set, and that a serializer may set: one without a getter, one that isn't public, and one that a
    // member of a derived type hides.
    private static IEnumerable<IPropertySymbol> Hidden(INamedTypeSymbol type, List<Marked> members, bool isElsewhere = false) =>
        SelfAndBases(type)
           .SelectMany(static t => t.GetMembers())
           .OfType<IPropertySymbol>()
           .Where(p => !p.IsStatic && ( p.DeclaredAccessibility == Accessibility.Public || IsSeen(p, isElsewhere) && HasSerializerAttribute(p) ) && MarkOf(p).Mark is { } mark && ( mark is BindingSource.Service || CanBeSent(p, type, isElsewhere) ))
           .Where(p => !members.Any(m => m.Mark is { } && Overridden(m.Member.Symbol).Contains(p, SymbolEqualityComparer.Default)));

    /// <summary>What a caller can set in a type: each member, or the type for what it has as a collection or union, and its type.</summary>
    /// <param name="type">The type.</param>
    /// <param name="isElsewhere">Whether only what other projects see of the type counts.</param>
    public static IEnumerable<(ISymbol Member, ITypeSymbol Type)> Sent(INamedTypeSymbol type, bool isElsewhere = false)
    {
        var members = Members(type);
        return
        [
            .. members.Where(m => m.Mark is null && CanBeSent(m.Member.Symbol, type, isElsewhere)).Select(static m => ((ISymbol)m.Member.Symbol, m.Member.Type)),
            .. SelfAndBases(type)
              .SelectMany(static t => t.GetMembers())
              .Where(m => !m.IsStatic && ( m.DeclaredAccessibility == Accessibility.Public || IsSeen(m, isElsewhere) && HasSerializerAttribute(m) ))
              .Select(
                   m => (m, m switch
                   {
                       IFieldSymbol field => field.Type,
                       IPropertySymbol { IsIndexer: false } property when MarkOf(property).Mark is null && members.All(z => !SymbolEqualityComparer.Default.Equals(z.Member.Symbol, property)) && CanBeSent(property, type, isElsewhere) => property.Type,
                       _ => null,
                   })
               )
              .Where(static m => m.Item2 is { })
              .Select(static m => (m.m, m.Item2!)),
            // The items of a type that is a collection.
            .. type.AllInterfaces.Where(static i => i is { OriginalDefinition.SpecialType: SpecialType.System_Collections_Generic_IEnumerable_T } or { MetadataName: "IAsyncEnumerable`1" }).SelectMany(static i => i.TypeArguments).Select(t => ((ISymbol)type, t)),
            .. ( UnionResults.Cases(type) ?? [] ).Select(t => ((ISymbol)type, (ITypeSymbol)t)),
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
    // property that is computed has none of these. HotChocolate uses a constructor that isn't public without being told. The compiler doesn't show the
    // private setter of a type in another assembly, which such a field stands for as well.
    private static bool CanBeSent(IPropertySymbol member, INamedTypeSymbol type, bool isElsewhere) =>
        IsWritten(member, isElsewhere)
     || CanBeAddedTo(member)
     || type.InstanceConstructors.Any(c => IsSeen(c, isElsewhere) && c.Parameters.Any(p => string.Equals(p.Name, member.Name, StringComparison.OrdinalIgnoreCase)));

    private static bool IsWritten(IPropertySymbol member, bool isElsewhere = false) =>
        Overridden(member).Any(p => p.SetMethod is { } setter && IsSeen(setter, isElsewhere) || IsSeen(p, isElsewhere) && HasSerializerAttribute(p) || FieldOf(p) is { } field && IsSeen(field, isElsewhere) && HasSerializerAttribute(field) || IsAutomatic(p));

    // Whether a serializer may put something into what a getter returns. System.Text.Json does where the member, its type or the options of the
    // application say Populate, and nobody sees those options here.
    private static bool CanBeAddedTo(IPropertySymbol member) => !IsLeftOutOfJson(member) && CanBeAddedTo(member.Type);

    private static bool CanBeAddedTo(ITypeSymbol type) =>
        type is INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Interface, SpecialType: not ( SpecialType.System_String or SpecialType.System_Object ) } named
     && !( IsOfFramework(named) && ReadOnlyCollections.Any(z => named.Name.StartsWith(z, StringComparison.Ordinal)) )
     && ( !IsOfFramework(named) || named.AllInterfaces.Prepend(named).Any(static z => z.OriginalDefinition.MetadataName is "ICollection" or "ICollection`1" or "IDictionary`2") );

    private static bool IsLeftOutOfJson(IPropertySymbol member) =>
        member.GetAttributes().Any(
            static a => a.AttributeClass is { Name: "JsonIgnoreAttribute" } && a.NamedArguments.All(static z => z is not { Key: "Condition", Value: { Kind: TypedConstantKind.Enum, Value: not 1 } })
        );

    // On the member, or on its type, where protobuf-net has two that name a member or say that every field counts. An attribute of the application's
    // own can have the name of one, and other arguments.
    private static bool HasSerializerAttribute(ISymbol member) =>
        member.GetAttributes().Any(static a => a.AttributeClass is { } attribute && SerializerAttributes.Contains(attribute.Name))
     || member.ContainingType.GetAttributes().Any(
            a => a.AttributeClass?.Name switch
            {
                "ProtoPartialMemberAttribute" => a.ConstructorArguments.Any(z => z.Kind == TypedConstantKind.Primitive && z.Value as string == member.Name),
                "ProtoContractAttribute" => member is IFieldSymbol && a.NamedArguments.Any(static z => z is { Key: "ImplicitFields", Value: { Kind: TypedConstantKind.Enum, Value: 2 } }),
                _ => false,
            }
        );

    // In an assembly the compiler marks the accessor it wrote; in source there is the field it writes. A getter with code can use that field as well
    // (field), which nothing else sets then.
    private static bool IsAutomatic(IPropertySymbol member) =>
        member.GetMethod?.GetAttributes().Any(static a => a.AttributeClass is { Name: "CompilerGeneratedAttribute" }) == true
     || FieldOf(member) is { }
     && member.GetMethod?.DeclaringSyntaxReferences.Any(static r => r.GetSyntax() is ArrowExpressionClauseSyntax or AccessorDeclarationSyntax { Body: { } } or AccessorDeclarationSyntax { ExpressionBody: { } }) != true;

    // The field the compiler writes for a property, which only the source has.
    private static IFieldSymbol? FieldOf(IPropertySymbol member) =>
        member.ContainingType.GetMembers().OfType<IFieldSymbol>().FirstOrDefault(f => SymbolEqualityComparer.Default.Equals(f.AssociatedSymbol, member));

    // A property and those it overrides.
    private static IEnumerable<IPropertySymbol> Overridden(IPropertySymbol member)
    {
        for (var current = member; current is { }; current = current.OverriddenProperty) yield return current;
    }

    // The public constructor that sets the most members and takes what they hold.
    private static IMethodSymbol? Constructor(Compilation compilation, INamedTypeSymbol type, List<Marked> members, Marked[] filled)
    {
        var constructor = type.InstanceConstructors
                              .Where(static c => c.DeclaredAccessibility == Accessibility.Public && !InheritFromMembers.IsForNobody(c) && c.Parameters.All(static p => p.RefKind is RefKind.None or RefKind.In))
                              .Where(c => c.Parameters.All(p => Named(members, p.Name) is { } member && CanTake(p, member)))
                              .OrderByDescending(static c => c.Parameters.Length)
                              .FirstOrDefault();
        return SetsRequiredMembers(constructor) || !Required(type, members).Any(InheritFromMembers.IsForNobody) ? constructor : null;

        bool CanTake(IParameterSymbol parameter, Marked member) =>
            filled.Contains(member) && !member.IsService
         || compilation.HasImplicitConversion(member.Member.Type, parameter.Type)
         && ( member.IsService || member.Member.Symbol.GetMethod is { DeclaredAccessibility: Accessibility.Public } && !InheritFromMembers.IsForNobody(member.Member.Symbol) );
    }

    // A member of exactly this name, or else of one that differs in case only.
    private static Marked? Named(List<Marked> members, string parameter) =>
        members.OrderByDescending(m => m.Name == parameter).Where(m => string.Equals(m.Name, parameter, StringComparison.OrdinalIgnoreCase)).Select(static m => (Marked?)m).FirstOrDefault();

    private static IEnumerable<ISymbol> Required(INamedTypeSymbol type, List<Marked> members) =>
        members
           .Select(static m => (ISymbol)m.Member.Symbol)
           .Concat(SelfAndBases(type).SelectMany(static t => t.GetMembers()).Where(static m => m is IFieldSymbol or IPropertySymbol { GetMethod: null }))
           .Where(static m => m is IPropertySymbol { IsRequired: true } or IFieldSymbol { IsRequired: true });

    /// <summary>Whether a constructor says that it sets every <c>required</c> member.</summary>
    /// <param name="constructor">The constructor.</param>
    public static bool SetsRequiredMembers(IMethodSymbol? constructor) =>
        constructor?.GetAttributes().Any(static a => a.AttributeClass?.ToDisplayString() == "System.Diagnostics.CodeAnalysis.SetsRequiredMembersAttribute") == true;

    /// <summary>A type and its base classes, but for <see cref="object" />.</summary>
    public static IEnumerable<INamedTypeSymbol> SelfAndBases(INamedTypeSymbol type)
    {
        for (var current = type; current is { SpecialType: not SpecialType.System_Object }; current = current.BaseType) yield return current;
    }

    /// <summary>Whether a type is one of .NET's.</summary>
    /// <param name="type">The type.</param>
    public static bool IsOfFramework(INamedTypeSymbol type)
    {
        var outermost = type.ContainingNamespace;
        while (outermost is { ContainingNamespace: { IsGlobalNamespace: false } containing }) outermost = containing;
        return outermost is { Name: "System" };
    }

    private static string NotNull(ITypeSymbol type) => type.WithNullableAnnotation(NullableAnnotation.NotAnnotated).FullyQualifiedNullable();
}
