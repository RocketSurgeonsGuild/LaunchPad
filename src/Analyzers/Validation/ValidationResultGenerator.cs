using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Core;
using Rocket.Surgery.LaunchPad.Mediators;

namespace Rocket.Surgery.LaunchPad.Analyzers.Validation;

/// <summary>
///     Validation as a union case: for each mediator request marked with ZeroAlloc.Validation's <c>[Validate]</c>, writes what makes the
///     <c>UnprocessableEntity</c> case of its response, and registers it.
/// </summary>
/// <remarks>
///     <para>
///         The validation behavior (Foundation's <c>LaunchPadValidationBehavior</c> template, in each Keryx host) answers an invalid request
///         with its response's <c>UnprocessableEntity</c> case. It is generic, so it can't make that case of a response it doesn't know: it
///         resolves an <c>IUnprocessableEntityResult&lt;TResponse&gt;</c>, which this generator writes for the response union of every
///         validated request and registers in <c>AddLaunchPadValidationResults</c>, the extension Foundation's
///         <c>LaunchPadValidationResultsJoint</c> template calls. The registrations are written only where that joint is.
///     </para>
///     <para>
///         A validated request whose response can't carry the failure (it isn't a union, or the union has neither an
///         <c>UnprocessableEntity</c> nor a <c>Problem</c> case) is LPAD1045: it would reach its handler unvalidated.
///     </para>
///     <para>
///         A stream request needs none of this: a stream has no response to answer with, so the behavior throws
///         <c>ValidationFailedException</c> for one that has errors, whatever its items are.
///     </para>
/// </remarks>
[Generator]
public sealed class ValidationResultGenerator : IIncrementalGenerator
{
    private const string ValidateAttribute = "ZeroAlloc.Validation.ValidateAttribute";
    private const string UnprocessableEntity = "Rocket.Surgery.LaunchPad.Foundation.UnprocessableEntity";
    private const string Problem = "Rocket.Surgery.LaunchPad.Foundation.Problem";
    private const string ResultInterface = "global::Rocket.Surgery.LaunchPad.Foundation.IUnprocessableEntityResult";
    private const string RegistrationNamespace = "Rocket.Surgery.LaunchPad.Foundation.Generated";
    private const string RegistrationJoint = RegistrationNamespace + ".LaunchPadValidationResultsJoint";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var requests = context
                      .SyntaxProvider
                      .ForAttributeWithMetadataName(
                           ValidateAttribute,
                           static (node, _) => node is TypeDeclarationSyntax,
                           static (syntaxContext, _) => Read(syntaxContext)
                       )
                      .Where(static model => model is { })
                      .Select(static (model, _) => model!)
                      .WithTrackingName("ValidatedRequests");

        // LaunchPad's own validation needs no marker: any mediator request may have a validator (its attributes, a Validate function, the
        // rules of what it derives from), so the response of each can answer a failure. Only one whose members carry rules is LPAD1045.
        var enabled = context
                     .AnalyzerConfigOptionsProvider.Select(static (options, _) => Model.ValidationSymbols.IsEnabled(options.GlobalOptions))
                     .Combine(context.CompilationProvider.Select(static (compilation, _) => Model.ValidationSymbols.HasRuntime(compilation)))
                     .Select(static (pair, _) => pair.Left && pair.Right);
        var unmarked = context
                      .SyntaxProvider.CreateSyntaxProvider(
                           static (node, _) => node is TypeDeclarationSyntax { BaseList: { } },
                           static (syntaxContext, _) => ReadUnmarked(syntaxContext)
                       )
                      .Where(static model => model is { })
                      .Select(static (model, _) => model!)
                      .Combine(enabled)
                      .Where(static pair => pair.Right)
                      .Select(static (pair, _) => pair.Left)
                      .WithTrackingName("UnmarkedRequests");

        context.RegisterSourceOutput(
            requests,
            static (output, model) =>
            {
                if (model.Diagnostic is { } diagnostic) output.ReportDiagnostic(diagnostic.ToDiagnostic());
            }
        );
        context.RegisterSourceOutput(
            unmarked,
            static (output, model) =>
            {
                if (model.Diagnostic is { } diagnostic) output.ReportDiagnostic(diagnostic.ToDiagnostic());
            }
        );

