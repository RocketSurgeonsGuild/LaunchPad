using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Rocket.Surgery.LaunchPad.Analyzers;

/// <summary>
///     Copies the members of one type onto each partial class or record marked <c>[InheritFrom(typeof(T))]</c> or <c>[InheritFrom&lt;T&gt;]</c>,
///     and writes a <c>With(T value)</c> that takes their values from a <c>T</c>. A type of the same project is copied as it is written, methods and
///     comments included; of one from another assembly only the properties and fields can be, from its metadata.
/// </summary>
/// <remarks>Which members are copied, and which of them <c>With</c> sets, is decided in GeneratedMembers.cs.</remarks>
[Generator]
public class InheritFromGenerator : IIncrementalGenerator
{
    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var readings = context
                      .SyntaxProvider.ForAttributeWithMetadataName(
                           "Rocket.Surgery.LaunchPad.Foundation.InheritFromAttribute",
                           static (node, _) => node is ClassDeclarationSyntax or RecordDeclarationSyntax,
                           static (syntaxContext, _) => Generate(syntaxContext)
                       )
                      .WithTrackingName("InheritFrom");
        var genericReadings = context
                             .SyntaxProvider.ForAttributeWithMetadataName(
                                  "Rocket.Surgery.LaunchPad.Foundation.InheritFromAttribute`1",
                                  static (node, _) => node is ClassDeclarationSyntax or RecordDeclarationSyntax,
                                  static (syntaxContext, _) => Generate(syntaxContext)
                              )
                             .WithTrackingName("GenericInheritFrom");

