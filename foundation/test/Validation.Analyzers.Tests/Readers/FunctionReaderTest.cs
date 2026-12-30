using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.LaunchPad.Analyzers.Validation.Model;
using Rocket.Surgery.LaunchPad.Generation;
using Rocket.Surgery.LaunchPad.Validation;

namespace Validation.Analyzers.Tests.Readers;

/// <summary>Asks one of the parts that read a <c>Validate</c>, without a generator, what it reads.</summary>
public abstract class FunctionReaderTest
{
    private const string Types = """
        #nullable enable
        using System;
        using System.Collections.Generic;
        using System.Text.RegularExpressions;
        using System.Threading;
        using System.Threading.Tasks;
        using Rocket.Surgery.LaunchPad.Validation;
        using Rocket.Surgery.LaunchPad.Validation.Rules;

        namespace Sample;

        public sealed record Engine(string Name, double Thrust);
        public readonly record struct Slot(int Number);
        public sealed record Request(string Name, int Budget, Engine Main, Slot Slot, Slot? NextSlot, Engine[] Engines, string[] Tags);

        """;

    // The source of a case is C# that compiles, but for what it names.
    private static readonly Lazy<CSharpCompilation> Empty = new(
        () => CSharpCompilation.Create(
            "Application",
            // What marks the request of a received event is known by its name.
            [CSharpSyntaxTree.ParseText("namespace Rocket.Surgery.LaunchPad.Events; public interface IReceivedEvent;", new CSharpParseOptions(LanguageVersion.Preview))],
            [.. ReferenceAssemblies.Net, ReferenceAssemblies.Of(typeof(IValidator<>).Assembly.Location)],
            new(OutputKind.DynamicallyLinkedLibrary)
        )
    );

    internal static SemanticModel Compile(string source, params string[] expectedErrors)
    {
        var tree = CSharpSyntaxTree.ParseText(Types + source, new CSharpParseOptions(LanguageVersion.Preview));
        var compilation = Empty.Value.AddSyntaxTrees(tree);
        string[] errors = [.. compilation.GetDiagnostics().Where(static d => d.Severity == DiagnosticSeverity.Error).Select(static d => d.ToString()).Where(d => !expectedErrors.Any(d.Contains))];
        return errors.Length > 0 ? throw new InvalidOperationException(string.Join('\n', errors)) : compilation.GetSemanticModel(tree);
    }

    /// <summary>What a <c>Validate</c> of a request declares in its body.</summary>
    internal static ContributorResult Read(string body, params string[] expectedErrors)
    {
        var model = Compile($$"""public static partial class Rules { private static void Validate(IValidationBuilder<Request> v) { {{body}} } }""", expectedErrors);
        return FunctionReader.Read(Validate(model), model, CancellationToken.None)!;
    }

    internal static MethodDeclarationSyntax Validate(SemanticModel model) =>
        model.SyntaxTree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().First(static z => z.Identifier.ValueText == "Validate");

    /// <summary>The chain that <c>v.Ensure(x => x.Member)</c> and the calls after it are read into, and what was reported.</summary>
    internal static (RuleChain Chain, RuleMethodBuilder Into, FunctionContext Context) Chain(string member, string calls, params string[] expectedErrors)
    {
        var model = Compile(
            $$"""
              public static partial class Rules
              {
                  private static readonly Regex Own = new("^x$");
                  private static string Computed => "x";
                  private static bool IsRound(int value) => value % 10 == 0;
                  private static void Validate(IValidationBuilder<Request> v) => v.Ensure(x => x.{{member}}){{calls}};
              }
              """,
            expectedErrors
        );
        var function = Validate(model);
        var target = model.Compilation.GetTypeByMetadataName("Sample.Request")!;
        var type = target.GetMembers(member).OfType<IPropertySymbol>().Single().Type;
        var context = new FunctionContext(model, function.SpanStart);
        var into = new RuleMethodBuilder(member, type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat), "Validate" + member);
        var scope = new RuleScope("v", "__instance", target, [], null, "");
        var chain = new RuleChain(member, null, "", scope.ValueOf(member));
        new ChainReader(context, scope, into, type, chain).Read(Calls(function.ExpressionBody!.Expression));
        return (chain, into, context);
    }

    // The calls of a chain after the first, in order.
    private static List<InvocationExpressionSyntax> Calls(ExpressionSyntax expression)
    {
        var calls = new List<InvocationExpressionSyntax>();
        while (expression is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access } invocation)
        {
            calls.Insert(0, invocation);
            expression = access.Expression;
        }

        return [.. calls.Skip(1)];
    }

    /// <summary>The ID and message of each problem, in order.</summary>
    internal static string[] Messages(IEnumerable<DiagnosticInfo> diagnostics) =>
        [.. diagnostics.Select(static z => z.ToDiagnostic()).Select(static z => z.Id + ": " + z.GetMessage(System.Globalization.CultureInfo.InvariantCulture))];
}
