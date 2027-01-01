using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.LaunchPad.Analyzers.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Validation.Model;

namespace Rocket.Surgery.LaunchPad.Analyzers.Validation;

/// <summary>
///     Writes a validator for every type that says <c>[Validate]</c> and whose members carry rule attributes (LaunchPad's, and the
///     <c>System.ComponentModel.DataAnnotations</c> ones it compiles), and the method that registers the assembly's validators.
/// </summary>
/// <remarks>
///     The attributes of a type that doesn't say <c>[Validate]</c> are not read. The validator is a class of its own beside the type, named
///     after it, with one static rule method per member.
/// </remarks>
[Generator]
public sealed class ValidatorGenerator : IIncrementalGenerator
{
    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        // Nothing is written where the project turned validation off, or doesn't reference what a validator implements.
        var enabled = context
                     .AnalyzerConfigOptionsProvider.Select(static (options, _) => ValidationSymbols.IsEnabled(options.GlobalOptions))
                     .Combine(context.CompilationProvider.Select(static (compilation, _) => ValidationSymbols.HasRuntime(compilation)))
                     .Select(static (pair, _) => pair.Left && pair.Right);

        var types = context
                   .SyntaxProvider.CreateDeclarationProvider(
                        static (node, _) => IsCandidate(node),
                        static (syntax, _) => Read(syntax),
                        // A member of a base class can be in another file.
                        static z => z is null or { Diagnostics.IsEmpty: true }
                    )
                   .Where(static z => z is not null)
                   .Select(static (z, _) => z!)
                   .Combine(enabled)
                   .Where(static z => z.Right)
                   .Select(static (z, _) => z.Left);

        // A function validator, or the Validate of a class validator: a method named Validate whose first parameter is the builder.
        var contributors = context
                          .SyntaxProvider.CreateSyntaxProvider(
                               static (node, _) => node is MethodDeclarationSyntax { Identifier.ValueText: "Validate", ParameterList.Parameters.Count: >= 1, },
                               static (syntax, cancellationToken) => FunctionReader.Read((MethodDeclarationSyntax)syntax.Node, syntax.SemanticModel, cancellationToken)
                           )
                          .Where(static z => z is not null)
                          .Select(static (z, _) => z!)
                          .Combine(enabled)
                          .Where(static z => z.Right)
                          .Select(static (z, _) => z.Left);

        var environment = context.CompilationProvider.Select(static (compilation, _) => CompilationModel.Read(compilation));

        // Files are written from these, which hold no position: a line typed above a type or a function writes nothing again.
        var typeModels = types.Where(static z => z.Model is not null).Select(static (z, _) => z.Model!).WithTrackingName("ValidatedTypes");
        var contributorModels = contributors.Where(static z => z.Model is not null).Select(static (z, _) => z.Model!).WithTrackingName("ValidationContributors");

        // The rule methods of a function or a class validator, written into the type that contains it.
        context.RegisterSourceOutput(contributorModels, static (output, model) => output.AddSource(model.HintName, ValidatorEmitter.Contributor(model)));

        // One validator for each type, from everything that declares rules for it, and the method that registers them all. A validator depends on
        // what other types declare, so all of them are made together when one type changes, but each is a file of its own: after an edit to a
        // type, only those whose text changed are added to the compilation again. Roslyn compares them one by one in their order, so a type that
        // is added or removed adds those after it again too.
        var inOrder = contributors.Where(static z => z.Model is not null)
                                  .Collect()
                                  .Select(static (all, _) => all.OrderBy(static z => z.Order, StringComparer.Ordinal).Select(static z => z.Model!).ToEquatableArray());
        var validators = typeModels
                        .Collect()
                        .Combine(inOrder)
                        .Combine(environment)
                        .Combine(enabled)
                        .Select(static (all, _) => all.Right ? Files(all.Left.Left.Left, all.Left.Left.Right, all.Left.Right) : ValidatorFiles.None)
                        .WithTrackingName("Validators");
        context.RegisterSourceOutput(validators.SelectMany(static (all, _) => all.Files.Items).WithTrackingName("ValidatorFiles"), static (output, file) => file.AddTo(output));

        context.RegisterSourceOutput(types, static (output, result) => Report(output, result.Diagnostics));
        context.RegisterSourceOutput(contributors, static (output, result) => Report(output, result.Diagnostics));

