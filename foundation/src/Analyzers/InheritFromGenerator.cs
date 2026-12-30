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
        if (Disabled(compilation, target, sources) is { Length: > 0 } disabled) writer.Line("#pragma warning disable " + string.Join(", ", disabled));
        foreach (var import in imports) writer.Line(import);
        if (imports.Length > 0) writer.Line();
        if (!target.ContainingNamespace.IsGlobalNamespace) writer.Open("namespace " + target.ContainingNamespace.ToDisplayString());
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

    // Methods and members an interface declares for itself can't be copied from metadata. One the attribute excludes is for the target to write, as the
    // compiler says.
    private static bool CanImplement(Compilation compilation, INamedTypeSymbol target, AttributeData attribute, INamedTypeSymbol source, INamedTypeSymbol type)
    {
        // An interface has nothing for the members of those it extends.
        if (source.TypeKind != TypeKind.Interface && !InheritFromMembers.IsFromOtherAssembly(target, source)) return true;
        var excluded = InheritFromMembers.Excluded(source, attribute);
        var copied = InheritFromMembers.Copied(compilation, target, attribute);
        var @base = InheritFromMembers.AddedBase(compilation, target) ?? target.BaseType;
        return new[] { type }
              .Concat(type.AllInterfaces)
              .SelectMany(static z => z.GetMembers())
              .Where(static z => z.IsAbstract && z is IPropertySymbol or IEventSymbol or IMethodSymbol { AssociatedSymbol: null })
              .All(
                   member => excluded.Contains(member.Name)
                          || target.FindImplementationForInterfaceMember(member) is { }
                          || source.TypeKind != TypeKind.Interface && source.FindImplementationForInterfaceMember(member) is not { }
                          || source.FindImplementationForInterfaceMember(member) is { } implementation && IsThere(implementation)
                          || target.GetMembers().Any(z => z.Name == member.Name || z.Name.EndsWith("." + member.Name, StringComparison.Ordinal))
               );

        bool IsThere(ISymbol implementation) => copied.Contains(implementation, SymbolEqualityComparer.Default)
                                             || implementation.ContainingType.TypeKind == TypeKind.Interface
                                             || @base is { } && compilation.HasImplicitConversion(@base, implementation.ContainingType);
    }

    // The warnings the file of the source turns off before or in a member that is copied: they would be back in the generated file.
    private static string[] Disabled(Compilation compilation, INamedTypeSymbol target, List<(AttributeData Attribute, INamedTypeSymbol Source)> sources)
    {
        return
        [
            .. sources
              .SelectMany(z => CopiedDeclarations(compilation, target, z.Attribute, z.Source))
              .Where(static member => member.SyntaxTree.GetRoot().ContainsDirectives)
              .GroupBy(static member => member.SyntaxTree)
              .SelectMany(static file => Before(file.Key.GetRoot(), file.Max(static member => member.Span.End)))
              .Distinct(StringComparer.Ordinal),
        ];

        static IEnumerable<string> Before(SyntaxNode root, int position)
        {
            for (var directive = root.GetFirstDirective(); directive is { } && directive.SpanStart < position; directive = directive.GetNextDirective())
            {
                if (directive is not PragmaWarningDirectiveTriviaSyntax { IsActive: true } pragma || !pragma.DisableOrRestoreKeyword.IsKind(SyntaxKind.DisableKeyword)) continue;
                foreach (var code in pragma.ErrorCodes) yield return code is LiteralExpressionSyntax number ? "CS" + number.Token.ValueText.PadLeft(4, '0') : code.ToString();
            }
        }
    }

    // The declarations one attribute copies as they are written, from a type of the same project.
    private static ImmutableArray<MemberDeclarationSyntax> CopiedDeclarations(Compilation compilation, INamedTypeSymbol target, AttributeData attribute, INamedTypeSymbol source) =>
        InheritFromMembers.IsFromOtherAssembly(target, source) || compilation.HasImplicitConversion(target, source) ? [] : InheritFromMembers.Declarations(compilation, target, source, attribute);

    // What the copied code finds without naming it, and what can't be named in full yet: the namespaces the file of the source imports, and those the
    // source is in where they have extension methods. Every type that is found is named in full.
    private static IEnumerable<string> Imports(Compilation compilation, INamedTypeSymbol target, AttributeData attribute, INamedTypeSymbol source)
    {
        var members = CopiedDeclarations(compilation, target, attribute, source).Where(member => CopiedDeclaration.NeedsImports(member, compilation)).ToArray();
        if (members.Length == 0) yield break;
        var isAllFound = members.All(member => member.DescendantNodes().OfType<SimpleNameSyntax>().All(name => !CopiedDeclaration.IsNotFound(name, compilation.GetSemanticModel(member.SyntaxTree))));
        for (var space = compilation.GetCompilationNamespace(source.ContainingNamespace); space is { IsGlobalNamespace: false }; space = space.ContainingNamespace)
        {
            if (!isAllFound || space.GetTypeMembers().Any(static z => z.MightContainExtensionMethods)) yield return "using " + space.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) + ";";
        }

        var directives = members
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
            foreach (var member in members) writer.Line(FromMetadata(compilation, member, hasBase));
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
        if (target.IsStatic || !target.IsRecord && ( target.IsAbstract || !target.InstanceConstructors.Any(InheritFromMembers.NeedsNoArguments) )) return;
        var self = ContainingTypes.SelfReference(target);
        writer.Line(AccessibilityOfWith(target, source) + " " + self + " With(" + source.FullyQualifiedNullable() + " value) => " + ( target.IsRecord ? "this with" : "new " + self ));
        writer.Initializer(
            [
                .. target.IsRecord ? [] : InheritFromMembers.Kept(compilation, target, attribute).Select(static z => z.Identifier() + " = this." + z.Identifier()),
                .. InheritFromMembers.Taken(compilation, target, attribute).Select(static z => z.Identifier() + " = value." + z.Identifier()),
            ],
            ";"
        );
    }

    // A method can't be seen where the type of its parameter can't: each type that is named has to be as visible as one of those the method is in.
    private static string AccessibilityOfWith(INamedTypeSymbol target, INamedTypeSymbol source)
    {
        var places = ContainingTypes.SelfAndAround(target).Select(static z => (z.DeclaredAccessibility, z.ContainingType)).ToArray();
        var named = Named(source).ToArray();
        return named.All(type => IsVisible(type, false)) ? "public" : named.All(type => IsVisible(type, true)) ? "internal" : "private";

        bool IsVisible(INamedTypeSymbol type, bool isInternal) =>
            type.DeclaredAccessibility == Accessibility.Public
         || ( isInternal || places.Any(static z => z.DeclaredAccessibility is Accessibility.Internal or Accessibility.ProtectedAndInternal || z is { DeclaredAccessibility: Accessibility.Private }) )
         && type.DeclaredAccessibility is Accessibility.Internal or Accessibility.ProtectedOrInternal
         || places.Any(z => IsSameContainer(z.ContainingType, type.ContainingType) && ( z.DeclaredAccessibility == type.DeclaredAccessibility || z.DeclaredAccessibility == Accessibility.Private || z.DeclaredAccessibility == Accessibility.ProtectedAndInternal && type.DeclaredAccessibility != Accessibility.Private || z.DeclaredAccessibility == Accessibility.Protected && type.DeclaredAccessibility == Accessibility.ProtectedOrInternal ))
         // The method is in it too.
         || ContainingTypes.SelfAndAround(target).Any(z => SymbolEqualityComparer.Default.Equals(z, type.OriginalDefinition));

        static bool IsSameContainer(INamedTypeSymbol? one, INamedTypeSymbol? other) => one is { } && SymbolEqualityComparer.Default.Equals(one.OriginalDefinition, other?.OriginalDefinition);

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
    private static string FromMetadata(Compilation compilation, ISymbol member, bool hasBase)
    {
        string[] attributes = [.. member.GetAttributes().Where(z => IsCopied(compilation, z)).Select(AttributeText.Of)];
        var lines = attributes.Length == 0 ? "" : "[" + string.Join(", ", attributes) + "]\n";
        return member switch
        {
            IPropertySymbol property => lines
                                      + "public "
                                      + ( property.IsOverride && hasBase ? "override " : "" )
                                      + ( property.IsRequired ? "required " : "" )
                                      + property.Type.FullyQualifiedNullable()
                                      + " "
                                      + property.Identifier()
                                      + " { "
                                      + AccessorAccessibility(property.GetMethod!)
                                      + "get; "
                                      + AccessorAccessibility(property.SetMethod!)
                                      + ( property.SetMethod!.IsInitOnly ? "init; }" : "set; }" ),
            IFieldSymbol field => lines + "public " + ( field.IsRequired ? "required " : "" ) + field.Type.FullyQualifiedNullable() + " " + field.Identifier() + ";",
            _ => throw new InvalidOperationException("Only properties and fields are copied from metadata."),
        };
    }

    // The property is public, so a public accessor says nothing.
    private static string AccessorAccessibility(IMethodSymbol accessor) =>
        accessor.DeclaredAccessibility == Accessibility.Public ? "" : SyntaxFacts.GetText(accessor.DeclaredAccessibility) + " ";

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
