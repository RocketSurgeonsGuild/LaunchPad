using System.Collections.Immutable;
using System.Text;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using Rocket.Surgery.LaunchPad.Analyzers.Api.Core;

using Rocket.Surgery.LaunchPad.Generation;

namespace Rocket.Surgery.LaunchPad.Analyzers;

/// <summary>
///     Fills in each partial class marked <c>[Mutable(typeof(T))]</c> or <c>[Mutable&lt;T&gt;]</c> as the mutable view model of <c>T</c>: a
///     settable property for each of <c>T</c>'s properties the class doesn't declare itself, <c>From(value)</c>, <c>ToImmutable()</c> and an
///     implicit conversion each way. <c>T</c> can be a class, a record, a record struct or a readonly record struct. The view model
///     is validated by the validator LaunchPad's validation writes for it, with <c>T</c>'s rules.
/// </summary>
[Generator]
public class MutableGenerator : IIncrementalGenerator
{
    private const string MutableAttribute = "Rocket.Surgery.LaunchPad.Foundation.MutableAttribute";
    private const string GenericMutableAttribute = "Rocket.Surgery.LaunchPad.Foundation.MutableAttribute`1";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var models = context
                    .SyntaxProvider
                    .ForAttributeWithMetadataName(
                         MutableAttribute,
                         static (node, _) => IsClass(node),
                         static (syntaxContext, cancellationToken) => Read(syntaxContext, cancellationToken)
                     )
                    .WithTrackingName("Mutable");
        var genericModels = context
                           .SyntaxProvider
                           .ForAttributeWithMetadataName(
                                GenericMutableAttribute,
                                static (node, _) => IsClass(node),
                                static (syntaxContext, cancellationToken) => Read(syntaxContext, cancellationToken)
                            )
                           .WithTrackingName("MutableGeneric");

