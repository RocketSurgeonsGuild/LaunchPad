using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Rocket.Surgery.LaunchPad.Analyzers;

/// <summary>
///     A generator that is used to copy properties, fields and methods from one type onto another.
/// </summary>
[Generator]
public sealed class GraphqlOptionalPropertyTrackingGenerator : IIncrementalGenerator
{
    /// <summary>What the generated part of a declaration needs, read from its symbols: text and flags only, compared by value.</summary>
    private sealed record OptionalsModel(
        string HintName,
        GeneratedFileFrame Frame,
        string Declaration,
        string CreatedType,
        string Construction,
        EquatableArray<string> Members,
        EquatableArray<string> Existing,
        EquatableArray<OptionalChange> Changes,
        bool TargetIsRecord
    );

    /// <summary>An optional value applied in <c>Create()</c>: its name and the value it sets.</summary>
    private sealed record OptionalChange(string Name, string Value);

    private static Reading<OptionalsModel>? Read(TypeDeclarationSyntax declaration, INamedTypeSymbol symbol, INamedTypeSymbol targetSymbol, Compilation compilation)
    {
        if (!declaration.Modifiers.Any(z => z.IsKind(SyntaxKind.PartialKeyword)))
        {
            return Readings.Refused<OptionalsModel>(DiagnosticInfo.Create(GeneratorDiagnostics.MustBePartial, LocationInfo.From(declaration.Identifier.GetLocation()), symbol.MetadataName()));
        }

        var isRecord = declaration is RecordDeclarationSyntax;
        // A struct is changed with `with` like a record. Roslyn can't tell a record struct from metadata (IsRecord is false for one in another
        // assembly), so any struct counts, and the input can be a record or a class.
        var targetIsRecord = targetSymbol.IsRecord || targetSymbol.IsValueType;

        if (!targetSymbol.IsValueType && targetSymbol.IsRecord != isRecord)
        {
            return Readings.Refused<OptionalsModel>(
                DiagnosticInfo.Create(
                    GeneratorDiagnostics.ParameterMustBeSameTypeOfObject,
                    LocationInfo.From(declaration.Keyword.GetLocation()),
                    symbol.MetadataName(),
                    targetSymbol.IsRecord ? "record" : "class"
                )
            );
        }

        if (TrackingInterfaces.PropertyTrackingTarget(targetSymbol) is not { } propertyTrackingSymbol) return null;

        var excludedProperties = InheritFromMembers.Excluded(targetSymbol).Concat(InheritFromMembers.Excluded(propertyTrackingSymbol)).ToImmutableHashSet();
        var symbolMemberNames = symbol.MemberNames.ToImmutableHashSet(StringComparer.OrdinalIgnoreCase);
        var targetSymbolInheritedMembers = InheritFromMembers.SettableProperties(compilation, targetSymbol);
        var propertyTrackingSymbolInheritedMembers = InheritFromMembers.SettableProperties(compilation, propertyTrackingSymbol);
        var memberNamesSet = targetSymbol
                            .MemberNames
                            .Concat(targetSymbolInheritedMembers.Select(z => z.Name))
                            .Concat(propertyTrackingSymbol.MemberNames)
                            .Concat(propertyTrackingSymbolInheritedMembers.Select(z => z.Name))
                            .Except(excludedProperties)
                            .ToImmutableHashSet(StringComparer.OrdinalIgnoreCase);

        var existingMembers = targetSymbol
                             .SettableProperties()
                             .Where(z => symbolMemberNames.Contains(z.Name))
                             .ToImmutableArray();

        var targetMembers = Enumerable
                           .Empty<IPropertySymbol>()
                           .Concat(targetSymbol.SettableProperties())
                           .Concat(targetSymbolInheritedMembers)
                           .Concat(propertyTrackingSymbol.SettableProperties())
                           .Concat(propertyTrackingSymbolInheritedMembers);
        var missingProperties = targetSymbol
                               .SettableProperties()
                               .Where(z => !symbolMemberNames.Contains(z.Name))
                               .Where(
                                    z => z.Type is not INamedTypeSymbol
                                    {
                                        Name: "Assigned",
                                        ContainingAssembly.Name: "Rocket.Surgery.LaunchPad.Foundation",
                                    }
                                );

        var writeableProperties = targetMembers
                                 .Where(z => !symbolMemberNames.Contains(z.Name))
                                 .Where(z => targetIsRecord || z is { SetMethod.IsInitOnly: false, GetMethod.IsReadOnly: false, })
                                 .ToImmutableArray();

        var constructor = targetSymbol
                         .Constructors
                         .Where(z => !z.Parameters.Any(x => SymbolEqualityComparer.Default.Equals(x.Type, targetSymbol)))
                         .Where(z => !z.IsImplicitlyDeclared)
                         .OrderByDescending(z => z.Parameters.Length)
                         .FirstOrDefault();

        missingProperties = missingProperties
                           .DistinctBy(z => z.Name)
                           .ToImmutableArray();
        existingMembers = [.. existingMembers
                         .Concat(missingProperties)
                         .DistinctBy(z => z.Name)];
        writeableProperties = [.. writeableProperties
                             .Except(
                                  writeableProperties.Join(
                                      existingMembers,
                                      z => z.Name,
                                      z => z.Name,
                                      (propertySymbol, symbol1) => propertySymbol,
                                      StringComparer.OrdinalIgnoreCase
                                  )
                              )
                             .DistinctBy(z => z.Name)];
        existingMembers = [.. existingMembers
                         .Except(
                              existingMembers
                                 .Join(
                                      constructor?.Parameters ?? [],
                                      z => z.Name,
                                      z => z.Name,
                                      (a, _) => a,
                                      StringComparer.OrdinalIgnoreCase
                                  )
                          )];

        var arguments = constructor is null
            ? ""
            : string.Join(", ", constructor.Parameters.Select(z => memberNamesSet.TryGetValue(z.Name, out var name) ? name : z.Name));

        var namespaces = new HashSet<string>();
        var members = new List<string>();
        foreach (var propertySymbol in missingProperties)
        {
            var propertyType = propertySymbol.Type is INamedTypeSymbol
            {
                Name: "Assigned", ContainingAssembly.Name: "Rocket.Surgery.LaunchPad.Foundation",
            } namedTypeSymbol
                ? namedTypeSymbol.TypeArguments[0]
                : propertySymbol.Type;
            var isOwnType = SymbolEqualityComparer.Default.Equals(propertyType, propertySymbol.Type);
            var typeName = OptionalType(propertyType, nullableValue: !isOwnType);

            addNamespacesFromPropertyType(namespaces, propertyType);
            members.Add("public " + ( isOwnType ? typeName : "HotChocolate.Optional<" + typeName + ">" ) + " " + propertySymbol.Name + " { get; set; }");
        }

        var changes = new List<OptionalChange>();
        foreach (var propertySymbol in writeableProperties)
        {
            if (excludedProperties.Contains(propertySymbol.Name)) continue;
            var propertyType = propertySymbol.Type is INamedTypeSymbol
            {
                Name: "Assigned", ContainingAssembly.Name: "Rocket.Surgery.LaunchPad.Foundation",
            } namedTypeSymbol
                ? namedTypeSymbol.TypeArguments[0]
                : propertySymbol.Type;
            var type = OptionalType(propertyType, nullableValue: true);

            addNamespacesFromPropertyType(namespaces, propertyType);
            members.Add("public HotChocolate.Optional<" + type + "> " + propertySymbol.Name + " { get; set; }");
            changes.Add(
                new(
                    propertySymbol.Name,
                    propertySymbol.NullableAnnotation == NullableAnnotation.NotAnnotated && propertySymbol.Type.TypeKind == TypeKind.Struct
                        ? propertySymbol.Name + ".Value ?? default"
                        : propertySymbol.Name + ".Value"
                )
            );
        }

        var diagnostics = new List<DiagnosticInfo>();
        var frame = GeneratedFileFrame.Read(declaration, symbol, namespaces, diagnostics);
        var model = new OptionalsModel(
            HintNames.Of(symbol, declaration, "Optionals"),
            frame,
            GeneratedFileFrame.Modifiers(declaration.Modifiers) + ( isRecord ? "record " : "class " ) + declaration.Identifier.Text,
            targetSymbol.ToDisplayString(NullableFlowState.NotNull, SymbolDisplayFormat.FullyQualifiedFormat),
            "new " + targetSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) + "(" + arguments + ")",
            members.ToEquatableArray(),
            existingMembers.Select(z => z.Name + " = " + z.Name).ToEquatableArray(),
            changes.ToEquatableArray(),
            targetIsRecord
        );
        return new(model, diagnostics.ToEquatableArray());