        // LPAD1045: a request that has a validator, wherever its rules are declared, and whose response can't carry the failures.
        var unanswered = context
                        .SyntaxProvider.CreateDeclarationProvider(static (node, _) => node is TypeDeclarationSyntax { BaseList: not null }, static (syntax, _) => ValidatedResponses.Unanswered(syntax))
                        .Where(static z => z is not null)
                        .Select(static (z, _) => z!)
                        .Combine(enabled)
                        .Where(static z => z.Right)
                        .Select(static (z, _) => z.Left);
        context.RegisterSourceOutput(
            unanswered
               .Collect()
               .Combine(typeModels.Collect())
               .Combine(inOrder),
            static (output, all) =>
            {
                var ((requests, attributed), contributed) = all;
                if (requests.IsEmpty) return;
                var validated = new HashSet<string>(Resolver.Resolve(attributed, contributed).Models.Select(static z => z.Target.Type), StringComparer.Ordinal);
                foreach (var request in requests.Where(z => validated.Contains(z.Type)))
                {
                    output.ReportDiagnostic(request.Diagnostic.ToDiagnostic());
                }
            }
        );

        // The rules that can't be carried are known once the models are together, and where they are said to be only from what was read.
        context.RegisterSourceOutput(
            validators.Select(static (all, _) => all.Uncarried).Combine(types.Collect()).Combine(contributors.Collect()),
            static (output, all) =>
            {
                var ((uncarried, readTypes), readContributors) = all;
                foreach (var rule in uncarried)
                {
                    var locations = readTypes.FirstOrDefault(z => z.Model?.Target.Type == rule.Owner)?.InheritLocations
                                 ?? readContributors.First(z => z.Model?.HintName == rule.Owner).IncludeLocations;
                    output.ReportDiagnostic(Diagnostic.Create(Diagnostics.RulesNotCarried, locations[rule.Index].ToLocation(), [.. rule.Arguments.Items]));
                }
            }
        );
    }

    private static void Report(SourceProductionContext output, EquatableArray<DiagnosticInfo> diagnostics)
    {
        foreach (var diagnostic in diagnostics) output.ReportDiagnostic(diagnostic.ToDiagnostic());
    }

    private static ValidatorFiles Files(ImmutableArray<ValidatedTypeModel> attributed, EquatableArray<ContributorModel> contributed, CompilationModel compilation)
    {
        var (merged, uncarried) = Resolver.Resolve(attributed, contributed);
        var files = merged.Select(model => new GeneratedFile(model.Target.HintName, ValidatorEmitter.Validator(model, compilation))).ToList();
        if (compilation.HasServiceCollection)
        {
            var registers = merged.Count > 0 || compilation.Registrations.Length > 0;
            if (registers) files.Add(new("LaunchPadValidators.g.cs", ValidatorEmitter.Registration(merged, compilation)));

            // What Foundation's LaunchPadValidatorsJoint template calls, written where that joint is.
            if (compilation.HasJoint) files.Add(new("LaunchPadValidatorsJoint.g.cs", ValidatorEmitter.JointRegistration(compilation, registers)));
        }

        return new(files.ToEquatableArray(), uncarried.ToEquatableArray());
    }

    // A type that may have rules: an attribute on a member, on the type ([InheritFrom], [Mutable]), or something it derives from.
    private static bool IsCandidate(SyntaxNode node) =>
        node is TypeDeclarationSyntax type and ( ClassDeclarationSyntax or StructDeclarationSyntax or RecordDeclarationSyntax or InterfaceDeclarationSyntax )
     && MayHaveRules(type);

    private static bool MayHaveRules(TypeDeclarationSyntax type) => type.BaseList is not null || type.AttributeLists.Count > 0 || HasMemberAttributes(type);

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
        if (context.SemanticModel.GetDeclaredSymbol(declaration) is not INamedTypeSymbol { IsStatic: false } type) return null;

        // A partial type is read once, from the first of its declarations that could have rules.
        var first = type.DeclaringSyntaxReferences.Select(static z => z.GetSyntax()).OfType<TypeDeclarationSyntax>().FirstOrDefault(MayHaveRules);
        if (first != declaration) return null;

        var result = RuleReader.Read(type, context.SemanticModel, declaration.Identifier.SpanStart);
        return result.Model is null && result.Diagnostics.Length == 0 ? null : result;
    }
}

/// <summary>What the generated code depends on in the compilation: the libraries it can use, and the validators its references registered.</summary>
internal sealed record CompilationModel(string AssemblyName, bool HasServiceCollection, bool HasOptions, bool HasJoint, EquatableArray<string> Registrations)
{
    public static CompilationModel Read(Compilation compilation)
    {
        var registrations = ImmutableArray.CreateBuilder<string>();
        foreach (var assembly in compilation.SourceModule.ReferencedAssemblySymbols)
        {
            // A reference under an alias can't be named with global::, which is how the registration names what it calls.
            if (compilation.GetMetadataReference(assembly)?.Properties.Aliases is { IsDefaultOrEmpty: false } aliases && !aliases.Contains("global")) continue;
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
            // A template is the project's own source, so the generator sees the joint it declares.
            compilation.Assembly.GetTypeByMetadataName(ValidationSymbols.JointName) is not null,
            registrations.ToImmutable()
        );
    }
}

