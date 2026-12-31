using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.LaunchPad.Analyzers.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Members;

/// <summary>
///     Fills in each partial class marked <c>[Mutable(typeof(T))]</c> or <c>[Mutable&lt;T&gt;]</c> as the mutable view model of <c>T</c>: a
///     settable property for each of <c>T</c>'s properties the class doesn't declare itself, <c>From(value)</c>, <c>ToImmutable()</c> and an
///     implicit conversion each way. <c>T</c> can be a class, a record, a record struct or a readonly record struct. The view model
///     is validated by the validator LaunchPad's validation writes for it, with <c>T</c>'s rules.
/// </summary>
[Generator]
public sealed class MutableGenerator : IIncrementalGenerator
{
    private const string MutableAttribute = "Rocket.Surgery.LaunchPad.Foundation.MutableAttribute";
    private const string GenericMutableAttribute = "Rocket.Surgery.LaunchPad.Foundation.MutableAttribute`1";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var readings = context
                    .SyntaxProvider
                    .ForAttributeWithMetadataName(
                         MutableAttribute,
                         static (node, _) => IsClass(node),
                         static (syntaxContext, cancellationToken) => Read(syntaxContext, cancellationToken)
                     )
                    .WithTrackingName("Mutable");
        var genericReadings = context
                           .SyntaxProvider
                           .ForAttributeWithMetadataName(
                                GenericMutableAttribute,
                                static (node, _) => IsClass(node),
                                static (syntaxContext, cancellationToken) => Read(syntaxContext, cancellationToken)
                            )
                           .WithTrackingName("MutableGeneric");

