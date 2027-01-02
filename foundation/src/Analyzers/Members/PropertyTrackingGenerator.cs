using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.LaunchPad.Analyzers.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Members;

/// <summary>
///     Fills in each partial class or record that implements <c>IPropertyTracking&lt;T&gt;</c>: an <c>Assigned&lt;T&gt;</c> property for each
///     property of the request that can be changed, <c>ApplyChanges</c>, <c>ResetChanges</c>, <c>GetChangedState</c> and <c>TrackChanges</c>.
/// </summary>
[Generator]
public sealed class PropertyTrackingGenerator : IIncrementalGenerator
{
    /// <summary>What the generated part of a declaration needs, read from its symbols: text and flags only, compared by value.</summary>
    private sealed record TrackingModel(
        string HintName,
        GeneratedFileFrame Frame,
        UnknownTypeImports Imports,
        bool IsStruct,
        bool IsReadOnly,
        bool IsRecord,
        string Target,
        string Name,
        string TrackedType,
        EquatableArray<string> CreateParameters,
        EquatableArray<string> ConstructorArguments,
        EquatableArray<string> CreateInitializer,
        EquatableArray<TrackedProperty> Tracked
    );

    /// <summary>
    ///     A tracking property: its name, how a method that has a parameter <c>state</c> reads it, its <c>Assigned&lt;T&gt;</c> type and the type
    ///     its JSON converter is closed over.
    /// </summary>
    private sealed record TrackedProperty(string Name, string Read, string Assigned, string Converter);

    private static Reading<TrackingModel> Read(TypeDeclarationSyntax declaration, INamedTypeSymbol symbol, INamedTypeSymbol targetSymbol, Compilation compilation)
    {
        if (!declaration.Modifiers.Any(z => z.IsKind(SyntaxKind.PartialKeyword)))
        {
            return Readings.Refused<TrackingModel>(DiagnosticInfo.Create(GeneratorDiagnostics.MustBePartial, LocationInfo.From(declaration.Identifier.GetLocation()), symbol.ToDisplayString()));
        }

        var isRecord = declaration is RecordDeclarationSyntax;

        if (targetSymbol.IsRecord != isRecord)
        {
            return Readings.Refused<TrackingModel>(
                DiagnosticInfo.Create(
                    GeneratorDiagnostics.ParameterMustBeSameTypeOfObject,
                    LocationInfo.From(declaration.Keyword.GetLocation()),
                    symbol.ToDisplayString(),
                    targetSymbol.IsRecord ? "record" : "class"
                )
            );
        }

        // A record struct gets a record struct part. A readonly one can't change after it's made: its tracking properties are init only, and
        // resetting the changes makes a copy instead of changing it.
        var isStruct = declaration is RecordDeclarationSyntax record && record.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword);
        var isReadOnly = isStruct && symbol.IsReadOnly;
        var excludedProperties = InheritFromMembers.Excluded(targetSymbol).ToImmutableHashSet(StringComparer.OrdinalIgnoreCase);
        var inheritedMembers = InheritFromMembers.SettableProperties(compilation, targetSymbol);
        var ownInheritedMembers = InheritFromMembers.SettableProperties(compilation, symbol);
        var symbolMemberNames = symbol.MemberNames.Concat(ownInheritedMembers.Select(static z => z.Name)).Except(excludedProperties).ToImmutableHashSet(StringComparer.OrdinalIgnoreCase);
        var targetSymbolMemberNames =
            targetSymbol.MemberNames.Except(excludedProperties).ToImmutableHashSet(StringComparer.OrdinalIgnoreCase);
        var targetSymbolInheritedMemberNames =
            targetSymbolMemberNames
               .Concat(inheritedMembers.Select(z => z.Name))
               .Except(excludedProperties)
               .ToImmutableHashSet(StringComparer.OrdinalIgnoreCase);

        var writeableProperties = TrackedMembers.Of(compilation, symbol, targetSymbol);

        var constructor = symbol
                         .Constructors
                         .Where(z => !z.Parameters.Any(x => SymbolEqualityComparer.Default.Equals(x.Type, targetSymbol)))
                         .Where(z => !z.Parameters.Any(x => SymbolEqualityComparer.Default.Equals(x.Type, symbol)))
                         .OrderByDescending(z => z.Parameters.Length)
                         .FirstOrDefault();

        var existingMembers = targetSymbol
                             .SettableProperties()
                             .Where(z => symbolMemberNames.Contains(z.Name))
                             .Except(writeableProperties)
                             .ToArray();
        var missingMembers = symbol
                            .SettableProperties()
                            .Concat(ownInheritedMembers)
                            .Where(z => !targetSymbolMemberNames.Contains(z.Name))
                            .Except(writeableProperties)
                            .ToArray();

        var constructorParams = constructor?.Parameters.Select(z => z.Name).ToImmutableHashSet(StringComparer.OrdinalIgnoreCase) ?? [];
        var target = targetSymbol.WithNullableAnnotation(NullableAnnotation.NotAnnotated).FullyQualifiedNullable();