        // The registrations, where the template's joint that calls them is: a template is the project's own source, so this generator sees it.
        var hasRegistrationJoint = context.CompilationProvider.Select(static (compilation, _) => compilation.Assembly.GetTypeByMetadataName(RegistrationJoint) is { });
        var registrations = requests
                           .Collect()
                           .Combine(unmarked.Collect())
                           .Select(static (pair, _) => pair.Left.AddRange(pair.Right))
                           .Combine(hasRegistrationJoint)
                           .Select(
                                static (pair, _) => pair.Right
                                    ? pair.Left.Select(model => model.Result).OfType<string>().Distinct(StringComparer.Ordinal).OrderBy(result => result, StringComparer.Ordinal).ToEquatableArray()
                                    : (EquatableArray<string>?)null
                            )
                           .WithTrackingName("ValidationResults");
        context.RegisterSourceOutput(registrations, static (output, results) => Emit(output, results));
    }

    private static ValidatedRequestModel? Read(GeneratorAttributeSyntaxContext context)
    {
        if (context.TargetSymbol is not INamedTypeSymbol request) return null;

        // Only a mediator request is validated in the pipeline; [Validate] on any other type just writes its validator.
        return Response(request) is { } response ? Read(request, response) : null;
    }

    // A mediator request without ZeroAlloc.Validation's [Validate]: what LaunchPad's own validation may validate.
    private static ValidatedRequestModel? ReadUnmarked(GeneratorSyntaxContext context)
    {
        var declaration = (TypeDeclarationSyntax)context.Node;
        if (context.SemanticModel.GetDeclaredSymbol(declaration) is not INamedTypeSymbol request) return null;
        if (request.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() != declaration) return null;
        foreach (var attribute in request.GetAttributes())
        {
            if (attribute.AttributeClass.Is(ValidateAttribute)) return null;
        }

        if (Response(request) is not { } response) return null;
        var model = Read(request, response);

        // A response that can't carry the failures is only a mistake where the request's members carry rules.
        return model.Result is null && !Model.ValidationSymbols.HasRules(request) ? null : model;
    }

    // The response of a request that is answered once. A stream request has none: a stream of a request that has errors throws
    // ValidationFailedException, so its items need no case and nothing is written or reported for it.
    private static ITypeSymbol? Response(INamedTypeSymbol request)
    {
        ITypeSymbol? response = null;
        foreach (var implemented in request.AllInterfaces)
        {
            foreach (var kind in MediatorLibraries.Keryx.Requests)
            {
                if (!implemented.Is(kind.MetadataName) || implemented.TypeArguments.Length <= kind.ResponseTypeArgumentIndex) continue;
                if (kind.Shape == MediatorRequestShape.Stream) return null;
                response = implemented.TypeArguments[kind.ResponseTypeArgumentIndex];
            }
        }

        return response;
    }

    // The union that carries the failures, or LPAD1045 for a response that can't.
    private static ValidatedRequestModel Read(INamedTypeSymbol request, ITypeSymbol response) =>
        UnionResults.TryRead(response, out var union, out var cases, out _) && cases.Any(c => c.Is(UnprocessableEntity) || c.Is(Problem))
            ? new(union.WithNullableAnnotation(NullableAnnotation.NotAnnotated).FullyQualified(), null)
            : new(
                null,
                DiagnosticInfo.Create(ApiDiagnostics.ValidatedRequestWithoutCase, LocationInfo.From(request), request.ToDisplayString(), response.ToDisplayString())
            );

    // AddLaunchPadValidationResults, which Foundation's LaunchPadValidationResultsJoint template calls: [Embedded] like the joint, so an
    // assembly never sees the copy a referenced assembly wrote for itself.
    private static void Emit(SourceProductionContext output, EquatableArray<string>? results)
    {
        if (results is not { } unions) return;

        var sb = new StringBuilder();
        sb.AppendLine("// <auto-generated/>");
        sb.AppendLine("#nullable enable");
        sb.Append("namespace ").Append(RegistrationNamespace).AppendLine(";");
        sb.AppendLine();
        sb.AppendLine("/// <summary>");
        sb.AppendLine("///     Registers what makes the <c>UnprocessableEntity</c> case of the response of each validated request of this assembly.");
        sb.AppendLine("/// </summary>");
        sb.Append("[global::System.CodeDom.Compiler.GeneratedCode(\"")
          .Append(AssemblyInfo.Project.AssemblyName)
          .Append("\", \"")
          .Append(AssemblyInfo.Attributes.FileVersion)
          .AppendLine("\"), global::Microsoft.CodeAnalysis.EmbeddedAttribute, global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]");
        sb.AppendLine("internal static class LaunchPadValidationResults");
        sb.AppendLine("{");
        sb.AppendLine("    /// <summary>");
        sb.AppendLine("    ///     Registers the result of each validated request's response, unless one is registered already.");
        sb.AppendLine("    /// </summary>");
        sb.AppendLine("    /// <param name=\"services\">The services.</param>");
        sb.AppendLine("    /// <returns>The services.</returns>");
        sb.AppendLine("    internal static global::Microsoft.Extensions.DependencyInjection.IServiceCollection AddLaunchPadValidationResults(this global::Microsoft.Extensions.DependencyInjection.IServiceCollection services)");
        sb.AppendLine("    {");
        for (var index = 0; index < unions.Length; index++)
        {
            sb.Append("        global::Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddSingleton<")
              .Append(ResultInterface)
              .Append('<')
              .Append(unions[index])
              .Append(">, Result")
              .Append(index)
              .AppendLine(">(services);");
        }

        sb.AppendLine("        return services;");
        sb.AppendLine("    }");
        for (var index = 0; index < unions.Length; index++)
        {
            sb.AppendLine();
            sb.Append("    private sealed class Result").Append(index).Append(" : ").Append(ResultInterface).Append('<').Append(unions[index]).AppendLine(">");
            sb.AppendLine("    {");
            sb.Append("        public ")
              .Append(unions[index])
              .Append(" Create(global::")
              .Append(UnprocessableEntity)
              .Append(" problem) => new ")
              .Append(unions[index])
              .AppendLine("(problem);");
            sb.AppendLine("    }");
        }

        sb.AppendLine("}");
        output.AddSource("LaunchPadValidationResults.g.cs", sb.ToString());
    }

    private sealed record ValidatedRequestModel(string? Result, DiagnosticInfo? Diagnostic);
}
