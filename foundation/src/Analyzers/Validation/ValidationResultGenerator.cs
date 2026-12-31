using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Events;
using Rocket.Surgery.LaunchPad.Analyzers.Mediator;

namespace Rocket.Surgery.LaunchPad.Analyzers.Validation;

/// <summary>
///     Validation as a union case: for each mediator request, writes what makes the <c>UnprocessableEntity</c> case of its
///     response, and registers it.
/// </summary>
/// <remarks>
///     <para>
///         The validation behavior (Foundation's <c>LaunchPadValidatorBehavior</c> template, in each Keryx host) answers an invalid request
///         with its response's <c>UnprocessableEntity</c> case. It is generic, so it can't make that case of a response it doesn't know: it
///         resolves an <c>IUnprocessableEntityResult&lt;TResponse&gt;</c>, which this generator writes for the response union of every
///         request that answers once, since any request may have a validator, and registers in <c>AddLaunchPadValidationResults</c>, the extension
///         Foundation's <c>LaunchPadValidationResultsJoint</c> template calls. The registrations are written only where that joint is.
///     </para>
///     <para>
///         For a response that can't carry the failures (it isn't a union, or the union has neither an <c>UnprocessableEntity</c> nor a
///         <c>Problem</c> case) nothing is written, and the behavior throws. Where the request has rules, <see cref="ValidatorGenerator" />,
///         which knows them all, reports it as LPAD1045. The <c>Outcome</c> of a received event carries them as its <c>Reject</c>, which
///         <c>ReceivedEventRejection</c> of LaunchPad.Events.Consumers makes.
///     </para>
/// </remarks>
[Generator]
public sealed class ValidationResultGenerator : IIncrementalGenerator
{
    private const string UnprocessableEntity = "Rocket.Surgery.LaunchPad.Foundation.UnprocessableEntity";
    private const string ResultInterface = "global::Rocket.Surgery.LaunchPad.Foundation.IUnprocessableEntityResult";
    private const string Outcome = "global::" + EventNames.Outcome;
    private const string RegistrationNamespace = "Rocket.Surgery.LaunchPad.Foundation.Generated";
    private const string RegistrationJoint = RegistrationNamespace + ".LaunchPadValidationResultsJoint";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        // Any mediator request may have a validator (its attributes, a Validate function, the rules of what it derives from), so the response of each can answer a failure.
        var enabled = context
                     .AnalyzerConfigOptionsProvider.Select(static (options, _) => Model.ValidationSymbols.IsEnabled(options.GlobalOptions))
                     .Combine(context.CompilationProvider.Select(static (compilation, _) => Model.ValidationSymbols.HasRuntime(compilation)))
                     .Select(static (pair, _) => pair.Left && pair.Right);
        var requests = context
                      .SyntaxProvider.CreateSyntaxProvider(
                           static (node, _) => node is TypeDeclarationSyntax { BaseList: { } },
                           static (syntaxContext, _) => Read(syntaxContext)
                       )
                      .Where(static union => union is { })
                      .Select(static (union, _) => union!)
                      .Combine(enabled)
                      .Where(static pair => pair.Right)
                      .Select(static (pair, _) => pair.Left)
                      .WithTrackingName("ValidatedRequests");

        // The registrations, where the template's joint that calls them is: a template is the project's own source, so this generator sees it.
        var hasRegistrationJoint = context.CompilationProvider.Select(static (compilation, _) => compilation.Assembly.GetTypeByMetadataName(RegistrationJoint) is { });
        var registrations = requests
                           .Collect()
                           .Combine(hasRegistrationJoint)
                           .Select(
                                static (pair, _) => pair.Right
                                    ? pair.Left.Distinct().OrderBy(result => result.Response, StringComparer.Ordinal).ToEquatableArray()
                                    : (EquatableArray<ValidatedResponse>?)null
                            )
                           .WithTrackingName("ValidationResults");
        context.RegisterSourceOutput(registrations, static (output, results) => Emit(output, results));
    }

    // The response of a mediator request and the union that makes the failures that response.
    private static ValidatedResponse? Read(GeneratorSyntaxContext context)
    {
        var declaration = (TypeDeclarationSyntax)context.Node;
        return context.SemanticModel.GetDeclaredSymbol(declaration) is INamedTypeSymbol request
         && ValidatedResponses.IsRead(request, declaration)
         && Requests.AnsweredOnce(request) is { } response
         && ValidatedResponses.Carrier(response) is { } union
                ? new(response.WithNullableAnnotation(NullableAnnotation.NotAnnotated).FullyQualified(), union.WithNullableAnnotation(NullableAnnotation.NotAnnotated).FullyQualified())
                : null;
    }

    // AddLaunchPadValidationResults, which Foundation's LaunchPadValidationResultsJoint template calls: [Embedded] like the joint, so an
    // assembly never sees the copy a referenced assembly wrote for itself.
    private static void Emit(SourceProductionContext output, EquatableArray<ValidatedResponse>? results)
    {
        if (results is not { } responses) return;

        var writer = new SourceWriter();
        writer.Line("// <auto-generated/>");
        writer.Line("#nullable enable");
        writer.Line($"namespace {RegistrationNamespace};");
        writer.Line();
        writer.Line("/// <summary>");
        writer.Line("///     Registers what makes the <c>UnprocessableEntity</c> case of the response of each validated request of this assembly.");
        writer.Line("/// </summary>");
        writer.Line($"[global::System.CodeDom.Compiler.GeneratedCode(\"{AssemblyInfo.Project.AssemblyName}\", \"{AssemblyInfo.Attributes.FileVersion}\"), global::Microsoft.CodeAnalysis.EmbeddedAttribute, global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]");
        writer.Open("internal static class LaunchPadValidationResults");
        writer.Line("/// <summary>");
        writer.Line("///     Registers the result of each validated request's response, unless one is registered already.");
        writer.Line("/// </summary>");
        writer.Line("/// <param name=\"services\">The services.</param>");
        writer.Line("/// <returns>The services.</returns>");
        writer.Open("internal static global::Microsoft.Extensions.DependencyInjection.IServiceCollection AddLaunchPadValidationResults(this global::Microsoft.Extensions.DependencyInjection.IServiceCollection services)");
        for (var index = 0; index < responses.Length; index++)
        {
            writer.Line($"global::Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddSingleton<{ResultInterface}<{responses[index].Response}>, {( responses[index].Response == Outcome ? "global::" + EventNames.ReceivedEventRejection : $"Result{index}" )}>(services);");
        }

        writer.Line("return services;");
        writer.Close();
        for (var index = 0; index < responses.Length; index++)
        {
            if (responses[index].Response == Outcome) continue;
            writer.Line();
            writer.Open($"private sealed class Result{index} : {ResultInterface}<{responses[index].Response}>");
            writer.Line($"public {responses[index].Response} Create(global::{UnprocessableEntity} problem) => new {responses[index].Union}(problem);");
            writer.Close();
        }

        writer.Close();
        output.AddSource("LaunchPadValidationResults.g.cs", writer.ToString());
    }
}

/// <summary>A response that carries the failures of a request, as generated code names it.</summary>
/// <param name="Response">The response, which the mediator knows it by: <c>U?</c> for a nullable struct union.</param>
/// <param name="Union">The union that has the case.</param>
internal sealed record ValidatedResponse(string Response, string Union);