        context.RegisterOutputs(readings, "InheritFromFiles", static (output, file) => file.AddTo(output));
        context.RegisterOutputs(genericReadings, "GenericInheritFromFiles", static (output, file) => file.AddTo(output));
    }

    // Everything is read from the symbols here, in the transform, so the pipeline carries only text and diagnostics.
    private static Reading<GeneratedFile>? Generate(GeneratorAttributeSyntaxContext syntaxContext)
    {
        var diagnostics = new List<DiagnosticInfo>();
        var file = GeneratePart(
            diagnostics,
            syntaxContext.SemanticModel.Compilation,
            (TypeDeclarationSyntax)syntaxContext.TargetNode,
            (INamedTypeSymbol)syntaxContext.TargetSymbol,
            [.. syntaxContext.Attributes.Where(InheritFromMembers.IsInheritFrom)]
        );
        return new(file, diagnostics.ToEquatableArray());
    }

    /// <summary>
    ///     The text of the parts this generator writes for a type of the compilation, for a generator that has to bind what they declare: one
    ///     generator can't see what another writes.
    /// </summary>
    internal static IEnumerable<string> PartsOf(INamedTypeSymbol type, Compilation compilation)
    {
        var declarations = type
                          .GetAttributes()
                          .Where(InheritFromMembers.IsInheritFrom)
                          .GroupBy(static z => z.ApplicationSyntaxReference?.GetSyntax().FirstAncestorOrSelf<TypeDeclarationSyntax>());
        foreach (var attributes in declarations)
        {
            if (attributes.Key is not ( ClassDeclarationSyntax or RecordDeclarationSyntax )) continue;
            if (GeneratePart([], compilation, attributes.Key, type, [.. attributes]) is { } file) yield return file.Text;
        }
    }

    // The part a declaration gets, or null for one that can't have it.
    private static GeneratedFile? GeneratePart(List<DiagnosticInfo> diagnostics, Compilation compilation, TypeDeclarationSyntax declaration, INamedTypeSymbol target, AttributeData[] attributes)
    {
        if (!declaration.Modifiers.Any(SyntaxKind.PartialKeyword))
        {
            diagnostics.Add(DiagnosticInfo.Create(GeneratorDiagnostics.MustBePartial, LocationInfo.From(declaration.Identifier.GetLocation()), target.MetadataName()));
            return null;
        }

        var distinct = InheritFromMembers.Attributes(target);
        var sources = new List<(AttributeData Attribute, INamedTypeSymbol Source)>();
        foreach (var attribute in attributes)
        {
            if (InheritFromMembers.Source(attribute) is not { } source)
            {
                // The compiler reports a type it doesn't find.
                if (InheritFromMembers.Named(attribute) is { TypeKind: not TypeKind.Error } named)
                    diagnostics.Add(DiagnosticInfo.Create(GeneratorDiagnostics.NothingToCopyFrom, LocationInfo.From(attribute), named.ToDisplayString()));
            }
            else if (distinct.Any(z => IsSame(z, attribute)))
            {
                sources.Add((attribute, source));
            }
        }

        GeneratedFileFrame.ReportNotPartial(target, diagnostics);
        var bases = sources.SelectMany(z => BaseTypes(compilation, target, z.Attribute, z.Source)).Distinct(StringComparer.Ordinal).ToArray();

        var writer = new SourceWriter(GeneratedFileFrame.EndOfLine);
        writer.Line("#nullable enable");
        writer.Line("#pragma warning disable " + SyntaxExtensions.DisabledWarningsText);
        var imports = sources.SelectMany(z => Imports(compilation, target, z.Attribute, z.Source)).Distinct(StringComparer.Ordinal).ToArray();
        // Code that is written without warnings about null keeps that.
        if (sources.SelectMany(z => CopiedDeclarations(compilation, target, z.Attribute, z.Source)).Any(z => CopiedDeclaration.HasCode(z) && !compilation.GetSemanticModel(z.SyntaxTree).GetNullableContext(z.SpanStart).WarningsEnabled())) writer.Line("#nullable disable warnings");
        if (Disabled(compilation, target, sources) is { Length: > 0 } disabled) writer.Line(disabled.Contains("") ? "#pragma warning disable" : "#pragma warning disable " + string.Join(", ", disabled));
        foreach (var import in imports) writer.Line(import);
        if (imports.Length > 0) writer.Line();
        if (!target.ContainingNamespace.IsGlobalNamespace) writer.Open("namespace " + target.ContainingNamespace.ToDisplayString());
        // Nearer than what is imported, as they are for the source.
        var around = sources.SelectMany(z => ImportsAround(compilation, target, z.Attribute, z.Source)).Distinct(StringComparer.Ordinal).ToArray();
        foreach (var import in around) writer.Line(import);
        if (around.Length > 0) writer.Line();
        var containers = ContainingTypes.Declarations(target);
        foreach (var container in containers) writer.Open(container);

        // A type can get several parts, and only one of them can have the attributes of a generated type.
        if (target.GetAttributes().FirstOrDefault(InheritFromMembers.IsInheritFrom) is { } first && attributes.Any(z => IsSame(z, first))) writer.Line(Helpers.CompilerGeneratedText);
        writer.Open(
            GeneratedFileFrame.Modifiers(declaration.Modifiers) + ( target.IsRecord ? "record " : "class " ) + ContainingTypes.SelfReference(target) + ( bases.Length == 0 ? "" : " : " + string.Join(", ", bases) )
        );
        var isFirst = true;
        foreach (var (attribute, source) in sources)
        {
            if (!isFirst) writer.Line();
            isFirst = false;
            if (WriteMembers(writer, diagnostics, compilation, target, attribute, source)) writer.Line();
            WriteWith(writer, compilation, target, attribute, source);
        }

        writer.Close();
        for (var i = 0; i < containers.Length; i++) writer.Close();
        if (!target.ContainingNamespace.IsGlobalNamespace) writer.Close();
        writer.Line("#pragma warning restore " + SyntaxExtensions.DisabledWarningsText);
        writer.Line("#nullable restore");

        // A declaration can have both attributes, and each has its own file.
        var content = attributes is [{ AttributeClass.IsGenericType: true }, ..] ? "GenericInheritFrom" : "InheritFrom";
        return new(HintNames.Of(target, declaration, content), writer.ToString());
    }

    private static bool IsSame(AttributeData one, AttributeData other) =>
        one.ApplicationSyntaxReference is { } written && other.ApplicationSyntaxReference is { } otherWritten && written.SyntaxTree == otherWritten.SyntaxTree && written.Span == otherWritten.Span;

    // What the target gets to derive from: the base class of the source, if it has none itself, and the interfaces it doesn't have yet.
    private static IEnumerable<string> BaseTypes(Compilation compilation, INamedTypeSymbol target, AttributeData attribute, INamedTypeSymbol source)
    {
        if (compilation.HasImplicitConversion(target, source)) yield break;
        if (InheritFromMembers.AddedBase(compilation, target) is { } @base && SymbolEqualityComparer.Default.Equals(@base, source.BaseType)) yield return @base.FullyQualifiedNullable();
        foreach (var type in source.Interfaces)
        {
            // A record's IEquatable<T> of itself is the compiler's.
            if (source.IsRecord && type is { Name: "IEquatable", TypeArguments: [var argument] } && SymbolEqualityComparer.Default.Equals(argument, source)) continue;
            if (!CanImplement(compilation, target, attribute, source, type)) continue;
            if (!target.AllInterfaces.Contains(type, SymbolEqualityComparer.Default) && compilation.IsSymbolAccessibleWithin(type, target)) yield return type.FullyQualifiedNullable();
        }
    }

    // Whether the target has the members of an interface its source has: methods, and what an interface extends, are not copied from everywhere. One the
    // attribute excludes is for the target to write, as the compiler says.
    private static bool CanImplement(Compilation compilation, INamedTypeSymbol target, AttributeData attribute, INamedTypeSymbol source, INamedTypeSymbol type)
    {
        if (source.TypeKind != TypeKind.Interface && !InheritFromMembers.IsFromOtherAssembly(target, source)) return true;
        var excluded = InheritFromMembers.Excluded(source, attribute);
        var members = MembersOf(compilation, target);
        return Declared(type).All(
            member => excluded.Contains(member.Name)
             || members.Any(z => Implements(z, member))
             || source.FindImplementationForInterfaceMember(member) is { ContainingType: { TypeKind: TypeKind.Interface } writer }
             && ( SymbolEqualityComparer.Default.Equals(writer, type) || type.AllInterfaces.Contains(writer, SymbolEqualityComparer.Default) )
        );
    }

    // What an interface, or one it extends, leaves to others to write.
    private static IEnumerable<ISymbol> Declared(INamedTypeSymbol type) =>
        new[] { type }.Concat(type.AllInterfaces).SelectMany(static z => z.GetMembers()).Where(static z => z.IsAbstract && z is IPropertySymbol or IEventSymbol or IMethodSymbol { AssociatedSymbol: null });

    // The members the target has: its own, the copied ones and those of its base classes.
    private static ISymbol[] MembersOf(Compilation compilation, INamedTypeSymbol target)
    {
        var members = target.GetMembers().Concat(InheritFromMembers.Attributes(target).SelectMany(z => CopiedMembers(compilation, target, z))).ToList();
        for (var current = InheritFromMembers.AddedBase(compilation, target) ?? target.BaseType; current is { }; current = current.BaseType) members.AddRange(current.GetMembers());
        return [.. members];
    }

    // The warnings about a member that implements that of an interface but for what can be null. The compiler has them where the interface is added.
    private static string[] WarningsOfNull(Compilation compilation, INamedTypeSymbol target, List<(AttributeData Attribute, INamedTypeSymbol Source)> sources)
    {
        var members = MembersOf(compilation, target);
        var isDifferent = sources
                         .Where(z => !compilation.HasImplicitConversion(target, z.Source))
                         .SelectMany(z => z.Source.Interfaces.Where(type => CanImplement(compilation, target, z.Attribute, z.Source, type)))
                         .SelectMany(Declared)
                         .Any(declared => members.FirstOrDefault(z => Implements(z, declared)) is { } member && !HasSameNull(member, declared));
        return isDifferent ? ["CS8766", "CS8767"] : [];

        static bool HasSameNull(ISymbol one, ISymbol other) => (one, other) switch
        {
            (IPropertySymbol a, IPropertySymbol b) => SymbolEqualityComparer.IncludeNullability.Equals(a.Type, b.Type),
            (IMethodSymbol a, IMethodSymbol b) =>
                a.Arity > 0
             || SymbolEqualityComparer.IncludeNullability.Equals(a.ReturnType, b.ReturnType)
             && a.Parameters.Zip(b.Parameters, static (x, y) => SymbolEqualityComparer.IncludeNullability.Equals(x.Type, y.Type)).All(static z => z),
            _ => true,
        };
    }

    // The members of the source the target gets, methods included.
    private static IEnumerable<ISymbol> CopiedMembers(Compilation compilation, INamedTypeSymbol target, AttributeData attribute)
    {
        if (InheritFromMembers.Source(attribute) is not { } source) return [];
        if (InheritFromMembers.IsFromOtherAssembly(target, source)) return InheritFromMembers.Copied(compilation, target, attribute);
        var declarations = CopiedDeclarations(compilation, target, attribute, source).ToImmutableHashSet();
        return source.GetMembers().Where(z => z.DeclaringSyntaxReferences.Any(reference => reference.GetSyntax().FirstAncestorOrSelf<MemberDeclarationSyntax>() is { } declaration && declarations.Contains(declaration)));
    }

    private static bool Implements(ISymbol member, ISymbol declared)
    {
        // What an interface leaves to others is public where it is copied to.
        var isPublic = member.DeclaredAccessibility == Accessibility.Public && member.IsStatic == declared.IsStatic && member.Name == declared.Name;
        return (member, declared) switch
        {
            (IPropertySymbol property, IPropertySymbol other) =>
                property.ExplicitInterfaceImplementations.Contains(other, SymbolEqualityComparer.Default)
             || isPublic
             && AreSame(property.Parameters, other.Parameters)
             && SymbolEqualityComparer.Default.Equals(property.Type, other.Type)
             && ( other.GetMethod is null || property.GetMethod is { DeclaredAccessibility: Accessibility.Public } )
             && ( other.SetMethod is null || property.SetMethod is { DeclaredAccessibility: Accessibility.Public } setter && setter.IsInitOnly == other.SetMethod.IsInitOnly ),
            (IEventSymbol @event, IEventSymbol other) =>
                @event.ExplicitInterfaceImplementations.Contains(other, SymbolEqualityComparer.Default) || isPublic && SymbolEqualityComparer.Default.Equals(@event.Type, other.Type),
            // The type parameters of two methods are never the same.
            (IMethodSymbol method, IMethodSymbol other) =>
                method.ExplicitInterfaceImplementations.Contains(other, SymbolEqualityComparer.Default)
             || isPublic
             && method.Arity == other.Arity
             && method.Parameters.Length == other.Parameters.Length
             && ( method.Arity > 0 || AreSame(method.Parameters, other.Parameters) && SymbolEqualityComparer.Default.Equals(method.ReturnType, other.ReturnType) ),
            _ => false,
        };

        static bool AreSame(ImmutableArray<IParameterSymbol> one, ImmutableArray<IParameterSymbol> other) =>
            one.Length == other.Length && one.Zip(other, static (a, b) => a.RefKind == b.RefKind && SymbolEqualityComparer.Default.Equals(a.Type, b.Type)).All(static z => z);
    }

    // The warnings that are off for a member where it is copied from or that its own type doesn't get, and would be back in the generated file: those the
    // file turns off before or in it, and those of what is experimental.
    private static string[] Disabled(Compilation compilation, INamedTypeSymbol target, List<(AttributeData Attribute, INamedTypeSymbol Source)> sources)
    {
        MemberDeclarationSyntax[] declarations = [.. sources.SelectMany(z => CopiedDeclarations(compilation, target, z.Attribute, z.Source))];
        string[] codes =
        [
            .. declarations
              .Where(static member => member.SyntaxTree.GetRoot().ContainsDirectives)
              .GroupBy(static member => member.SyntaxTree)
              .SelectMany(static file => Before(file.Key.GetRoot(), file.Max(static member => member.Span.End))),
            .. sources
              .SelectMany(z => InheritFromMembers.Copied(compilation, target, z.Attribute).Concat(InheritFromMembers.Taken(compilation, target, z.Attribute)).Concat(InheritFromMembers.Kept(compilation, target, z.Attribute)))
              .SelectMany(static member => member.GetAttributes().Concat(member is IPropertySymbol property ? property.Type.GetAttributes() : member is IFieldSymbol field ? field.Type.GetAttributes() : []))
              .Where(static attribute => attribute.AttributeClass is { Name: "ExperimentalAttribute", ContainingNamespace: { Name: "CodeAnalysis", ContainingNamespace.Name: "Diagnostics" } })
              .Select(static attribute => attribute.ConstructorArguments is [{ Value: string id }] ? id : "")
              .Where(SyntaxFacts.IsValidIdentifier),
            .. WarningsOfNull(compilation, target, sources),
        ];
        return [.. codes.Distinct(StringComparer.Ordinal)];

        // Without a code it is all of them, which nothing says.
        static IEnumerable<string> Before(SyntaxNode root, int position)
        {
            for (var directive = root.GetFirstDirective(); directive is { } && directive.SpanStart < position; directive = directive.GetNextDirective())
            {
                if (directive is not PragmaWarningDirectiveTriviaSyntax { IsActive: true } pragma || !pragma.DisableOrRestoreKeyword.IsKind(SyntaxKind.DisableKeyword)) continue;
                if (pragma.ErrorCodes.Count == 0) yield return "";
                foreach (var code in pragma.ErrorCodes) yield return code is LiteralExpressionSyntax number ? "CS" + number.Token.ValueText.PadLeft(4, '0') : code.ToString();
            }
        }
    }

    // The declarations one attribute copies as they are written, from a type of the same project.
    private static ImmutableArray<MemberDeclarationSyntax> CopiedDeclarations(Compilation compilation, INamedTypeSymbol target, AttributeData attribute, INamedTypeSymbol source) =>
        InheritFromMembers.IsFromOtherAssembly(target, source) || compilation.HasImplicitConversion(target, source) ? [] : InheritFromMembers.Declarations(compilation, target, source, attribute);

    // The declarations that need what is imported where they are.
    private static MemberDeclarationSyntax[] WithImports(Compilation compilation, INamedTypeSymbol target, AttributeData attribute, INamedTypeSymbol source) =>
        [.. CopiedDeclarations(compilation, target, attribute, source).Where(member => CopiedDeclaration.HasCode(member) || CopiedDeclaration.HasUnknownName(member, compilation))];

    // The namespaces the source is in, where they have extension methods or something that can't be named in full yet. Those the target is in too are
    // found without a directive, and further away than the others, as they are for the source.
    private static IEnumerable<string> ImportsAround(Compilation compilation, INamedTypeSymbol target, AttributeData attribute, INamedTypeSymbol source)
    {
        var members = WithImports(compilation, target, attribute, source);
        if (members.Length == 0) yield break;
        var hasUnknownName = members.Any(member => CopiedDeclaration.HasUnknownName(member, compilation));
        var ofTarget = target.ContainingNamespace.ToDisplayString() + ".";
        for (var space = compilation.GetCompilationNamespace(source.ContainingNamespace); space is { IsGlobalNamespace: false }; space = space.ContainingNamespace)
        {
            if (ofTarget.StartsWith(space.ToDisplayString() + ".", StringComparison.Ordinal)) yield break;
            if (hasUnknownName || space.GetTypeMembers().Any(static z => z.MightContainExtensionMethods)) yield return "using " + space.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) + ";";
        }
    }

    // What the file of the source imports, for the extension methods the copied code calls and for what can't be named in full yet. Every type that is
    // found is named in full.
    private static IEnumerable<string> Imports(Compilation compilation, INamedTypeSymbol target, AttributeData attribute, INamedTypeSymbol source)
    {
        var directives = WithImports(compilation, target, attribute, source)
                        .SelectMany(static member => member.Ancestors())
                        .Distinct()
                        .SelectMany(
                             static node => node switch
                             {
                                 CompilationUnitSyntax file => file.Usings,
                                 BaseNamespaceDeclarationSyntax space => space.Usings,
                                 _ => default,
                             }
                         )
                        .Where(static directive => directive.GlobalKeyword.IsKind(SyntaxKind.None));
        foreach (var directive in directives)
        {
            var symbol = compilation.GetSemanticModel(directive.SyntaxTree).GetSymbolInfo(directive.NamespaceOrType).Symbol;
            // What isn't there yet is imported as it is written. An alias of what is there was replaced by it.
            if (symbol is null or IErrorTypeSymbol) yield return directive.WithoutTrivia().ToString();
            else if (directive.Alias is null) yield return ( directive.StaticKeyword.IsKind(SyntaxKind.None) ? "using " : "using static " ) + symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) + ";";
        }
    }

    private static bool WriteMembers(SourceWriter writer, List<DiagnosticInfo> diagnostics, Compilation compilation, INamedTypeSymbol target, AttributeData attribute, INamedTypeSymbol source)
    {
        if (compilation.HasImplicitConversion(target, source)) return false;
        var hasBase = source.BaseType is null or { SpecialType: SpecialType.System_Object or SpecialType.System_ValueType }
         || compilation.HasImplicitConversion(InheritFromMembers.AddedBase(compilation, target) ?? target, source.BaseType);
        if (InheritFromMembers.IsFromOtherAssembly(target, source))
        {
            ReportNotCopied(diagnostics, target, attribute, source);
            var members = InheritFromMembers.Copied(compilation, target, attribute);
            foreach (var member in members) writer.Line(FromMetadata(compilation, target, member, hasBase));
            return members.Length > 0;
        }

        var excluded = InheritFromMembers.Excluded(source, attribute);
        var declarations = InheritFromMembers.Declarations(compilation, target, source, attribute);
        foreach (var member in declarations)
        {
            // The declaration keeps its own layout, and a string of several lines what is in it.
            writer.Raw(writer.Indentation + CopiedDeclaration.Text(member, compilation, source, target, hasBase, excluded, writer.Indentation, GeneratedFileFrame.EndOfLine)).Line();
        }

        return declarations.Length > 0;
    }

    // With takes no less than it can: it is as accessible as the type of its value lets it be.
    private static void WriteWith(SourceWriter writer, Compilation compilation, INamedTypeSymbol target, AttributeData attribute, INamedTypeSymbol source)
    {
        if (target.IsStatic || !target.IsRecord && ( target.IsAbstract || !InheritFromMembers.CanBeMadeWithoutArguments(target.InstanceConstructors) )) return;
        var self = ContainingTypes.SelfReference(target);
        var copied = InheritFromMembers.Copied(compilation, target, attribute).ToImmutableHashSet(SymbolEqualityComparer.Default);
        writer.Line(AccessibilityOfWith(target, source) + " " + self + " With(" + source.FullyQualifiedNullable() + " value) => " + ( target.IsRecord ? "this with" : "new " + self ));
        writer.Initializer(
            [
                .. target.IsRecord ? [] : InheritFromMembers.Kept(compilation, target, attribute).Select(z => z.Identifier() + " = this." + z.Identifier() + ( IsNullForItself(z) ? "!" : "" )),
                .. InheritFromMembers.Taken(compilation, target, attribute).Select(z => z.Identifier() + " = " + ValueFor(z) + "." + z.Identifier() + ( copied.Contains(z) && IsNullForItself(z) ? "!" : "" )),
            ],
            ";"
        );

        // [MaybeNull] and [DisallowNull] say that who reads the member can get a null that it can't be set to.
        bool IsNullForItself(ISymbol member) => !InheritFromMembers.Fits(compilation, member, member);

        // An interface can have a member from two that it extends.
        string ValueFor(ISymbol member) =>
            source.TypeKind == TypeKind.Interface
         && !SymbolEqualityComparer.Default.Equals(member.ContainingType, source)
         && source.AllInterfaces.Count(z => z.GetMembers(member.Name).Length > 0) > 1
                ? "( (" + member.ContainingType.FullyQualifiedNullable() + ")value )"
                : "value";
    }

    // A method can't be seen where the type of its parameter can't: the compiler's rules (CS0051).
    private static string AccessibilityOfWith(INamedTypeSymbol target, INamedTypeSymbol source)
    {
        INamedTypeSymbol[] named = [.. Named(source).Where(static z => z.DeclaredAccessibility is not ( Accessibility.Public or Accessibility.NotApplicable ))];
        return IsEnough(Accessibility.Public) ? "public" : IsEnough(Accessibility.Internal) ? "internal" : "private";

        // Each type that is named has to be seen by all who see the method: one of what the method and the types around it say has to be enough for that.
        bool IsEnough(Accessibility accessibility)
        {
            (Accessibility Accessibility, INamedTypeSymbol Container)[] places =
            [
                ( accessibility, target ),
                .. ContainingTypes.SelfAndAround(target).Where(static z => z.ContainingType is { }).Select(static z => ( z.DeclaredAccessibility, z.ContainingType )),
            ];
            var isInternal = places.Any(static z => z.Accessibility is Accessibility.Private or Accessibility.Internal or Accessibility.ProtectedAndInternal)
             || ContainingTypes.SelfAndAround(target).Last().DeclaredAccessibility is Accessibility.Internal or Accessibility.NotApplicable;
            return named.All(
                type => type.DeclaredAccessibility switch
                {
                    Accessibility.Internal => isInternal,
                    Accessibility.Private => IsWithin(type, false),
                    Accessibility.Protected => IsWithin(type, true),
                    // One place has to be enough for both.
                    Accessibility.ProtectedAndInternal => IsWithin(type, true, Accessibility.Private, Accessibility.ProtectedAndInternal),
                    Accessibility.ProtectedOrInternal => isInternal || IsWithin(type, true) || places.Any(z => z.Accessibility == Accessibility.ProtectedOrInternal && DerivesFrom(z.Container, type.ContainingType)),
                    Accessibility.Public or Accessibility.NotApplicable => true,
                    _ => true,
                }
            );

            // Whether only code in the type's container sees the method, or for a protected type also code in what derives from it.
            bool IsWithin(INamedTypeSymbol type, bool isProtected, params Accessibility[] accessibilities) => places.Any(
                z => ( accessibilities.Length == 0 || accessibilities.Contains(z.Accessibility) )
                 && ( z.Accessibility == Accessibility.Private && ContainingTypes.SelfAndAround(z.Container).Any(container => isProtected ? DerivesFrom(container, type.ContainingType) : IsSame(container, type.ContainingType))
                  || isProtected && z.Accessibility is Accessibility.Protected or Accessibility.ProtectedAndInternal && DerivesFrom(z.Container, type.ContainingType) )
            );
        }

        static bool DerivesFrom(INamedTypeSymbol type, INamedTypeSymbol? other)
        {
            for (var current = type; current is { }; current = current.BaseType)
            {
                if (IsSame(current, other)) return true;
            }

            return false;
        }

        static bool IsSame(INamedTypeSymbol type, INamedTypeSymbol? other) => SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, other?.OriginalDefinition);

        static IEnumerable<INamedTypeSymbol> Named(ITypeSymbol type) => type switch
        {
            IArrayTypeSymbol array => Named(array.ElementType),
            INamedTypeSymbol named => ContainingTypes.SelfAndAround(named).SelectMany(static z => z.TypeArguments.SelectMany(Named).Prepend(z)),
            _ => [],
        };
    }

    // Any public member that is not rebuilt from metadata is reported (LPAD0002).
    private static void ReportNotCopied(List<DiagnosticInfo> diagnostics, INamedTypeSymbol target, AttributeData attribute, INamedTypeSymbol source)
    {
        var excluded = InheritFromMembers.Excluded(source, attribute);
        foreach (var member in source.GetMembers())
        {
            // Constructors, accessors, operators and nested types are not copied, the same as from syntax.
            if (member is not ( IPropertySymbol or IFieldSymbol or IEventSymbol or IMethodSymbol { MethodKind: MethodKind.Ordinary } )) continue;
            if (member is not { DeclaredAccessibility: Accessibility.Public, CanBeReferencedByName: true } || InheritFromMembers.IsCompilerGenerated(member) || excluded.Contains(member.Name)) continue;
            if (member is IPropertySymbol property && InheritFromMembers.IsCopiedFromMetadata(property) || member is IFieldSymbol field && InheritFromMembers.IsCopiedFromMetadata(field)) continue;
            diagnostics.Add(
                DiagnosticInfo.Create(GeneratorDiagnostics.MemberCannotBeCopiedFromMetadata, LocationInfo.From(attribute), member.Name, source.ToDisplayString(), target.ToDisplayString())
            );
        }
    }

    // A property or field with its type, attributes, required and init. Metadata has no initializer and no comment.
    private static string FromMetadata(Compilation compilation, INamedTypeSymbol target, ISymbol member, bool hasBase)
    {
        string[] attributes = [.. InheritFromMembers.AttributesOf(member).Where(z => IsCopied(compilation, z)).Select(AttributeText.Of)];
        var isOverride = member.IsOverride && hasBase;
        var start = ( attributes.Length == 0 ? "" : "[" + string.Join(", ", attributes) + "]\n" ) + "public " + ( isOverride ? "override " : InheritFromMembers.HidesBase(compilation, target, member.Name) ? "new " : "" );
        return member switch
        {
            IPropertySymbol property => start
                                      + ( property.IsRequired ? "required " : "" )
                                      + property.Type.FullyQualifiedNullable()
                                      + " "
                                      + property.Identifier()
                                      + " { "
                                      + AccessorAccessibility(target, property.GetMethod!)
                                      + "get; "
                                      + AccessorAccessibility(target, property.SetMethod!)
                                      + ( property.SetMethod!.IsInitOnly ? "init; }" : "set; }" ),
            IFieldSymbol field => start + ( field.IsRequired ? "required " : "" ) + field.Type.FullyQualifiedNullable() + " " + field.Identifier() + ";",
            _ => throw new InvalidOperationException("Only properties and fields are copied from metadata."),
        };
    }

    // The property is public, so a public accessor says nothing. Nothing derives from a sealed type.
    private static string AccessorAccessibility(INamedTypeSymbol target, IMethodSymbol accessor)
    {
        var accessibility = (accessor.DeclaredAccessibility, target.IsSealed && !accessor.IsOverride) switch
        {
            (Accessibility.Protected or Accessibility.ProtectedAndInternal, true) => Accessibility.Private,
            (Accessibility.ProtectedOrInternal, true) => Accessibility.Internal,
            var (declared, _) => declared,
        };
        return accessibility == Accessibility.Public ? "" : SyntaxFacts.GetText(accessibility) + " ";
    }

    private static bool IsCopied(Compilation compilation, AttributeData attribute) =>
        attribute.AttributeClass is { TypeKind: not TypeKind.Error } type
     // The compiler writes its own (nullable, required member, ...) again from the declaration.
     && type.ContainingNamespace.ToDisplayString() != "System.Runtime.CompilerServices"
     && type.Name is not ( "ExcludeFromGenerationAttribute" or "GenerationIgnoreAttribute" )
     && compilation.IsSymbolAccessibleWithin(type, compilation.Assembly)
     && attribute.ConstructorArguments.Concat(attribute.NamedArguments.Select(static z => z.Value)).All(z => CanWrite(compilation, z));

    private static bool CanWrite(Compilation compilation, TypedConstant value) => value.Kind switch
    {
        TypedConstantKind.Error => false,
        TypedConstantKind.Array => value.IsNull || value.Values.All(z => CanWrite(compilation, z)),
        TypedConstantKind.Type => value.Value is not INamedTypeSymbol type || compilation.IsSymbolAccessibleWithin(type, compilation.Assembly),
        TypedConstantKind.Primitive or TypedConstantKind.Enum => true,
        _ => true,
    };
}