        context.RegisterOutputs(readings, "MutableModels", static (output, model) => output.AddSource(model.HintName, Write(model)));
        context.RegisterOutputs(genericReadings, "MutableGenericModels", static (output, model) => output.AddSource(model.HintName, Write(model)));
    }

    // A class or a record class: the view model is a reference type a form can bind to.
    private static bool IsClass(SyntaxNode node) =>
        node is ClassDeclarationSyntax or RecordDeclarationSyntax { ClassOrStructKeyword.RawKind: not (int)SyntaxKind.StructKeyword };

    private static Reading<MutableModel>? Read(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken) =>
        context.TargetSymbol is INamedTypeSymbol viewModel && context.Attributes is [var attribute, ..]
            ? Read(viewModel, context.TargetNode, attribute, context.SemanticModel.Compilation, cancellationToken)
            : null;

    /// <summary>
    ///     The text of the part this generator writes for a type of the compilation, for a generator that has to bind what it declares: one
    ///     generator can't see what another writes.
    /// </summary>
    internal static string? PartOf(INamedTypeSymbol type, Compilation compilation, CancellationToken cancellationToken) =>
        type.GetAttributes().FirstOrDefault(MutableMembers.IsMutable) is { } attribute
     && Read(type, null, attribute, compilation, cancellationToken) is { Model: { } model }
            ? Write(model)
            : null;

    private static Reading<MutableModel>? Read(INamedTypeSymbol viewModel, SyntaxNode? declaration, AttributeData attribute, Compilation compilation, CancellationToken cancellationToken)
    {
        if (MutableMembers.Target(attribute) is not { } type)
        {
            return null;
        }

        if (ContainingTypes.NotPartial(viewModel).FirstOrDefault() is { } nonPartial)
        {
            return Readings.Refused<MutableModel>(DiagnosticInfo.Create(GeneratorDiagnostics.MustBePartial, LocationInfo.From(nonPartial), nonPartial.ToDisplayString()));
        }

        // Which properties the view model has is decided in GeneratedMembers.cs, which the validation generator reads too. One the view model
        // declares itself is used, not written.
        var target = MutableMembers.Of(type, compilation);
        cancellationToken.ThrowIfCancellationRequested();

        var model = new MutableModel(
            viewModel.ContainingNamespace is { IsGlobalNamespace: false } ns ? ns.ToDisplayString() : null,
            ContainingTypes.Declarations(viewModel),
            ContainingTypes.Declaration(viewModel),
            ContainingTypes.SelfReference(viewModel),
            type.FullyQualified(),
            type.Cref(),
            // [InheritFrom] on the same class gives it a part with these attributes, which can't be there twice.
            !viewModel.GetAttributes().Any(InheritFromMembers.IsInheritFrom),
            // One type can have both attributes, or one on each of two parts. That doesn't compile, and the compiler says so only if each of them
            // gets its file.
            HintNames.Of(viewModel, declaration, attribute.AttributeClass is { IsGenericType: true } ? "GenericMutable" : "Mutable"),
            target.Properties.Select(z => new MutableProperty(z.Property.Identifier(), z.Property.Type.FullyQualifiedNullable(), z.InConstructor, viewModel.GetMembers(z.Property.Name).Length > 0, Marks(z.Property, compilation))).ToEquatableArray(),
            target.ConstructorArguments.Select(static z => z.Identifier()).ToEquatableArray()
        );
        return new(model, EquatableArray<DiagnosticInfo>.Empty);
    }

    // These attributes are internal in each project, which a generator writes them into: the view model has those of its own.
    private static EquatableArray<string> Marks(IPropertySymbol property, Compilation compilation) =>
        new[] { KnownNames.ApiIgnoreAttribute, KnownNames.ApiServiceAttribute }
           .Where(name => property.GetAttributes().Any(a => a.AttributeClass.Is(name)) && compilation.Assembly.GetTypeByMetadataName(name) is { })
           .ToEquatableArray();

    private static string Write(MutableModel model)
    {
        var writer = new SourceWriter();
        writer.Line("// <auto-generated/>");
        writer.Line("#nullable enable");
        // a view model starts empty: its non-nullable properties are set by the form, or by From
        writer.Line("#pragma warning disable CS0612, CS0618, CS1591, CS8618");
        if (model.Namespace is { } ns) writer.Line($"namespace {ns};");
        writer.Line();
        foreach (var container in model.Containers) writer.Open(container);

        var cref = model.Cref;
        Summary(writer, $"A mutable copy of <see cref=\"{cref}\" />, for a form to bind to.");
        if (model.HasAttributes) writer.Line($"[global::System.CodeDom.Compiler.GeneratedCode(\"{AssemblyInfo.Project.AssemblyName}\", \"{AssemblyInfo.Attributes.FileVersion}\")]");
        writer.Open(model.Declaration);
        WriteMembers(writer, model, cref);
        writer.Close();
        for (var i = 0; i < model.Containers.Length; i++) writer.Close();
        return writer.ToString();
    }

    private static void Summary(SourceWriter writer, string text)
    {
        writer.Line("/// <summary>");
        writer.Line("///     " + text);
        writer.Line("/// </summary>");
    }

    // The view model's properties, From, ToImmutable and the implicit conversions.
    private static void WriteMembers(SourceWriter writer, MutableModel model, string cref)
    {
        foreach (var property in model.Properties)
        {
            if (property.Declared) continue;
            writer.Line($"/// <inheritdoc cref=\"{cref}.{property.Name}\" />");
            foreach (var mark in property.Marks) writer.Line($"[global::{mark}]");
            writer.Line($"public {property.Type} {property.Name} {{ get; set; }}");
            writer.Line();
        }

        Summary(writer, $"Copies a <see cref=\"{cref}\" /> into a new view model.");
        writer.Line("/// <param name=\"value\">The value to copy.</param>");
        writer.Line("/// <returns>The view model.</returns>");
        writer.Open($"public static {model.Name} From({model.Target} value) => new()");
        foreach (var property in model.Properties) writer.Line($"{property.Name} = value.{property.Name},");
        writer.Close(";");
        writer.Line();
        WriteToImmutable(writer, model, cref);
        writer.Line();

        // The implicit conversions both ways: From and ToImmutable.
        Summary(writer, $"Copies a <see cref=\"{cref}\" /> into a new view model.");
        writer.Line("/// <param name=\"value\">The value to copy.</param>");
        writer.Line($"public static implicit operator {model.Name}({model.Target} value) => From(value);");
        writer.Line();
        Summary(writer, $"Makes the <see cref=\"{cref}\" /> from the view model's current values.");
        writer.Line("/// <param name=\"viewModel\">The view model.</param>");
        writer.Line($"public static implicit operator {model.Target}({model.Name} viewModel) => viewModel.ToImmutable();");
    }

    // ToImmutable: the type's constructor with the properties it takes, then an initializer with the others.
    private static void WriteToImmutable(SourceWriter writer, MutableModel model, string cref)
    {
        Summary(writer, $"Makes the <see cref=\"{cref}\" /> from the current values.");
        writer.Line("/// <returns>The immutable value.</returns>");
        var hasInitializer = model.Properties.Length != model.ConstructorArguments.Length;
        writer.Line($"public {model.Target} ToImmutable() => new {model.Target}({string.Join(", ", model.ConstructorArguments)}){( hasInitializer ? "" : ";" )}");
        if (!hasInitializer) return;
        writer.Open();
        foreach (var property in model.Properties)
        {
            if (!property.InConstructor) writer.Line($"{property.Name} = {property.Name},");
        }

        writer.Close(";");
    }
}

/// <summary>
/// 
/// </summary>
/// <param name="Name">The name of the property.</param>
/// <param name="Type">Its type.</param>
/// <param name="InConstructor">Whether a constructor of the target sets it.</param>
/// <param name="Declared">Whether the class declares it itself.</param>
/// <param name="Marks">The attributes of the target's property that say that a server fills it in, which goes for that of the view model too.</param>
internal sealed record MutableProperty(string Name, string Type, bool InConstructor, bool Declared, EquatableArray<string> Marks);

internal sealed record MutableModel(
    string? Namespace,
    EquatableArray<string> Containers,
    string Declaration,
    string Name,
    string Target,
    string Cref,
    bool HasAttributes,
    string HintName,
    EquatableArray<MutableProperty> Properties,
    EquatableArray<string> ConstructorArguments
);