        // TrackChanges(value, …): what the value doesn't have is a parameter, of the constructor's or of a member the type declares itself.
        var parameters = ( constructor?.Parameters ?? [] )
                        .Where(param => !missingMembers.Any(z => z.Name.Equals(param.Name, StringComparison.OrdinalIgnoreCase)))
                        .Where(param => !targetSymbolInheritedMemberNames.Contains(param.Name))
                        .Select(static param => (param.Type, Name: Parameter(param.Name)))
                        .Concat(missingMembers.Select(static z => (z.Type, Name: Parameter(z.Name))))
                        .ToArray();
        var value = "value";
        while (parameters.Any(z => z.Name == value)) value = "_" + value;
        string[] createParameters = [target + " " + value, .. parameters.Select(static z => z.Type.FullyQualifiedNullable() + " " + z.Name)];
        var constructorArguments = ( constructor?.Parameters ?? [] ).Select(
            param => targetSymbolInheritedMemberNames.TryGetValue(param.Name, out var name) ? value + "." + Identifiers.Escape(name) : Parameter(param.Name)
        );

        var createInitializer = new List<string>();
        createInitializer.AddRange(existingMembers.Where(z => !constructorParams.Contains(z.Name)).Select(z => z.Identifier() + " = " + value + "." + z.Identifier()));
        createInitializer.AddRange(missingMembers.Where(z => !constructorParams.Contains(z.Name)).Select(static z => z.Identifier() + " = " + Parameter(z.Name)));

        var tracked = new List<TrackedProperty>(writeableProperties.Length);
        foreach (var property in writeableProperties)
        {
            var name = property.Identifier();
            var assigned = "global::Rocket.Surgery.LaunchPad.Foundation.Assigned<" + property.Type.FullyQualifiedNullable() + ">";
            // typeof can't name a nullable reference type, so the converter is closed over the type without its annotation. An attribute can't name a
            // type parameter either: System.Text.Json closes the converter over the type argument of the property then.
            var converter = HasTypeParameter(property.Type) ? "" : property.Type.WithNullableAnnotation(NullableAnnotation.NotAnnotated).FullyQualified();
            tracked.Add(new(name, name == "state" ? "this." + name : name, assigned, converter));
            createInitializer.Add(name + " = " + assigned + ".Empty(" + value + "." + name + ")");
        }

