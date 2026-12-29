using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Authorization;

/// <summary>
///     Refusals as union cases: for the response of each mediator request, writes what makes its <c>Unauthorized</c> and its <c>Forbidden</c>
///     case, and registers it.
/// </summary>
/// <remarks>
///     The check of <c>Rocket.Surgery.LaunchPad.Authorization</c> is generic, so it can't make a case of a response it doesn't know: it resolves
///     an <c>IAuthorizationRefusal&lt;TResponse&gt;</c>, and throws where there is none. The generator writes one for each response that has the
///     cases, whether its request has a rule or not, as a request without one is refused too. It writes no rules: the check reads those from the
///     attributes. The registrations, <c>AddLaunchPadAuthorizationRefusals</c>, are written only where Foundation's
///     <c>LaunchPadAuthorizationRefusalsJoint</c> template, which calls them, is. A response without the cases is LPAD6002, from
///     <see cref="AuthorizationAnalyzer" />.
/// </remarks>
[Generator]
public sealed class AuthorizationRefusalGenerator : IIncrementalGenerator
{
    private const string Namespace = "Rocket.Surgery.LaunchPad.Foundation.Generated";
    private const string RefusalInterface = "global::" + AccessStatements.Package + ".IAuthorizationRefusal";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        // A template is the project's own source, so this generator sees it.
        var hasJoint = context.CompilationProvider.Select(static (compilation, _) => compilation.Assembly.GetTypeByMetadataName(Namespace + ".LaunchPadAuthorizationRefusalsJoint") is { });
        var refusals = context
                      .SyntaxProvider.CreateSyntaxProvider(static (node, _) => node is TypeDeclarationSyntax { BaseList: { } }, static (syntax, cancellationToken) => Read(syntax, cancellationToken))
                      .Where(static refusal => refusal is { })
                      .Select(static (refusal, _) => refusal!)
                      .WithTrackingName("RefusedResponses")
                      .Collect()
                      .Combine(hasJoint)
                      .Select(
                           static (pair, _) => pair.Right
                               ? pair.Left.Distinct().OrderBy(refusal => refusal.Response, StringComparer.Ordinal).ToEquatableArray()
                               : (EquatableArray<Refusal>?)null
                       )
                      .WithTrackingName("AuthorizationRefusals");
        context.RegisterSourceOutput(refusals, static (output, model) => Emit(output, model));
    }

    private static Refusal? Read(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        if (context.SemanticModel.GetDeclaredSymbol(context.Node, cancellationToken) is not INamedTypeSymbol { IsAbstract: false } request) return null;
        if (RefusalCases.ResponseOf(request) is not { } response || RefusalCases.Read(response) is not { Unauthorized: { } unauthorized, Forbidden: { } forbidden } cases) return null;

        // A response the registrations can't name can't be one of a request the mediator sends, which names it as well.
        return context.SemanticModel.Compilation.IsSymbolAccessibleWithin(cases.Union, request.ContainingAssembly)
            ? new(response.WithNullableAnnotation(NullableAnnotation.NotAnnotated).FullyQualified(), cases.Union.WithNullableAnnotation(NullableAnnotation.NotAnnotated).FullyQualified(), unauthorized, forbidden)
            : null;
    }

    private static void Emit(SourceProductionContext output, EquatableArray<Refusal>? model)
    {
        if (model is not { } refusals) return;

        var version = $"global::System.CodeDom.Compiler.GeneratedCode(\"{AssemblyInfo.Project.AssemblyName}\", \"{AssemblyInfo.Attributes.FileVersion}\")";
        var registrations = new StringBuilder();
        var classes = new StringBuilder();
        for (var index = 0; index < refusals.Length; index++)
        {
            var (response, union, unauthorized, forbidden) = refusals[index];
            registrations.AppendLine(
                $"        global::Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddSingleton<{RefusalInterface}<{response}>, Refusal{index}>(services);"
            );
            // The cast picks the case's constructor: Problem holds either case, in a union that has it beside one of them too.
            classes.Append(
                $$"""

                      private sealed class Refusal{{index}} : {{RefusalInterface}}<{{response}}>
                      {
                          public {{response}} Create(global::{{AccessStatements.Unauthorized}} problem) => new {{union}}(({{unauthorized}})problem);
                          public {{response}} Create(global::{{AccessStatements.Forbidden}} problem) => new {{union}}(({{forbidden}})problem);
                      }

                  """
            );
        }

        output.AddSource(
            "LaunchPadAuthorizationRefusals.g.cs",
            $$"""
              // <auto-generated/>
              #nullable enable
              namespace {{Namespace}};

              /// <summary>
              ///     Registers what refuses the requests of this assembly: the <c>Unauthorized</c> and the <c>Forbidden</c> case of each response.
              /// </summary>
              [{{version}}, global::Microsoft.CodeAnalysis.EmbeddedAttribute, global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
              internal static class LaunchPadAuthorizationRefusals
              {
                  /// <summary>
                  ///     Registers the refusal of each response, unless one is registered already.
                  /// </summary>
                  /// <param name="services">The services.</param>
                  /// <returns>The services.</returns>
                  internal static global::Microsoft.Extensions.DependencyInjection.IServiceCollection AddLaunchPadAuthorizationRefusals(this global::Microsoft.Extensions.DependencyInjection.IServiceCollection services)
                  {
              {{registrations}}        return services;
                  }
              {{classes}}}

              """
        );
    }

    /// <summary>
    /// 
    /// </summary>
    /// <summary>What the class that refuses one response is written from.</summary>
    /// <param name="Response">The response as the request declares it.</param>
    /// <param name="Union">The union, which differs from the response for a nullable struct.</param>
    private sealed record Refusal(string Response, string Union, string Unauthorized, string Forbidden);
}
