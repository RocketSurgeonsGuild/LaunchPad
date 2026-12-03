using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.LaunchPad.Validation.Analyzers.Model;

namespace Rocket.Surgery.LaunchPad.Validation.Analyzers;

/// <summary>
///     Writes a validator for every type whose members carry rule attributes (LaunchPad's, and the
///     <c>System.ComponentModel.DataAnnotations</c> ones it compiles), and the method that registers the assembly's validators.
/// </summary>
/// <remarks>
///     A type needs no marker: the generator looks at every class, struct and record that has an attribute on a member. The validator is a
///     class of its own beside the type, named after it, with one static rule method per member.
/// </remarks>
[Generator]
public sealed class ValidatorGenerator : IIncrementalGenerator
{
    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var types = context
                   .SyntaxProvider.CreateSyntaxProvider(static (node, _) => IsCandidate(node), static (syntax, _) => Read(syntax))
                   .Where(static z => z is not null)
                   .Select(static (z, _) => z!);

        var environment = context.CompilationProvider.Select(static (compilation, _) => CompilationModel.Read(compilation));

        context.RegisterSourceOutput(
            types.Combine(environment),
            static (output, pair) =>
            {
                var (result, compilation) = pair;
                foreach (var diagnostic in result.Diagnostics)
                {
                    if (diagnostic.ToDiagnostic() is { } reported) output.ReportDiagnostic(reported);
                }

                if (result.Model is { } model) output.AddSource(model.HintName, ValidatorEmitter.Validator(model, compilation));
            }
        );

        context.RegisterSourceOutput(
            types.Where(static z => z.Model is not null).Select(static (z, _) => z.Model!).Collect().Combine(environment),
            static (output, pair) =>
            {
                var (models, compilation) = pair;
                if (!compilation.HasServiceCollection || ( models.IsEmpty && compilation.Registrations.Length == 0 )) return;
                output.AddSource("LaunchPadValidators.g.cs", ValidatorEmitter.Registration(models, compilation));
            }
        );
    }

    private static bool IsCandidate(SyntaxNode node) =>
        node is TypeDeclarationSyntax type and ( ClassDeclarationSyntax or StructDeclarationSyntax or RecordDeclarationSyntax ) && HasMemberAttributes(type);

    private static bool HasMemberAttributes(TypeDeclarationSyntax type)
    {
        if (type.ParameterList is { } parameters && parameters.Parameters.Any(static z => z.AttributeLists.Count > 0)) return true;
        foreach (var member in type.Members)
        {
            if (member is PropertyDeclarationSyntax or FieldDeclarationSyntax && member.AttributeLists.Count > 0) return true;
        }

        return false;
    }

    private static ValidatedTypeResult? Read(GeneratorSyntaxContext context)
    {
        var declaration = (TypeDeclarationSyntax)context.Node;
        if (context.SemanticModel.GetDeclaredSymbol(declaration) is not INamedTypeSymbol type) return null;

        // A partial type is read once, from the first of its declarations that could have rules.
        var first = type.DeclaringSyntaxReferences.Select(static z => z.GetSyntax()).OfType<TypeDeclarationSyntax>().FirstOrDefault(HasMemberAttributes);
        if (first != declaration) return null;

        var result = RuleReader.Read(type, context.SemanticModel, declaration.Identifier.SpanStart);
        return result.Model is null && result.Diagnostics.Length == 0 ? null : result;
    }
}

/// <summary>What the generated code depends on in the compilation: the libraries it can use, and the validators its references registered.</summary>
internal sealed record CompilationModel(string AssemblyName, bool HasServiceCollection, bool HasOptions, EquatableArray<string> Registrations)
{
    public static CompilationModel Read(Compilation compilation)
    {
        var registrations = ImmutableArray.CreateBuilder<string>();
        foreach (var assembly in compilation.SourceModule.ReferencedAssemblySymbols)
        {
            foreach (var attribute in assembly.GetAttributes())
            {
                if (ValidationSymbols.Is(attribute.AttributeClass, ValidationSymbols.RuntimeNamespace, "ValidatorAssemblyAttribute")
                 && attribute.ConstructorArguments is [{ Value: INamedTypeSymbol type }, { Value: string method }]
                 && compilation.IsSymbolAccessibleWithin(type, compilation.Assembly))
                {
                    registrations.Add(type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) + "." + method);
                }
            }
        }