        // A struct or enum is made nullable where an optional value may be absent, unless it already is.
        static string OptionalType(ITypeSymbol type, bool nullableValue)
        {
            var name = type.ToDisplayString(NullableFlowState.MaybeNull, SymbolDisplayFormat.MinimallyQualifiedFormat);
            return nullableValue && type is { TypeKind: TypeKind.Struct or TypeKind.Enum, } && !name.EndsWith("?", StringComparison.Ordinal) ? name + "?" : name;
        }

        static void addNamespacesFromPropertyType(HashSet<string> namespaces, ITypeSymbol symbol)
        {
            if (symbol.ContainingNamespace is { IsGlobalNamespace: false } @namespace) namespaces.Add(@namespace.ToDisplayString());
            if (symbol is not INamedTypeSymbol { IsGenericType: true, } namedTypeSymbol) return;
            foreach (var genericType in namedTypeSymbol.TypeArguments)
            {
                addNamespacesFromPropertyType(namespaces, genericType);
            }
        }
    }

    // The text of the part: written only when the model changed, in the output step.
    private static string Render(OptionalsModel model)
    {
        var writer = new SourceWriter(GeneratedFileFrame.EndOfLine);
        writer.OpenFile(model.Frame);
        writer.Line(Helpers.CompilerGeneratedText);
        writer.Line(model.Declaration);
        writer.Open();
        foreach (var member in model.Members)
        {
            writer.Line(Helpers.CompilerAttributesText);
            writer.Line(member);
            writer.Line();
        }

        writer.Line(Helpers.CompilerAttributesText);
        writer.Line("public " + model.CreatedType + " Create()");
        writer.Open();
        writer.Line("var value = " + model.Construction);
        writer.Initializer([.. model.Existing], ";");
        foreach (var (name, value) in model.Changes)
        {
            writer.Line("if (" + name + ".HasValue)");
            writer.Open();
            if (model.TargetIsRecord)
            {
                writer.Line("value = value with");
                writer.Initializer([name + " = " + value], ";");
            }
            else
            {
                writer.Line("value." + name + " = " + value + ";");
            }

            writer.Close();
            writer.Line();
        }

        writer.Line("return value;");
        writer.Close();
        writer.Close();
        writer.CloseFile(model.Frame);
        return writer.ToString();
    }

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var readings = context
                      .SyntaxProvider
                      .CreateSyntaxProvider(
                           // Any base list: the interface can be written with its namespace, or be behind an alias of any name, in another file too.
                           static (node, _) => node is ClassDeclarationSyntax { BaseList: { } } or RecordDeclarationSyntax { BaseList: { } },
                           static (syntaxContext, cancellationToken) => Read(syntaxContext, cancellationToken)
                       )
                      .WithTrackingName("OptionalTracking");

        // Only an edit that changes a model reaches here: the text is written then, not on every keystroke.
        context.RegisterOutputs(
            readings,
            "OptionalTrackingModels",
            static (output, model) => output.AddSource(model.HintName, Microsoft.CodeAnalysis.Text.SourceText.From(Render(model), System.Text.Encoding.UTF8))
        );
    }

    // The transform reads the symbols into a model; the pipeline carries only that model and the diagnostics.
    private static Reading<OptionalsModel>? Read(GeneratorSyntaxContext syntaxContext, CancellationToken cancellationToken)
    {
        var syntax = (TypeDeclarationSyntax)syntaxContext.Node;
        if (syntaxContext.SemanticModel.GetDeclaredSymbol(syntax, cancellationToken) is not { } symbol) return null;

        // Another part of the type with a base list of its own doesn't get the members a second time.
        return TrackingInterfaces.OptionalTrackingTarget(symbol) is not { } targetSymbol
            || !TrackingInterfaces.IsDeclaredOn(syntax, syntaxContext.SemanticModel, TrackingInterfaces.IsOptionalTracking, cancellationToken)
            ? null
            : Read(syntax, symbol, targetSymbol, syntaxContext.SemanticModel.Compilation);
    }
}
