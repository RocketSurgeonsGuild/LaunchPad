using System.Text.RegularExpressions;
using System.Xml.Linq;
using Build;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Repository.Tests.Scaffolding;

namespace Repository.Tests;

/// <summary>
///     LaunchPad writes the templates into an application, whose coverage report leaves them out. LaunchPad's own has those that decide
///     something, which <c>eng/MeasuredTemplates.targets</c> lists.
/// </summary>
public class MeasuredTemplateTests
{
    private const string Extension = ".cs.template";

    // Templates that decide something and aren't measured, each with the reason.
    private static readonly Dictionary<string, string> Unmeasured = new()
    {
        ["LaunchPadBrowserConsoleLoggingJoint"] = "runs in a browser only",
        ["LaunchPadWebAssemblyEnvironmentLoggingJoint"] = "runs in a browser only",
        ["LaunchPadWebAssemblyOtlpExporterJoint"] = "runs in a browser only",
    };

    private static IReadOnlyList<(string Name, string Text)> Templates { get; } =
        [.. RepositoryFiles.Tracked.Where(path => path.EndsWith(Extension, StringComparison.Ordinal)).Select(path => (Path.GetFileName(path)[..^Extension.Length], RepositoryFiles.Read(path)))];

    [Test]
    public async Task Should_Measure_Every_Template_That_Decides_Something()
    {
        var listed = CoverageFloors.Templates(XDocument.Parse(RepositoryFiles.Read("eng/MeasuredTemplates.targets"))).Concat(Unmeasured.Keys).ToArray();
        var decide = Templates.Where(template => Decides(template.Text)).Select(template => template.Name).ToArray();

        await listed.Should().HaveDistinctItems();
        // One of these needs a line in eng/MeasuredTemplates.targets, a test that runs it, and a floor in build/coverage-floors.json.
        await decide.Except(listed).Should().BeEmpty();
        // These are gone, or decide nothing any more: take them, and their floors, out.
        await listed.Except(decide).Should().BeEmpty();
    }

    [Test]
    [Arguments("if (services.Count > 0) Add();", true)]
    [Arguments("var name = services.Count > 0 ? \"a\" : \"b\";", true)]
    [Arguments("var name = this.name ?? \"a\";", true)]
    [Arguments("name ??= \"a\";", true)]
    [Arguments("var name = this.name?.Length;", true)]
    [Arguments("var both = one && two;", true)]
    [Arguments("var either = one || two;", true)]
    [Arguments("foreach (var service in services) Add(service);", true)]
    [Arguments("for (;;) Add();", true)]
    [Arguments("while (one) Add();", true)]
    [Arguments("do Add(); while (one);", true)]
    [Arguments("var name = one switch { true => \"a\", _ => \"b\" };", true)]
    [Arguments("switch (name) { case \"a\": Add(); break; }", true)]
    [Arguments("try { Add(); } catch (Exception) { Remove(); }", true)]
    [Arguments("var is1Or2 = number is 1 or 2;", true)]
    [Arguments("var includes = options is { Include: true };", true)]
    [Arguments("services.Add(provider => new Launches(provider));", false)]
    [Arguments("Add(one is Two);", true)]
    [Arguments("Add(all.Where(z => z.Count > 0));", true)]
    [Arguments("// if (one) Add();\nAdd();", false)]
    public async Task Should_See_What_Decides(string body, bool decides) => await Decides($"class Joint {{ void Register() {{ {body} }} }}").Should().BeEqualTo(decides);

    // An application's report leaves out a type that has these two, whatever settings it is made with: the first is what coverage tools
    // leave out, the other what they, and analyzers, know as generated code.
    [Test]
    public async Task Should_Leave_Every_Template_Out_Of_The_Report_Of_An_Application()
    {
        await Templates.Count.Should().BeGreaterThan(40);

        var types = Templates.SelectMany(template => CSharpSyntaxTree.ParseText(template.Text).GetRoot().DescendantNodes().OfType<BaseTypeDeclarationSyntax>().Select(type => (template.Name, Type: type)))
                             .Where(type => type.Type.Parent is not BaseTypeDeclarationSyntax)
                             // The parts of a type can be in several templates. Its attributes are on the one of its name, which an application that
                             // gets one of the others has too.
                             .GroupBy(type => type.Type.Identifier.Text, StringComparer.Ordinal)
                             .Select(parts => parts.Any(part => part.Name == parts.Key) ? parts.Where(part => part.Name == parts.Key) : parts);
        await types.Where(parts => !( parts.Any(part => Has(part.Type, "ExcludeFromCodeCoverage")) && parts.Any(part => Has(part.Type, "GeneratedCode")) ))
                   .Select(parts => $"{parts.First().Type.Identifier.Text} in {string.Join(", ", parts.Select(part => part.Name))}")
                   .Should()
                   .BeEmpty();
    }

    // The switch is for the tests: a file of a package that names it would take the attributes from applications too.
    [Test]
    public async Task Should_Name_The_Switch_In_No_Package() =>
        await RepositoryFiles.Tracked.Where(path => Regex.IsMatch(path, @"^[a-z]+/src/.+\.(props|targets|csproj)$"))
                             .Where(path => RepositoryFiles.Read(path).Contains("MeasuredTemplate", StringComparison.Ordinal))
                             .Should()
                             .BeEmpty();

    private static bool Has(BaseTypeDeclarationSyntax type, string attribute) =>
        type.AttributeLists.SelectMany(list => list.Attributes).Any(z => z.Name.ToString().EndsWith($".{attribute}", StringComparison.Ordinal));

    private static bool Decides(string text) =>
        CSharpSyntaxTree.ParseText(text, new(LanguageVersion.Preview))
                        .GetRoot()
                        .DescendantNodes()
                        .Any(node => node is IfStatementSyntax
                                 or ConditionalExpressionSyntax
                                 or ConditionalAccessExpressionSyntax
                                 or SwitchStatementSyntax
                                 or SwitchExpressionSyntax
                                 or CommonForEachStatementSyntax
                                 or ForStatementSyntax
                                 or WhileStatementSyntax
                                 or DoStatementSyntax
                                 or CatchClauseSyntax
                                 or IsPatternExpressionSyntax
                          || node.Kind() is SyntaxKind.LogicalAndExpression or SyntaxKind.LogicalOrExpression or SyntaxKind.CoalesceExpression or SyntaxKind.CoalesceAssignmentExpression
                                 or SyntaxKind.IsExpression or SyntaxKind.EqualsExpression or SyntaxKind.NotEqualsExpression
                                 or SyntaxKind.LessThanExpression or SyntaxKind.LessThanOrEqualExpression or SyntaxKind.GreaterThanExpression or SyntaxKind.GreaterThanOrEqualExpression);
}