        context.RegisterSourceOutput(models, static (output, model) => Emit(output, model));
        context.RegisterSourceOutput(genericModels, static (output, model) => Emit(output, model));
    }

    // A class or a record class: the view model is a reference type a form can bind to.
    private static bool IsClass(SyntaxNode node) =>
        node is ClassDeclarationSyntax or RecordDeclarationSyntax { ClassOrStructKeyword.RawKind: not (int)SyntaxKind.StructKeyword };

    private static MutableModel? Read(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken) =>
        context.TargetSymbol is INamedTypeSymbol viewModel && context.Attributes is [var attribute, ..]
            ? Read(viewModel, attribute, context.SemanticModel.Compilation, cancellationToken)
            : null;

    /// <summary>
    ///     The text of the part this generator writes for a type of the compilation, for a generator that has to bind what it declares: one
    ///     generator can't see what another writes.
    /// </summary>
    internal static string? PartOf(INamedTypeSymbol type, Compilation compilation, CancellationToken cancellationToken) =>
        type.GetAttributes().FirstOrDefault(MutableMembers.IsMutable) is { } attribute
     && Read(type, attribute, compilation, cancellationToken) is { NonPartialType: null } model
            ? Write(model)
            : null;

    private static MutableModel? Read(INamedTypeSymbol viewModel, AttributeData attribute, Compilation compilation, CancellationToken cancellationToken)
    {
        if (MutableMembers.Target(attribute) is not { } type)
        {
            return null;
        }

        var nonPartial = IsPartial(viewModel) ? FirstNonPartialContainer(viewModel) : viewModel;
        var properties = Properties(type, compilation);
        var constructor = Constructor(type, properties, compilation);
        var arguments = ConstructorArguments(constructor, properties);
        var members = Members(viewModel, properties, arguments, compilation, cancellationToken);

        return new(
            viewModel.ContainingNamespace is { IsGlobalNamespace: false } ns ? ns.ToDisplayString() : null,
            Containers(viewModel),
            Declaration(viewModel),
            SelfReference(viewModel),
            type.FullyQualified(),
            Hint(viewModel),
            members,
            arguments,
            nonPartial?.Name,
            nonPartial is { } ? LocationInfo.From(nonPartial) : null
        );
    }

    // How the view model's own code names it: with its type parameters, if it has any.
    private static string SelfReference(INamedTypeSymbol viewModel) =>
        viewModel.TypeParameters.Length == 0
            ? viewModel.Name
            : viewModel.Name + "<" + string.Join(", ", viewModel.TypeParameters.Select(parameter => parameter.Name)) + ">";

    // The properties the constructor's parameters set, in its order.
    private static EquatableArray<string> ConstructorArguments(IMethodSymbol? constructor, List<IPropertySymbol> properties)
    {
        var arguments = ImmutableArray.CreateBuilder<string>();
        if (constructor is null)
        {
            return EquatableArray<string>.Empty;
        }

        foreach (var parameter in constructor.Parameters)
        {
            arguments.Add(FindProperty(properties, parameter.Name)!.Name);
        }

        return new(arguments.ToImmutable());
    }

    // The view model's properties: each property the type can be made with, through its constructor or a setter it can reach. Another one
    // (no constructor parameter, no setter) couldn't come back from the view model. One the view model declares itself is used, not written.
    private static EquatableArray<MutableProperty> Members(
        INamedTypeSymbol viewModel,
        List<IPropertySymbol> properties,
        EquatableArray<string> arguments,
        Compilation compilation,
        CancellationToken cancellationToken
    )
    {
        var members = ImmutableArray.CreateBuilder<MutableProperty>(properties.Count);
        foreach (var property in properties)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var inConstructor = arguments.AsImmutableArray().Contains(property.Name);
            var settable = property.SetMethod is { } setter && compilation.IsSymbolAccessibleWithin(setter, compilation.Assembly);
            if (inConstructor || settable)
            {
                members.Add(new(property.Name, property.Type.FullyQualifiedNullable(), inConstructor, viewModel.GetMembers(property.Name).Length > 0));
            }
        }

        return new(members.ToImmutable());
    }

    // Which properties the view model has is decided in src/Shared/GeneratedMembers.cs, which the validation generator reads too.
    private static List<IPropertySymbol> Properties(INamedTypeSymbol type, Compilation compilation) => MutableMembers.Properties(type, compilation);

    private static IMethodSymbol? Constructor(INamedTypeSymbol type, List<IPropertySymbol> properties, Compilation compilation) =>
        MutableMembers.Constructor(type, properties, compilation);

    private static IPropertySymbol? FindProperty(List<IPropertySymbol> properties, string name) => MutableMembers.FindProperty(properties, name);

    private static INamedTypeSymbol? FirstNonPartialContainer(INamedTypeSymbol type)
    {
        for (var current = type.ContainingType; current is { }; current = current.ContainingType)
        {
            if (!IsPartial(current))
            {
                return current;
            }
        }

        return null;
    }

    private static bool IsPartial(INamedTypeSymbol type)
    {
        foreach (var reference in type.DeclaringSyntaxReferences)
        {
            if (reference.GetSyntax() is not TypeDeclarationSyntax declaration)
            {
                continue;
            }
            foreach (var modifier in declaration.Modifiers)
            {
                if (modifier.Text == "partial")
                {
                    return true;
                }
            }
        }

        return false;
    }

    // The declarations of the types that contain the type, outermost first.
    private static EquatableArray<string> Containers(INamedTypeSymbol type)
    {
        var containers = new List<string>();
        for (var current = type.ContainingType; current is { }; current = current.ContainingType)
        {
            containers.Add(Declaration(current));
        }

        containers.Reverse();
        return containers.ToEquatableArray();
    }

    private static string Declaration(INamedTypeSymbol type)
    {
        var keyword = type switch
        {
            { IsRecord: true, TypeKind: TypeKind.Struct } => "record struct",
            { IsRecord: true } => "record",
            { TypeKind: TypeKind.Struct } => "struct",
            { TypeKind: TypeKind.Interface } => "interface",
            _ => "class",
        };
        var declaration = new StringBuilder();
        if (type.IsStatic)
        {
            declaration.Append("static ");
        }
        declaration.Append("partial ").Append(keyword).Append(' ').Append(type.Name);
        if (type.TypeParameters.Length > 0)
        {
            declaration.Append('<');
            for (var index = 0; index < type.TypeParameters.Length; index++)
            {
                if (index > 0)
                {
                    declaration.Append(", ");
                }
                declaration.Append(type.TypeParameters[index].Name);
            }

            declaration.Append('>');
        }

        return declaration.ToString();
    }

    // The file name part for the type: its full name, which two types of the same name in different containers don't share.
    private static string Hint(INamedTypeSymbol type)
    {
        var name = new StringBuilder(type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat.WithGlobalNamespaceStyle(SymbolDisplayGlobalNamespaceStyle.Omitted)));
        for (var index = 0; index < name.Length; index++)
        {
            if (!char.IsLetterOrDigit(name[index]) && name[index] != '.' && name[index] != '_')
            {
                name[index] = '_';
            }
        }

        return name.ToString();
    }

    private static void Emit(SourceProductionContext output, MutableModel? model)
    {
        if (model is null)
        {
            return;
        }
        if (model.NonPartialType is { } nonPartial)
        {
            output.ReportDiagnostic(Diagnostic.Create(GeneratorDiagnostics.MustBePartial, model.NonPartialLocation?.ToLocation() ?? Location.None, nonPartial));
            return;
        }

        output.AddSource(model.Hint + ".Mutable.g.cs", Write(model));
    }

    private static string Write(MutableModel model)
    {
        var sb = new StringBuilder();
        sb.AppendLine("// <auto-generated/>");
        sb.AppendLine("#nullable enable");
        // a view model starts empty: its non-nullable properties are set by the form, or by From
        sb.AppendLine("#pragma warning disable CS8618");
        if (model.Namespace is { } ns)
        {
            sb.Append("namespace ").Append(ns).AppendLine(";");
        }
        sb.AppendLine();

        var depth = 0;
        foreach (var container in model.Containers)
        {
            sb.Append(' ', depth * 4).AppendLine(container);
            sb.Append(' ', depth * 4).AppendLine("{");
            depth++;
        }

        var indent = new string(' ', depth * 4);
        var target = model.Target;
        var cref = target.Replace("global::", "").Replace('<', '{').Replace('>', '}');
        sb.Append(indent).AppendLine("/// <summary>");
        sb.Append(indent).Append("///     A mutable copy of <see cref=\"").Append(cref).AppendLine("\" />, for a form to bind to.");
        sb.Append(indent).AppendLine("/// </summary>");
        sb.Append(indent)
          .Append("[global::System.CodeDom.Compiler.GeneratedCode(\"")
          .Append(AssemblyInfo.Project.AssemblyName)
          .Append("\", \"")
          .Append(AssemblyInfo.Attributes.FileVersion)
          .AppendLine("\")]");
        sb.Append(indent).AppendLine(model.Declaration);
        sb.Append(indent).AppendLine("{");
        WriteMembers(sb, model, indent, cref);
        sb.Append(indent).AppendLine("}");

        for (depth--; depth >= 0; depth--)
        {
            sb.Append(' ', depth * 4).AppendLine("}");
        }

        return sb.ToString();
    }

    // The view model's properties, From, ToImmutable and the implicit conversions.
    private static void WriteMembers(StringBuilder sb, MutableModel model, string indent, string cref)
    {
        var target = model.Target;
        foreach (var property in model.Properties)
        {
            if (property.Declared)
            {
                continue;
            }
            sb.Append(indent).Append("    /// <inheritdoc cref=\"").Append(cref).Append('.').Append(property.Name).AppendLine("\" />");
            sb.Append(indent).Append("    public ").Append(property.Type).Append(' ').Append(property.Name).AppendLine(" { get; set; }");
            sb.AppendLine();
        }

        sb.Append(indent).AppendLine("    /// <summary>");
        sb.Append(indent).Append("    ///     Copies a <see cref=\"").Append(cref).AppendLine("\" /> into a new view model.");
        sb.Append(indent).AppendLine("    /// </summary>");
        sb.Append(indent).AppendLine("    /// <param name=\"value\">The value to copy.</param>");
        sb.Append(indent).AppendLine("    /// <returns>The view model.</returns>");
        sb.Append(indent).Append("    public static ").Append(model.Name).Append(" From(").Append(target).AppendLine(" value) => new()");
        sb.Append(indent).AppendLine("    {");
        foreach (var property in model.Properties)
        {
            sb.Append(indent).Append("        ").Append(property.Name).Append(" = value.").Append(property.Name).AppendLine(",");
        }

        sb.Append(indent).AppendLine("    };");
        sb.AppendLine();
        WriteToImmutable(sb, model, indent, cref);
        sb.AppendLine();
        WriteConversions(sb, model, indent, cref);
    }

    // The implicit conversions both ways: From and ToImmutable.
    private static void WriteConversions(StringBuilder sb, MutableModel model, string indent, string cref)
    {
        var target = model.Target;
        sb.Append(indent).AppendLine("    /// <summary>");
        sb.Append(indent).Append("    ///     Copies a <see cref=\"").Append(cref).AppendLine("\" /> into a new view model.");
        sb.Append(indent).AppendLine("    /// </summary>");
        sb.Append(indent).AppendLine("    /// <param name=\"value\">The value to copy.</param>");
        sb.Append(indent).Append("    public static implicit operator ").Append(model.Name).Append('(').Append(target).AppendLine(" value) => From(value);");
        sb.AppendLine();
        sb.Append(indent).AppendLine("    /// <summary>");
        sb.Append(indent).Append("    ///     Makes the <see cref=\"").Append(cref).AppendLine("\" /> from the view model's current values.");
        sb.Append(indent).AppendLine("    /// </summary>");
        sb.Append(indent).AppendLine("    /// <param name=\"viewModel\">The view model.</param>");
        sb.Append(indent).Append("    public static implicit operator ").Append(target).Append('(').Append(model.Name).AppendLine(" viewModel) => viewModel.ToImmutable();");
    }

    // ToImmutable: the type's constructor with the properties it takes, then an initializer with the others.
    private static void WriteToImmutable(StringBuilder sb, MutableModel model, string indent, string cref)
    {
        var target = model.Target;
        sb.Append(indent).AppendLine("    /// <summary>");
        sb.Append(indent).Append("    ///     Makes the <see cref=\"").Append(cref).AppendLine("\" /> from the current values.");
        sb.Append(indent).AppendLine("    /// </summary>");
        sb.Append(indent).AppendLine("    /// <returns>The immutable value.</returns>");
        sb.Append(indent).Append("    public ").Append(target).Append(" ToImmutable() => new ").Append(target).Append('(');
        for (var index = 0; index < model.ConstructorArguments.Length; index++)
        {
            if (index > 0)
            {
                sb.Append(", ");
            }
            sb.Append(model.ConstructorArguments[index]);
        }

        if (model.Properties.Length == model.ConstructorArguments.Length)
        {
            sb.AppendLine(");");
        }
        else
        {
            sb.AppendLine(")");
            sb.Append(indent).AppendLine("    {");
            foreach (var property in model.Properties)
            {
                if (property.InConstructor)
                {
                    continue;
                }
                sb.Append(indent).Append("        ").Append(property.Name).Append(" = ").Append(property.Name).AppendLine(",");
            }

            sb.Append(indent).AppendLine("    };");
        }
    }
}

internal sealed record MutableProperty(string Name, string Type, bool InConstructor, bool Declared);

internal sealed record MutableModel(
    string? Namespace,
    EquatableArray<string> Containers,
    string Declaration,
    string Name,
    string Target,
    string Hint,
    EquatableArray<MutableProperty> Properties,
    EquatableArray<string> ConstructorArguments,
    string? NonPartialType,
    LocationInfo? NonPartialLocation
);