        var diagnostics = new List<DiagnosticInfo>();
        var model = new TrackingModel(
            HintNames.Of(symbol, declaration, "PropertyTracking"),
            GeneratedFileFrame.Read(symbol, declaration, !GeneratedFileFrame.HasPartOfAttribute(symbol), diagnostics),
            FileImports.OfUnknownTypes(compilation, symbol, [.. writeableProperties, .. missingMembers, .. constructor?.Parameters ?? []], (targetSymbol, symbol)),
            isStruct,
            isReadOnly,
            isRecord,
            target,
            ContainingTypes.SelfReference(symbol),
            symbol.FullyQualified(),
            createParameters.ToEquatableArray(),
            constructorArguments.ToEquatableArray(),
            createInitializer.ToEquatableArray(),
            tracked.ToEquatableArray()
        );
        return new(model, diagnostics.ToEquatableArray());
    }

    private static string Parameter(string name) => Identifiers.Escape(Helpers.Camelize(name));

    private static bool HasTypeParameter(ITypeSymbol type) => type switch
    {
        ITypeParameterSymbol => true,
        IArrayTypeSymbol array => HasTypeParameter(array.ElementType),
        INamedTypeSymbol named => named.TypeArguments.Any(HasTypeParameter) || named.ContainingType is { } containing && HasTypeParameter(containing),
        _ => false,
    };

    // The text of the part: written only when the model changed, in the output step.
    private static string Render(TrackingModel model)
    {
        var (isStruct, isReadOnly, isRecord, target) = (model.IsStruct, model.IsReadOnly, model.IsRecord, model.Target);
        var writer = new SourceWriter(GeneratedFileFrame.EndOfLine);
        // the tracking properties' fields are in this part and the type's own in the other: no field order between them (CS0282)
        writer.OpenFile(model.Frame, model.Imports.Header, model.Imports.Namespace, isStruct ? "[global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Auto)]" : null);

        // the compiler attributes go first, before an attribute a member already has (the JSON converter of a tracking property)
        foreach (var (name, _, assigned, converter) in model.Tracked)
        {
            writer.Line(Helpers.CompilerAttributesText);
            writer.Line("[global::System.Text.Json.Serialization.JsonConverter(typeof(global::Rocket.Surgery.LaunchPad.Foundation.AssignedJsonConverter<" + converter + ">))]");
            // A struct has no initializers without a constructor, and default(T) skips them anyway: an unset property reads as unassigned.
            writer.Line(
                isStruct
                    ? "public " + assigned + " " + name + " { get => field ?? " + assigned + ".Empty(default); " + ( isReadOnly ? "init" : "set" ) + "; }"
                    : "public " + assigned + " " + name + " { get; set; } = " + assigned + ".Empty(default);"
            );
            writer.Line();
        }

        writer.Line(Helpers.CompilerAttributesText);
        writer.Line("public record Changes");
        writer.Open();
        foreach (var property in model.Tracked) writer.Line("public bool " + property.Name + " { get; init; }");
        writer.Close();
        writer.Line();

        writer.Line(Helpers.CompilerAttributesText);
        writer.Line("public Changes GetChangedState()");
        writer.Open();
        writer.Line("return new Changes()");
        writer.Initializer([.. model.Tracked.Select(z => z.Name + " = " + z.Name + ".HasValue")], ";");
        writer.Close();
        writer.Line();

        writer.Line(Helpers.CompilerAttributesText);
        writer.Line("public " + target + " ApplyChanges(" + target + " state)");
        writer.Open();
        foreach (var property in model.Tracked)
        {
            writer.Line("if (" + property.Read + ".HasValue)");
            writer.Open();
            if (isRecord)
            {
                writer.Line("state = state with");
                writer.Initializer([property.Name + " = " + property.Read + "!"], ";");
            }
            else
            {
                writer.Line("state." + property.Name + " = " + property.Read + "!;");
            }

            writer.Close();
            writer.Line();
        }

        if (!isReadOnly) writer.Line("ResetChanges();");
        writer.Line("return state;");
        writer.Close();
        writer.Line();

        writer.Line(Helpers.CompilerAttributesText);
        writer.Line("public " + model.Name + " ResetChanges()");
        writer.Open();
        if (isReadOnly)
        {
            writer.Line("return this with");
            writer.Initializer([.. model.Tracked.Select(z => z.Name + " = " + z.Assigned + ".Empty(" + z.Name + ")")], ";");
        }
        else
        {
            foreach (var (name, _, assigned, _) in model.Tracked) writer.Line(name + " = " + assigned + ".Empty(" + name + ");");
            writer.Line("return this;");
        }

        writer.Close();
        writer.Line();

        writer.Line(Helpers.CompilerAttributesText);
        writer.Line("void global::Rocket.Surgery.LaunchPad.Foundation.IPropertyTracking<" + target + ">.ResetChanges()");
        writer.Open();
        // a readonly struct can't be reset in place: ResetChanges() returns the reset copy instead
        if (!isReadOnly) writer.Line("ResetChanges();");
        writer.Close();
        writer.Line();

        writer.Line(Helpers.CompilerAttributesText);
        writer.Line(
            "public static " + model.TrackedType + " TrackChanges(" + string.Join(", ", model.CreateParameters) + ") => new " + model.TrackedType + "(" + string.Join(", ", model.ConstructorArguments) + ")"
        );
        writer.Initializer([.. model.CreateInitializer], ";");
        writer.CloseFile(model.Frame);
        return writer.ToString();
    }

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var readings = context
                      .SyntaxProvider
                      .CreateDeclarationProvider(
                           // Any base list: the interface can be written with its namespace, or be behind an alias of any name, in another file too.
                           static (node, _) => IsCandidate(node) && node.Has(Feature.Members),
                           static (syntaxContext, cancellationToken) => Read((TypeDeclarationSyntax)syntaxContext.Node, syntaxContext.SemanticModel, cancellationToken)
                       )
                      .WithTrackingName("PropertyTracking");

        // Only an edit that changes a model reaches here: the text is written then, not on every keystroke.
        context.RegisterOutputs(
            readings,
            "PropertyTrackingModels",
            static (output, model) => output.AddSource(model.HintName, Microsoft.CodeAnalysis.Text.SourceText.From(Render(model), System.Text.Encoding.UTF8))
        );
    }

    /// <summary>
    ///     The text of the parts this generator writes for a type of the compilation, for a generator that has to read what they declare: one
    ///     generator can't see what another writes.
    /// </summary>
    internal static IEnumerable<string> PartsOf(INamedTypeSymbol type, Compilation compilation, CancellationToken cancellationToken)
    {
        foreach (var reference in type.DeclaringSyntaxReferences)
        {
            if (reference.GetSyntax(cancellationToken) is not TypeDeclarationSyntax { } declaration || !IsCandidate(declaration)) continue;
            if (Read(declaration, compilation.GetSemanticModel(declaration.SyntaxTree), cancellationToken) is { Model: { } model }) yield return Render(model);
        }
    }

    private static bool IsCandidate(SyntaxNode node) => node is ClassDeclarationSyntax { BaseList: { } } or RecordDeclarationSyntax { BaseList: { } };

    // The transform reads the symbols into a model; the pipeline carries only that model and the diagnostics.
    private static Reading<TrackingModel>? Read(TypeDeclarationSyntax syntax, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        if (semanticModel.GetDeclaredSymbol(syntax, cancellationToken) is not { } symbol) return null;

        // Another part of the type with a base list of its own doesn't get the members a second time.
        return TrackingInterfaces.PropertyTrackingTarget(symbol) is not { } targetSymbol
            || !TrackingInterfaces.IsDeclaredOn(syntax, semanticModel, TrackingInterfaces.IsPropertyTracking, cancellationToken)
            ? null
            : Read(syntax, symbol, targetSymbol, semanticModel.Compilation);
    }
}