        registrations.Sort(StringComparer.Ordinal);
        return new(
            compilation.AssemblyName ?? "Assembly",
            compilation.GetTypeByMetadataName("Microsoft.Extensions.DependencyInjection.IServiceCollection") is not null
         && compilation.GetTypeByMetadataName("Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions") is not null,
            compilation.GetTypeByMetadataName("Microsoft.Extensions.Options.IValidateOptions`1") is not null,
            registrations.ToImmutable()
        );
    }
}

/// <summary>Writes the validators and their registration.</summary>
internal static class ValidatorEmitter
{
    private const string Runtime = "global::" + ValidationSymbols.RuntimeNamespace;
    private const string Sink = Runtime + ".ValidationSink";
    private const string Never = "[global::System.ComponentModel.EditorBrowsable(global::System.ComponentModel.EditorBrowsableState.Never)]";

    public static string Validator(ValidatedTypeModel model, CompilationModel compilation)
    {
        var options = compilation.HasOptions && model.IsReferenceType;
        var nested = model.Members.Where(static z => z.Nested is not null).ToList();
        var sb = new StringBuilder();
        sb.AppendLine("// <auto-generated/>");
        sb.AppendLine("#nullable enable");
        sb.AppendLine();
        var indent = "";
        if (model.Namespace.Length > 0)
        {
            sb.Append("namespace ").AppendLine(model.Namespace);
            sb.AppendLine("{");
            indent = "    ";
        }

        void Line(string text = "") => _ = text.Length == 0 ? sb.AppendLine() : sb.Append(indent).AppendLine(text);

        Line("/// <summary>");
        Line($"///     Validates a <see cref=\"{model.DocumentationName}\" />: the rules its members carry as attributes.");
        Line("/// </summary>");
        Line($"[{Runtime}.GeneratedValidator(typeof({model.Type}))]");
        Line($"{( model.IsPublic ? "public" : "internal" )} sealed partial class {model.ValidatorName}");
        Line($"    : {Runtime}.IValidate<{model.Type}>{( options ? $", global::Microsoft.Extensions.Options.IValidateOptions<{model.Type}>" : "" )}");
        Line("{");
        Line($"    private readonly {Runtime}.IValidationMessageProvider? _messages;");
        if (nested.Count > 0) Line("    private readonly global::System.IServiceProvider? _services;");
        // One validator for each type validated, whichever members are of it: named after the first.
        var validators = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var member in nested)
        {
            if (validators.ContainsKey(member.Nested!.Service)) continue;
            validators.Add(member.Nested.Service, member.Name + "Validator");
            Line($"    private {member.Nested.Service}? _{Camel(member.Name)}Validator;");
        }

        foreach (var regex in model.Members.SelectMany(static z => z.Regexes))
        {
            Line();
            Line($"    private static readonly global::System.Text.RegularExpressions.Regex {regex.Field} =");
            Line($"        new({regex.Pattern}, {regex.Options} | global::System.Text.RegularExpressions.RegexOptions.CultureInvariant, global::System.TimeSpan.FromSeconds(2));");
        }

        Line();
        Line("    /// <summary>");
        Line("    ///     Creates the validator.");
        Line("    /// </summary>");
        Line("    /// <param name=\"messages\">What replaces the rules' messages, if anything does.</param>");
        if (nested.Count > 0)
        {
            Line("    /// <param name=\"services\">Where the validators of the members validated with their own are found.</param>");
            Line($"    public {model.ValidatorName}({Runtime}.IValidationMessageProvider? messages = null, global::System.IServiceProvider? services = null)");
            Line("    {");
            Line("        _messages = messages;");
            Line("        _services = services;");
            Line("    }");
        }
        else
        {
            Line($"    public {model.ValidatorName}({Runtime}.IValidationMessageProvider? messages = null) => _messages = messages;");
        }

        Line();
        Line("    /// <inheritdoc />");
        Line($"    public {Runtime}.ValidationResult Validate({model.Type} value)");
        Line("    {");
        if (model.IsReferenceType) Line("        global::System.ArgumentNullException.ThrowIfNull(value);");
        Line($"        var sink = new {Sink}(_messages);");
        foreach (var member in model.Members)
        {
            if (member.Rules.Length > 0)
            {
                var arguments = ( member.ReadsValue ? "value, " : "" ) + "value." + member.Name + string.Concat(member.Reads.Select(static z => ", value." + z.Name));
                Line($"        Ensure{member.Name}({arguments}, ref sink);");
            }

            if (member.Nested is { } how) WriteNested(member, how, validators[how.Service], Line);
        }

