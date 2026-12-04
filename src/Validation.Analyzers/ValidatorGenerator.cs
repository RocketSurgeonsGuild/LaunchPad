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

        // A function validator, or the Validate of a class validator: a method named Validate whose first parameter is the builder.
        var contributors = context
                          .SyntaxProvider.CreateSyntaxProvider(
                               static (node, _) => node is MethodDeclarationSyntax { Identifier.ValueText: "Validate", ParameterList.Parameters.Count: >= 1, },
                               static (syntax, _) => FunctionReader.Read((MethodDeclarationSyntax)syntax.Node, syntax.SemanticModel)
                           )
                          .Where(static z => z is not null)
                          .Select(static (z, _) => z!);

        var environment = context.CompilationProvider.Select(static (compilation, _) => CompilationModel.Read(compilation));

        context.RegisterSourceOutput(
            types,
            static (output, result) =>
            {
                foreach (var diagnostic in result.Diagnostics)
                {
                    if (diagnostic.ToDiagnostic() is { } reported) output.ReportDiagnostic(reported);
                }
            }
        );

        // The rule methods of a function or a class validator, written into the type that contains it.
        context.RegisterSourceOutput(
            contributors,
            static (output, result) =>
            {
                foreach (var diagnostic in result.Diagnostics)
                {
                    if (diagnostic.ToDiagnostic() is { } reported) output.ReportDiagnostic(reported);
                }

                if (result.Model is { } model) output.AddSource(model.HintName, ValidatorEmitter.Contributor(model));
            }
        );

        // One validator for each type, from everything that declares rules for it, and the method that registers them all.
        context.RegisterSourceOutput(
            types
               .Where(static z => z.Model is not null)
               .Select(static (z, _) => z.Model!)
               .Collect()
               .Combine(contributors.Where(static z => z.Model is not null).Select(static (z, _) => z.Model!).Collect())
               .Combine(environment),
            static (output, pair) =>
            {
                var ((attributed, contributed), compilation) = pair;
                var merged = MergedModel.Merge(attributed, contributed);
                foreach (var model in merged)
                {
                    output.AddSource(model.Target.HintName, ValidatorEmitter.Validator(model, compilation));
                }

                if (!compilation.HasServiceCollection || ( merged.Count == 0 && compilation.Registrations.Length == 0 )) return;
                output.AddSource("LaunchPadValidators.g.cs", ValidatorEmitter.Registration(merged, compilation));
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

/// <summary>Everything that declares rules for one type: the attributes of its members, and the functions and classes that validate it.</summary>
internal sealed class MergedModel(TargetModel target)
{
    public TargetModel Target { get; } = target;
    public IReadOnlyList<MemberModel> Members { get; private set; } = [];
    public List<ContributorModel> Contributors { get; } = [];

    /// <summary>Whether a rule waits, here or in a member validated with its own validator: the type is then validated asynchronously only.</summary>
    public bool IsAsync { get; private set; }

    /// <summary>
    ///     Whether the validator takes services, or asks the service provider for the validators of its members: it then can't outlive them, and
    ///     is registered scoped.
    /// </summary>
    public bool HasDependencies => Contributors.Any(static z => z.IsClass || z.Dependencies.Any(static d => !d.IsCancellationToken)) || Nested.Any();

    /// <summary>Whether the validator can be public: the type is, and so is everything its constructor takes.</summary>
    public bool IsPublic => Target.IsPublic && Contributors.All(static z => z.IsClass ? z.IsPublic : z.Dependencies.All(static d => d.IsPublic));

    private bool HasRuleThatWaits => Contributors.Any(static z => z.Members.Any(static m => m.IsAsync)) || Nested.Any(static z => z.IsAsync);

    private bool HasAsyncMember(Dictionary<string, MergedModel> byType) =>
        Nested.Any(z => z.Validator is null && byType.TryGetValue(z.Target, out var nested) && nested.IsAsync);

    public IEnumerable<string> ClassValidators => Contributors.Where(static z => z.IsClass).Select(static z => z.Container).Distinct(StringComparer.Ordinal);

    public IEnumerable<NestedModel> Nested =>
        Members.Where(static z => z.Nested is not null).Select(static z => z.Nested!)
               .Concat(Contributors.SelectMany(static z => z.Members).Where(static z => z.Nested is not null).Select(static z => z.Nested!));

    public static IReadOnlyList<MergedModel> Merge(ImmutableArray<ValidatedTypeModel> attributed, ImmutableArray<ContributorModel> contributed)
    {
        var byType = new Dictionary<string, MergedModel>(StringComparer.Ordinal);
        MergedModel For(TargetModel target)
        {
            if (!byType.TryGetValue(target.Type, out var merged)) byType.Add(target.Type, merged = new(target));
            return merged;
        }

        foreach (var model in attributed)
        {
            For(model.Target).Members = model.Members.Items;
        }

        foreach (var model in contributed.OrderBy(static z => z.Order, StringComparer.Ordinal))
        {
            For(model.Target).Contributors.Add(model);
        }

        foreach (var merged in byType.Values)
        {
            merged.IsAsync = merged.HasRuleThatWaits;
        }

        // A type that validates a member with the validator of an asynchronous type is asynchronous too.
        for (var changed = true; changed;)
        {
            changed = false;
            foreach (var merged in byType.Values)
            {
                if (merged.IsAsync) continue;
                if (!merged.HasAsyncMember(byType)) continue;
                merged.IsAsync = true;
                changed = true;
            }
        }

        return [.. byType.Values.OrderBy(static z => z.Target.ValidatorFullName, StringComparer.Ordinal)];
    }
}

/// <summary>Writes the validators, the rule methods of functions and classes, and the registration.</summary>
internal static class ValidatorEmitter
{
    private const string Runtime = "global::" + ValidationSymbols.RuntimeNamespace;
    private const string Sink = Runtime + ".ValidationSink";
    private const string Never = "[global::System.ComponentModel.EditorBrowsable(global::System.ComponentModel.EditorBrowsableState.Never)]";
    private const string Token = "global::System.Threading.CancellationToken";

    // A validator the generated one asks the service provider for: the type it is asked as, and whether it is awaited.
    private sealed record NestedValidator(string Service, string Property, bool IsAsync);

    public static string Validator(MergedModel model, CompilationModel compilation)
    {
        var target = model.Target;
        var isAsync = model.IsAsync;
        var options = compilation.HasOptions && target.IsReferenceType && !isAsync && !model.HasDependencies;
        var sb = new StringBuilder();
        sb.AppendLine("// <auto-generated/>");
        sb.AppendLine("#nullable enable");
        sb.AppendLine();
        var indent = "";
        if (target.Namespace.Length > 0)
        {
            sb.Append("namespace ").AppendLine(target.Namespace);
            sb.AppendLine("{");
            indent = "    ";
        }

        void Line(string text = "") => _ = text.Length == 0 ? sb.AppendLine() : sb.Append(indent).AppendLine(text);

        // What the validator is given: the services its functions take, each once, and its class validators.
        var fields = new List<(string Type, string Field, string Parameter)>();
        var dependencyFields = new Dictionary<string, string>(StringComparer.Ordinal);
        var classFields = new Dictionary<string, string>(StringComparer.Ordinal);
        var taken = new HashSet<string>(StringComparer.Ordinal) { "messages", "services", "value", };
        string Unique(string name)
        {
            var candidate = name;
            for (var i = 1; taken.Contains(candidate); i++)
            {
                candidate = name + i.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }

            taken.Add(candidate);
            return candidate;
        }

        foreach (var contributor in model.Contributors)
        {
            if (contributor.IsClass)
            {
                if (classFields.ContainsKey(contributor.Container)) continue;
                var name = Unique(Camel(contributor.Container[( contributor.Container.LastIndexOf('.') + 1 )..].Replace("global::", "")));
                classFields.Add(contributor.Container, "_" + name);
                fields.Add((contributor.Container, "_" + name, name));
                continue;
            }

            foreach (var dependency in contributor.Dependencies)
            {
                if (dependency.IsCancellationToken || dependencyFields.ContainsKey(dependency.Type)) continue;
                var name = Unique(dependency.Name);
                dependencyFields.Add(dependency.Type, "_" + name);
                fields.Add((dependency.Type, "_" + name, name));
            }
        }

        // One validator for each type validated, whichever members are of it: named after the first.
        var nested = new Dictionary<string, NestedValidator>(StringComparer.Ordinal);
        NestedValidator NestedFor(string member, NestedModel how)
        {
            var awaited = how.Validator is null ? isAsync : how.IsAsync;
            var service = how.Validator ?? Runtime + ( awaited ? ".IValidateAsync<" : ".IValidate<" ) + how.Target + ">";
            if (!nested.TryGetValue(service, out var validator)) nested.Add(service, validator = new(service, member + "Validator", awaited));
            return validator;
        }

        foreach (var member in model.Members)
        {
            if (member.Nested is { } how) NestedFor(member.Name, how);
        }

        foreach (var member in model.Contributors.SelectMany(static z => z.Members))
        {
            if (member.Nested is { } how) NestedFor(member.Member, how);
        }

        Line("/// <summary>");
        Line($"///     Validates a <see cref=\"{target.DocumentationName}\" />: every rule declared for it, by the attributes of its members and by the");
        Line("///     functions and classes that validate it.");
        Line("/// </summary>");
        Line($"[{Runtime}.GeneratedValidator(typeof({target.Type}))]");
        Line($"{( model.IsPublic ? "public" : "internal" )} sealed class {target.ValidatorName}");
        Line($"    : {Runtime}.{( isAsync ? "IValidateAsync" : "IValidate" )}<{target.Type}>{( options ? $", global::Microsoft.Extensions.Options.IValidateOptions<{target.Type}>" : "" )}");
        Line("{");
        foreach (var field in fields)
        {
            Line($"    private readonly {field.Type} {field.Field};");
        }

        Line($"    private readonly {Runtime}.IValidationMessageProvider? _messages;");
        if (nested.Count > 0) Line("    private readonly global::System.IServiceProvider? _services;");
        foreach (var validator in nested.Values)
        {
            Line($"    private {validator.Service}? _{Camel(validator.Property)};");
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
        foreach (var field in fields)
        {
            Line($"    /// <param name=\"{field.Parameter}\">What the rules declared for the type take.</param>");
        }

        Line("    /// <param name=\"messages\">What replaces the rules' messages, if anything does.</param>");
        if (nested.Count > 0) Line("    /// <param name=\"services\">Where the validators of the members validated with their own are found.</param>");
        var parameters = string.Concat(fields.Select(static z => z.Type + " " + z.Parameter + ", "))
          + Runtime
          + ".IValidationMessageProvider? messages = null"
          + ( nested.Count > 0 ? ", global::System.IServiceProvider? services = null" : "" );
        if (fields.Count == 0 && nested.Count == 0)
        {
            Line($"    public {target.ValidatorName}({parameters}) => _messages = messages;");
        }
        else
        {
            Line($"    public {target.ValidatorName}({parameters})");
            Line("    {");
            foreach (var field in fields)
            {
                Line($"        {field.Field} = {field.Parameter};");
            }

            Line("        _messages = messages;");
            if (nested.Count > 0) Line("        _services = services;");
            Line("    }");
        }

        Line();
        Line("    /// <inheritdoc />");
        Line(
            isAsync
                ? $"    public async global::System.Threading.Tasks.ValueTask<{Runtime}.ValidationResult> ValidateAsync({target.Type} value, {Token} cancellationToken = default)"
                : $"    public {Runtime}.ValidationResult Validate({target.Type} value)"
        );
        Line("    {");
        if (target.IsReferenceType) Line("        global::System.ArgumentNullException.ThrowIfNull(value);");
        Line($"        var sink = new {Sink}(_messages);");
        foreach (var member in model.Members)
        {
            if (member.Rules.Length > 0)
            {
                var arguments = ( member.ReadsValue ? "value, " : "" ) + "value." + member.Name + Reads(member);
                Line($"        Ensure{member.Name}({arguments}, ref sink);");
            }

            if (member.Nested is { } how) WriteNested(member.Name, how, NestedFor(member.Name, how), Line);
        }

        foreach (var contributor in model.Contributors)
        {
            var on = contributor.IsClass ? classFields[contributor.Container] : contributor.Container;
            foreach (var member in contributor.Members)
            {
                if (member.Body.Length > 0)
                {
                    var arguments = new List<string>();
                    if (member.ReadsValue) arguments.Add("value");
                    if (member.Member.Length > 0) arguments.Add("value." + member.Member);
                    foreach (var dependency in contributor.Dependencies)
                    {
                        arguments.Add(dependency.IsCancellationToken ? isAsync ? "cancellationToken" : "default" : dependencyFields[dependency.Type]);
                    }

                    var list = string.Join(", ", arguments);
                    Line(
                        member.IsAsync
                            ? $"        sink = await {on}.{member.Method}({list}, sink, cancellationToken).ConfigureAwait(false);"
                            : $"        {on}.{member.Method}({list}, ref sink);"
                    );
                }

                if (member.Nested is { } how) WriteNested(member.Member, how, NestedFor(member.Member, how), Line);
            }
        }

        Line("        return sink.ToResult();");
        Line("    }");

        if (options)
        {
            Line();
            Line("    /// <inheritdoc />");
            Line($"    global::Microsoft.Extensions.Options.ValidateOptionsResult global::Microsoft.Extensions.Options.IValidateOptions<{target.Type}>.Validate(string? name, {target.Type} options)");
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

        foreach (var validator in nested.Values)
        {
            var field = "_" + Camel(validator.Property);
            Line();
            Line($"    private {validator.Service} {validator.Property} =>");
            Line($"        {field} ??= _services?.GetService(typeof({validator.Service})) as {validator.Service}");
            Line($"         ?? throw new global::System.InvalidOperationException(\"{target.ValidatorName} needs a {Escape(validator.Service.Replace("global::", ""))}, which the service provider it was given does not have.\");");
        }

        foreach (var member in model.Members.Where(static z => z.Rules.Length > 0))
        {
            WriteRuleMethod(target, member, Line);
        }

        Line("}");
        if (target.Namespace.Length > 0) sb.AppendLine("}");
        return sb.ToString();
    }

    private static void WriteNested(string member, NestedModel nested, NestedValidator validator, Action<string> line)
    {
        var local = "__" + Camel(member);
        var name = Literal(member);
        string Call(string value) =>
            validator.IsAsync
                ? $"sink.Add(await {validator.Property}.ValidateAsync({value}, cancellationToken).ConfigureAwait(false));"
                : $"sink.Add({validator.Property}.Validate({value}));";

        line("");
        if (nested.CanBeNull) line($"        if (value.{member} is {{ }} {local})");
        line("        {");
        if (!nested.CanBeNull) line($"            var {local} = value.{member};");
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
                line("                    " + Call("present"));
                line("                    sink.Leave(itemPath);");
                line("                }");
            }
            else
            {
                line("                var itemPath = sink.Enter(index);");
                line("                " + Call("item"));
                line("                sink.Leave(itemPath);");
            }

            line("");
            line("                index++;");
            line("            }");
            line("");
        }
        else
        {
            line("            " + Call(local));
        }

        line("            sink.Leave(path);");
        line("        }");
        line("");
    }

    private static void WriteRuleMethod(TargetModel target, MemberModel member, Action<string> line)
    {
        var name = Literal(member.Name);
        var manifest = string.Concat(member.Rules.Select(static z => ", " + Literal(z.Manifest)));
        var reads = member.Reads.Length == 0 ? "" : ", Reads = new[] { " + string.Join(", ", member.Reads.Select(static z => Literal(z.Name))) + " }";
        var parameters = ( member.ReadsValue ? target.Type + " instance, " : "" )
          + member.Type + " value"
          + string.Concat(member.Reads.Select(static z => ", " + z.Type + " " + z.Parameter));

        line("");
        line("    /// <summary>");
        line($"    ///     The rules of <see cref=\"{target.DocumentationName}.{member.Name}\" />.");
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
            var arguments = Arguments(rule);
            line($"        if (!{rule.Check})");
            line("        {");
            line($"            sink.Add({name}, {Literal(rule.Code)}, {Literal(rule.Message)}, {Runtime}.ValidationSeverity.{rule.Severity}, {Sink}.Argument(\"Name\", {name}), {Sink}.Argument(\"Value\", value){arguments});");
            line("        }");
        }

        line("    }");
    }

    /// <summary>The rule methods of a function or a class validator, in the type that contains it, read with the usings of its file.</summary>
    public static string Contributor(ContributorModel model)
    {
        var sb = new StringBuilder();
        sb.AppendLine("// <auto-generated/>");
        // The lambdas are copied from a file that may not have nullable reference types on: their annotations are read, their warnings are not repeated.
        sb.AppendLine("#nullable enable annotations");
        sb.AppendLine("#pragma warning disable CS1998 // an asynchronous rule method whose rules all turned out to be synchronous");
        foreach (var @using in model.Usings)
        {
            sb.AppendLine(@using);
        }

        sb.AppendLine();
        var indent = "";
        if (model.Namespace.Length > 0)
        {
            sb.Append("namespace ").AppendLine(model.Namespace);
            sb.AppendLine("{");
            indent = "    ";
            foreach (var @using in model.NamespaceUsings)
            {
                sb.Append(indent).AppendLine(@using);
            }
        }

        for (var i = 0; i < model.Containers.Length; i++)
        {
            var nesting = indent + new string(' ', i * 4);
            sb.Append(nesting).AppendLine(model.Containers[i]);
            sb.Append(nesting).AppendLine("{");
        }

        indent += new string(' ', model.Containers.Length * 4);

        void Line(string text = "") => _ = text.Length == 0 ? sb.AppendLine() : sb.Append(indent).AppendLine(text);

        foreach (var field in model.Fields)
        {
            Line(field);
            Line();
        }

        var accessibility = model.IsPublic && model.Target.IsPublic ? "public" : "internal";
        var @static = model.IsClass ? "" : "static ";
        var dependencies = string.Concat(model.Dependencies.Select(static z => z.Type + " " + z.Name + ", "));
        var first = true;
        foreach (var member in model.Members.Where(static z => z.Body.Length > 0))
        {
            if (!first) Line();
            first = false;
            var manifest = Manifest(member);
            var parameters = ( member.ReadsValue ? model.Target.Type + " __instance, " : "" )
              + ( member.Member.Length > 0 ? member.Type + " __value, " : "" )
              + dependencies;
            Line("/// <summary>");
            Line(
                member.Member.Length > 0
                    ? $"///     The rules Validate declares for <see cref=\"{model.Target.DocumentationName}.{member.Member}\" />."
                    : $"///     The rules Validate declares for a <see cref=\"{model.Target.DocumentationName}\" /> as a whole."
            );
            Line("/// </summary>");
            Line($"[{Runtime}.GeneratedRule({Literal(member.Member)}{manifest}{( member.ReadsValue ? ", ReadsValue = true" : "" )}, DeclaredBy = nameof(Validate))]");
            Line(Never);
            Line(
                member.IsAsync
                    ? $"{accessibility} {@static}async global::System.Threading.Tasks.ValueTask<{Sink}> {member.Method}({parameters}{Sink} __sink, {Token} __cancellationToken)"
                    : $"{accessibility} {@static}void {member.Method}({parameters}ref {Sink} __sink)"
            );
            Line("{");
            foreach (var line in member.Body.TrimEnd('\n').Split('\n'))
            {
                // A line of a copied lambda keeps the indentation it was written with.
                if (line.Length == 0)
                {
                    sb.AppendLine();
                }
                else
                {
                    sb.Append(indent).Append("    ").AppendLine(line);
                }
            }

            if (member.IsAsync) Line("    return __sink;");
            Line("}");
        }

        for (var i = model.Containers.Length - 1; i >= 0; i--)
        {
            sb.Append(indent, 0, indent.Length - ( ( model.Containers.Length - i ) * 4 )).AppendLine("}");
        }

        if (model.Namespace.Length > 0) sb.AppendLine("}");
        return sb.ToString();
    }

    public static string Registration(IReadOnlyList<MergedModel> models, CompilationModel compilation)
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
        sb.AppendLine("        ///     <c>IValidateAsync</c> of the type it validates, and as its <c>IValidate</c> unless one of the type's rules waits. A");
        sb.AppendLine("        ///     validator whose rules take services is scoped; the others are singletons.");
        sb.AppendLine("        /// </summary>");
        sb.AppendLine("        /// <param name=\"services\">The services.</param>");
        sb.AppendLine("        /// <returns>The services.</returns>");
        sb.AppendLine($"        public static {services} {method}(this {services} services)");
        sb.AppendLine("        {");
        foreach (var registration in compilation.Registrations)
        {
            sb.AppendLine($"            {registration}(services);");
        }

        foreach (var model in models)
        {
            var target = model.Target;
            var validator = target.ValidatorFullName;
            var lifetime = model.HasDependencies ? "Scoped" : "Singleton";
            foreach (var container in model.ClassValidators)
            {
                sb.AppendLine($"            {extensions}.TryAddScoped<{container}>(services);");
            }

            if (model.IsAsync)
            {
                sb.AppendLine($"            {extensions}.TryAdd{lifetime}<{Runtime}.IValidateAsync<{target.Type}>, {validator}>(services);");
                continue;
            }

            sb.AppendLine($"            {extensions}.TryAdd{lifetime}<{Runtime}.IValidate<{target.Type}>, {validator}>(services);");
            sb.AppendLine($"            {extensions}.TryAdd{lifetime}<{Runtime}.IValidateAsync<{target.Type}>>(services, static provider => ({Runtime}.IValidate<{target.Type}>)provider.GetService(typeof({Runtime}.IValidate<{target.Type}>))!);");
            if (compilation.HasOptions && target.IsReferenceType && !model.HasDependencies)
            {
                sb.AppendLine($"            {extensions}.TryAddEnumerable(services, global::Microsoft.Extensions.DependencyInjection.ServiceDescriptor.Singleton<global::Microsoft.Extensions.Options.IValidateOptions<{target.Type}>, {validator}>());");
            }
        }

        sb.AppendLine("            return services;");
        sb.AppendLine("        }");
        sb.AppendLine("    }");
        sb.AppendLine("}");
        return sb.ToString();
    }

    private static string Literal(string value) => SymbolDisplay.FormatLiteral(value, true);

    private static string Reads(MemberModel member) => string.Concat(member.Reads.Select(static z => ", value." + z.Name));

    private static string Arguments(RuleModel rule) => string.Concat(rule.Arguments.Select(static z => $", {Sink}.Argument({Literal(z.Name)}, {z.Expression})"));

    private static string Manifest(ContributedMemberModel member) => string.Concat(member.Manifest.Select(static z => ", " + Literal(z)));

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
