using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.LaunchPad.Analyzers.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Members;

/// <summary>
///     Fills in each partial class or record that implements <c>IOptionalTracking&lt;T&gt;</c>, the GraphQL input of a type that tracks changes: an
///     <c>Optional&lt;T&gt;</c> property for each tracked one, and <c>Create</c>, which makes the tracking type with the values that were sent.
/// </summary>
[Generator]
public sealed class GraphqlOptionalPropertyTrackingGenerator : IIncrementalGenerator
{
    /// <summary>What the generated part of a declaration needs, read from its symbols: text and flags only, compared by value.</summary>
    private sealed record OptionalsModel(
        string HintName,
        GeneratedFileFrame Frame,
        UnknownTypeImports Imports,
        bool HasLayout,
        string CreatedType,
        string Construction,
        EquatableArray<string> Members,
        EquatableArray<string> Existing,
        EquatableArray<OptionalChange> Changes,
        bool TargetIsRecord
    );

    /// <summary>An optional value applied in <c>Create()</c>: its name, how that method, which has a variable <c>value</c>, reads it, and what it sets.</summary>
    private sealed record OptionalChange(string Name, string Read, string Value);

    private static Reading<OptionalsModel>? Read(TypeDeclarationSyntax declaration, INamedTypeSymbol symbol, INamedTypeSymbol targetSymbol, Compilation compilation)
    {
        if (!declaration.Modifiers.Any(z => z.IsKind(SyntaxKind.PartialKeyword)))
        {
            return Readings.Refused<OptionalsModel>(DiagnosticInfo.Create(GeneratorDiagnostics.MustBePartial, LocationInfo.From(declaration.Identifier.GetLocation()), symbol.ToDisplayString()));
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
                    symbol.ToDisplayString(),
                    targetSymbol.IsRecord ? "record" : "class"
                )
            );
        }

        if (TrackingInterfaces.PropertyTrackingTarget(targetSymbol) is not { } propertyTrackingSymbol) return null;

        var excludedProperties = InheritFromMembers.Excluded(targetSymbol).Concat(InheritFromMembers.Excluded(propertyTrackingSymbol)).ToImmutableHashSet();
        var targetSymbolInheritedMembers = InheritFromMembers.SettableProperties(compilation, targetSymbol);
        ImmutableArray<IPropertySymbol> ownMembers = [.. targetSymbol.SettableProperties(), .. targetSymbolInheritedMembers];
        // What [InheritFrom] gives the input is set where the tracking type has it too. A member that is tracked is optional: the compiler reports that
        // the input has it twice, as its value would be lost otherwise.
        var symbolMemberNames = symbol
                               .MemberNames
                               .Concat(InheritFromMembers.SettableProperties(compilation, symbol).Select(static z => z.Name).Where(name => ownMembers.Any(z => z.Name.Equals(name, StringComparison.OrdinalIgnoreCase))))
                               .ToImmutableHashSet(StringComparer.OrdinalIgnoreCase);
        var propertyTrackingSymbolInheritedMembers = InheritFromMembers.SettableProperties(compilation, propertyTrackingSymbol);
        var memberNamesSet = targetSymbol
                            .MemberNames
                            .Concat(targetSymbolInheritedMembers.Select(z => z.Name))
                            .Concat(propertyTrackingSymbol.MemberNames)
                            .Concat(propertyTrackingSymbolInheritedMembers.Select(z => z.Name))
                            .Except(excludedProperties)
                            .ToImmutableHashSet(StringComparer.OrdinalIgnoreCase);

        var existingMembers = ownMembers
                             .Where(z => symbolMemberNames.Contains(z.Name))
                             .ToImmutableArray();

        var targetMembers = Enumerable
                           .Empty<IPropertySymbol>()
                           .Concat(ownMembers)
                           .Concat(propertyTrackingSymbol.SettableProperties())
                           .Concat(propertyTrackingSymbolInheritedMembers);
        var missingProperties = targetSymbol
                               .SettableProperties()
                               .Where(z => !symbolMemberNames.Contains(z.Name))
                               .Where(static z => !TryGetAssigned(z.Type, out _));

        var writeableProperties = targetMembers
                                 .Where(z => !symbolMemberNames.Contains(z.Name))
                                 .Where(z => targetIsRecord || z is { SetMethod.IsInitOnly: false, GetMethod.IsReadOnly: false, })
                                 // the tracking type leaves out what it can't read or set, so there is nothing to set here
                                 .Where(z => CanCall(z.GetMethod) && CanCall(z.SetMethod))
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
            : string.Join(", ", constructor.Parameters.Select(z => ReadInCreate(Identifiers.Escape(memberNamesSet.TryGetValue(z.Name, out var name) ? name : z.Name))));

        var accessors = symbol is { IsValueType: true, IsReadOnly: true } ? " { get; init; }" : " { get; set; }";
        var members = new List<string>();
        foreach (var property in missingProperties)
        {
            members.Add("public " + OptionalType(property.Type, nullableValue: false) + " " + property.Identifier() + accessors);
        }

        var changes = new List<OptionalChange>();
        foreach (var property in writeableProperties)
        {
            if (excludedProperties.Contains(property.Name)) continue;
            var type = TryGetAssigned(property.Type, out var assigned) ? assigned : property.Type;
            var name = property.Identifier();
            members.Add("public global::HotChocolate.Optional<" + OptionalType(type, nullableValue: true) + "> " + name + accessors);
            var read = ReadInCreate(name);
            // The optional value of a struct or enum is nullable, and a client can send null: assigning that would leave no Assigned<T> at all.
            var value = type switch
            {
                // One that another generator writes can be a struct or an enum.
                IErrorTypeSymbol { NullableAnnotation: not NullableAnnotation.Annotated } => ".Value ?? default!",
                _ when type.IsValueWithoutNull() => ".Value ?? default",
                _ => ".Value",
            };
            changes.Add(new(name, read, read + value));
        }

        var diagnostics = new List<DiagnosticInfo>();
        var isTracking = TrackingInterfaces.PropertyTrackingTarget(symbol) is { };
        var hasAttributes = !GeneratedFileFrame.HasPartOfAttribute(symbol) && !isTracking;
        var target = targetSymbol.WithNullableAnnotation(NullableAnnotation.NotAnnotated).FullyQualifiedNullable();
        var model = new OptionalsModel(
            HintNames.Of(symbol, declaration, "Optionals"),
            GeneratedFileFrame.Read(symbol, declaration, hasAttributes, diagnostics),
            FileImports.OfUnknownTypes(compilation, symbol, [.. missingProperties, .. writeableProperties], (targetSymbol, symbol), (TrackingInterfaces.PropertyTrackingTarget(targetSymbol), targetSymbol)),
            // The part that tracks changes has it already.
            isRecord && symbol.IsValueType && !isTracking,
            target,
            "new " + target + "(" + arguments + ")",
            members.ToEquatableArray(),
            existingMembers.Select(static z => z.Identifier() + " = " + ReadInCreate(z.Identifier())).ToEquatableArray(),
            changes.ToEquatableArray(),
            targetIsRecord
        );
        return new(model, diagnostics.ToEquatableArray());

        // The tracking type changes the request, and Create, which is the input's, sets what the tracking type has itself.
        bool CanCall(IMethodSymbol? accessor) =>
            accessor is null || compilation.IsSymbolAccessibleWithin(accessor, SymbolEqualityComparer.Default.Equals(accessor.ContainingType, targetSymbol) ? symbol : targetSymbol);
    }

    // Create has a variable of this name.
    private static string ReadInCreate(string name) => name == "value" ? "this." + name : name;

    // Assigned<T>, which a tracking type can also declare by hand.
    private static bool TryGetAssigned(ITypeSymbol type, [NotNullWhen(true)] out ITypeSymbol? value)
    {
        value = type is INamedTypeSymbol { Name: "Assigned", ContainingAssembly.Name: "Rocket.Surgery.LaunchPad.Foundation", TypeArguments: [var argument] } ? argument : null;
        return value is { };
    }

    // A struct or enum is made nullable where an optional value may be absent, unless it already is.
    private static string OptionalType(ITypeSymbol type, bool nullableValue)
    {
        var name = type.ToDisplayString(NullableFlowState.MaybeNull, SymbolExtensions.NullableFormat);
        return nullableValue && type.IsValueWithoutNull() ? name + "?" : name;
    }

    // The text of the part: written only when the model changed, in the output step.
    private static string Render(OptionalsModel model)
    {
        var writer = new SourceWriter(GeneratedFileFrame.EndOfLine);
        // the properties' fields are in this part and the type's own in the other: no field order between them (CS0282)
        writer.OpenFile(model.Frame, model.Imports.Header, model.Imports.Namespace, model.HasLayout ? "[global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Auto)]" : null);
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
        foreach (var (name, read, value) in model.Changes)
        {
            writer.Line("if (" + read + ".HasValue)");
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
                           static (node, _) => IsCandidate(node) && node.Has(Feature.Members) && node.Has(Feature.HotChocolate),
                           static (syntaxContext, cancellationToken) => Read((TypeDeclarationSyntax)syntaxContext.Node, syntaxContext.SemanticModel, cancellationToken)
                       )
                      .WithTrackingName("OptionalTracking");

        // Only an edit that changes a model reaches here: the text is written then, not on every keystroke.
        context.RegisterOutputs(
            readings,
            "OptionalTrackingModels",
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
    private static Reading<OptionalsModel>? Read(TypeDeclarationSyntax syntax, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        if (semanticModel.GetDeclaredSymbol(syntax, cancellationToken) is not { } symbol) return null;

        // Another part of the type with a base list of its own doesn't get the members a second time.
        return TrackingInterfaces.OptionalTrackingTarget(symbol) is not { } targetSymbol
            || !TrackingInterfaces.IsDeclaredOn(syntax, semanticModel, TrackingInterfaces.IsOptionalTracking, cancellationToken)
            ? null
            : Read(syntax, symbol, targetSymbol, semanticModel.Compilation);
    }
}