        Line("        return sink.ToResult();");
        Line("    }");

        if (options)
        {
            Line();
            Line("    /// <inheritdoc />");
            Line($"    global::Microsoft.Extensions.Options.ValidateOptionsResult global::Microsoft.Extensions.Options.IValidateOptions<{model.Type}>.Validate(string? name, {model.Type} options)");
            Line("    {");
            Line("        var result = Validate(options);");
            Line("        if (result.IsValid) return global::Microsoft.Extensions.Options.ValidateOptionsResult.Success;");
            Line("        var failures = new global::System.Collections.Generic.List<string>();");
            Line("        foreach (var failure in result.Errors)");
            Line("        {");
            Line("            failures.Add(failure.Path.Length == 0 ? failure.Message : failure.Path + \": \" + failure.Message);");
            Line("        }");
            Line();
            Line("        return global::Microsoft.Extensions.Options.ValidateOptionsResult.Fail(failures);");
            Line("    }");
        }

        foreach (var validator in validators)
        {
            var field = "_" + Camel(validator.Value);
            Line();
            Line($"    private {validator.Key} {validator.Value} =>");
            Line($"        {field} ??= _services?.GetService(typeof({validator.Key})) as {validator.Key}");
            Line($"         ?? throw new global::System.InvalidOperationException(\"{model.ValidatorName} needs a {Escape(validator.Key.Replace("global::", ""))}, which the service provider it was given does not have.\");");
        }

        foreach (var member in model.Members.Where(static z => z.Rules.Length > 0))
        {
            WriteRuleMethod(model, member, Line);
        }

