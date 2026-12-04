using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Rocket.Surgery.LaunchPad.Validation.Analyzers.Model;

namespace Rocket.Surgery.LaunchPad.Validation.Analyzers;

/// <summary>
///     LPAD3002: <c>IValidate&lt;T&gt;</c> of a type that has an asynchronous rule. Such a type has only an <c>IValidateAsync&lt;T&gt;</c>, so the
///     synchronous one would compile and then not be found when it is asked for.
/// </summary>
/// <remarks>
///     Whether a type is validated asynchronously is read from its generated validator, in this compilation or in the assembly that declares
///     the type: it is an <c>IValidateAsync</c> and not an <c>IValidate</c>.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class SynchronousValidationAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [Diagnostics.SynchronousUseOfAsyncValidator];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.RegisterSyntaxNodeAction(Analyze, SyntaxKind.GenericName);
    }

    private static void Analyze(SyntaxNodeAnalysisContext context)
    {
        var name = (GenericNameSyntax)context.Node;
        if (name.Identifier.ValueText != "IValidate") return;
        if (AsynchronousTarget(context.SemanticModel.GetSymbolInfo(name, context.CancellationToken).Symbol as INamedTypeSymbol, context.Compilation) is not { } target)
        {
            return;
        }

        context.ReportDiagnostic(
            Diagnostic.Create(Diagnostics.SynchronousUseOfAsyncValidator, name.GetLocation(), target.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat))
        );
    }

    /// <summary>The type an <c>IValidate&lt;T&gt;</c> is of, when that type is validated asynchronously only.</summary>
    internal static INamedTypeSymbol? AsynchronousTarget(INamedTypeSymbol? type, Compilation? compilation = null)
    {
        if (type is not { TypeArguments: [INamedTypeSymbol target] } || !ValidationSymbols.Is(type.OriginalDefinition, ValidationSymbols.RuntimeNamespace, "IValidate"))
        {
            return null;
        }

        var @namespace = TargetReader.NamespaceOf(target);
        var prefix = @namespace.Length == 0 ? "" : @namespace + ".";
        var validator = target.ContainingAssembly?.GetTypeByMetadataName(prefix + TargetReader.ValidatorName(target));
        if (validator is not null && !TargetReader.ImplementsSynchronous(validator)) return target;

        // The validator this compilation writes for a type of another assembly it adds rules to: it is the one registered for the type.
        var added = compilation?.Assembly.GetTypeByMetadataName(prefix + TargetReader.ValidatorName(target, compilation.Assembly));
        return added is not null && !TargetReader.ImplementsSynchronous(added) ? target : null;
    }
}