        Line("}");
        if (model.Namespace.Length > 0) sb.AppendLine("}");
        return sb.ToString();
    }

    private static void WriteNested(MemberModel member, NestedModel nested, string validator, Action<string> line)
    {
        var local = Camel(member.Name);
        var name = Literal(member.Name);
        line("");
        if (nested.CanBeNull) line($"        if (value.{member.Name} is {{ }} {local})");
        line("        {");
        if (!nested.CanBeNull) line($"            var {local} = value.{member.Name};");
        line($"            var path = sink.Enter({name});");
        if (nested.IsCollection)
        {
            line("            var index = 0;");
            line($"            foreach (var item in {local})");
            line("            {");
            if (nested.ItemCanBeNull)
            {
                line("                if (item is { } present)");
                line("                {");
                line("                    var itemPath = sink.Enter(index);");
                line($"                    sink.Add({validator}.Validate(present));");
                line("                    sink.Leave(itemPath);");
                line("                }");
            }
            else
            {
                line("                var itemPath = sink.Enter(index);");
                line($"                sink.Add({validator}.Validate(item));");
                line("                sink.Leave(itemPath);");
            }

            line("");
            line("                index++;");
            line("            }");
            line("");
        }
        else
        {
            line($"            sink.Add({validator}.Validate({local}));");
        }

        line("            sink.Leave(path);");
        line("        }");
        line("");
    }

    private static void WriteRuleMethod(ValidatedTypeModel model, MemberModel member, Action<string> line)
    {
        var name = Literal(member.Name);
        var manifest = string.Concat(member.Rules.Select(static z => ", " + Literal(z.Manifest)));
        var reads = member.Reads.Length == 0 ? "" : ", Reads = new[] { " + string.Join(", ", member.Reads.Select(static z => Literal(z.Name))) + " }";
        var parameters = ( member.ReadsValue ? model.Type + " instance, " : "" )
          + member.Type + " value"
          + string.Concat(member.Reads.Select(static z => ", " + z.Type + " " + z.Parameter));

        line("");
        line("    /// <summary>");
        line($"    ///     The rules of <see cref=\"{model.DocumentationName}.{member.Name}\" />.");
        line("    /// </summary>");
        line($"    [{Runtime}.GeneratedRule({name}{manifest}{reads}{( member.ReadsValue ? ", ReadsValue = true" : "" )})]");
        line("    " + Never);
        line($"    public static void Ensure{member.Name}({parameters}, ref {Sink} sink)");
        line("    {");
        var first = true;
        foreach (var rule in member.Rules)
        {
            if (!first) line("");
            first = false;
            var arguments = string.Concat(rule.Arguments.Select(static z => $", {Sink}.Argument({Literal(z.Name)}, {z.Expression})"));
            line($"        if (!{rule.Check})");
            line("        {");
            line($"            sink.Add({name}, {Literal(rule.Code)}, {Literal(rule.Message)}, {Runtime}.ValidationSeverity.{rule.Severity}, {Sink}.Argument(\"Name\", {name}), {Sink}.Argument(\"Value\", value){arguments});");
            line("        }");
        }

        line("    }");
    }

    public static string Registration(ImmutableArray<ValidatedTypeModel> models, CompilationModel compilation)
    {
        const string extensions = "global::Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions";
        const string services = "global::Microsoft.Extensions.DependencyInjection.IServiceCollection";
        var name = Identifier(compilation.AssemblyName);
        var @class = name + "ValidatorsServiceCollectionExtensions";
        var method = "Add" + name + "Validators";
        var sb = new StringBuilder();
        sb.AppendLine("// <auto-generated/>");
        sb.AppendLine("#nullable enable");
        sb.AppendLine();
        sb.AppendLine($"[assembly: {Runtime}.ValidatorAssembly(typeof(global::Microsoft.Extensions.DependencyInjection.{@class}), \"{method}\")]");
        sb.AppendLine();
        sb.AppendLine("namespace Microsoft.Extensions.DependencyInjection");
        sb.AppendLine("{");
        sb.AppendLine("    /// <summary>");
        sb.AppendLine($"    ///     Registers the validators of {compilation.AssemblyName}.");
        sb.AppendLine("    /// </summary>");
        sb.AppendLine($"    public static class {@class}");
        sb.AppendLine("    {");
        sb.AppendLine("        /// <summary>");
        sb.AppendLine($"        ///     Adds the validators of {compilation.AssemblyName}, and those of the assemblies it references, each as the");
        sb.AppendLine("        ///     <c>IValidate</c> and <c>IValidateAsync</c> of the type it validates.");
        sb.AppendLine("        /// </summary>");
        sb.AppendLine("        /// <param name=\"services\">The services.</param>");
        sb.AppendLine("        /// <returns>The services.</returns>");
        sb.AppendLine($"        public static {services} {method}(this {services} services)");
        sb.AppendLine("        {");
        foreach (var registration in compilation.Registrations)
        {
            sb.AppendLine($"            {registration}(services);");
        }

        foreach (var model in models.OrderBy(static z => z.ValidatorFullName, StringComparer.Ordinal))
        {
            var validator = model.ValidatorFullName;
            sb.AppendLine($"            {extensions}.TryAddSingleton<{Runtime}.IValidate<{model.Type}>, {validator}>(services);");
            sb.AppendLine($"            {extensions}.TryAddSingleton<{Runtime}.IValidateAsync<{model.Type}>>(services, static provider => ({Runtime}.IValidate<{model.Type}>)provider.GetService(typeof({Runtime}.IValidate<{model.Type}>))!);");
            if (compilation.HasOptions && model.IsReferenceType)
            {
                sb.AppendLine($"            {extensions}.TryAddEnumerable(services, global::Microsoft.Extensions.DependencyInjection.ServiceDescriptor.Singleton<global::Microsoft.Extensions.Options.IValidateOptions<{model.Type}>, {validator}>());");
            }
        }

        sb.AppendLine("            return services;");
        sb.AppendLine("        }");
        sb.AppendLine("    }");
        sb.AppendLine("}");
        return sb.ToString();
    }

    private static string Literal(string value) => SymbolDisplay.FormatLiteral(value, true);

    private static string Escape(string value) => value.Replace("\\", "\\\\").Replace("\"", "\\\"");

    private static string Camel(string name) => char.ToLowerInvariant(name[0]) + name[1..];

    private static string Identifier(string assemblyName)
    {
        var builder = new StringBuilder(assemblyName.Length);
        foreach (var character in assemblyName)
        {
            if (char.IsLetterOrDigit(character) || character == '_') builder.Append(character);
        }

        if (builder.Length == 0 || char.IsDigit(builder[0])) builder.Insert(0, '_');
        return builder.ToString();
    }
}
