using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using Repository.Tests.Scaffolding;

namespace Repository.Tests;

/// <summary>
///     A test needs Docker where it is given something that says <c>INeedsDocker</c> (<c>foundation/test/Shared/Docker.cs</c>). One that starts a container
///     in another way would fail without Docker, where it should be skipped, and run in <c>mise run test:quick</c>.
/// </summary>
public class ContainerTests
{
    private const string Marker = "INeedsDocker";
    private const string SqlServer = "SqlServerContainer";

    [Test]
    public async Task Should_Start_Containers_Only_In_What_Says_So()
    {
        var types = RepositoryFiles.Tracked
                                   .Where(static z => z.EndsWith(".cs", StringComparison.Ordinal) && z.Contains("test/", StringComparison.Ordinal))
                                   .SelectMany(static z => Types(RepositoryFiles.Read(z)).Select(type => (File: z, Type: type)))
                                   .ToArray();
        var declared = Declared(types.Select(static z => z.Type));

        // Those there are say that the test still knows what to look for.
        await types.Count(static z => Says(z.Type) && Uses(z.Type).Any()).Should().BeGreaterThan(3);
        await types.SelectMany(z => Undeclared(z.Type, declared).Select(use => $"{z.File}: {use}")).Should().BeEmpty();
    }

    [Test]
    [Arguments("using Testcontainers.PostgreSql; class Tests { void Run() => new PostgreSqlBuilder(\"postgres\").Build(); }", "Tests uses PostgreSqlBuilder")]
    [Arguments("using Testcontainers.PostgreSql; class Database : INeedsDocker { object _container = new PostgreSqlBuilder(\"postgres\"); }", null)]
    [Arguments("using DotNet.Testcontainers.Builders; class Outer : INeedsDocker { class Inner { object _container = new ContainerBuilder(\"redis\"); } }", null)]
    [Arguments("using Autofac; class Tests { object _container = new ContainerBuilder(); }", null)]
    [Arguments("class Tests { SqlServerContainer _container = new(); }", "Tests uses SqlServerContainer")]
    [Arguments("class Tests { void Run() => DistributedApplicationTestingBuilder.CreateAsync(null); }", "Tests uses DistributedApplicationTestingBuilder")]
    [Arguments("class Database : INeedsDocker; class Tests { Database _database = new Database(); }", "Tests makes a Database itself, so nothing knows that it needs Docker")]
    [Arguments("class Database : INeedsDocker; class Tests { void Run() { Database database = new(); } }", "Tests makes a Database itself, so nothing knows that it needs Docker")]
    [Arguments("class Database : INeedsDocker; class Special : Database; class Tests { object _database = new Special(); }", "Tests makes a Special itself, so nothing knows that it needs Docker")]
    [Arguments("class Database : INeedsDocker; class Special : Database { object _container = new PostgreSqlBuilder(\"postgres\"); }", null)]
    [Arguments("class Tests { void Run() { PostgreSqlBuilder builder = new(\"postgres\"); } }", "Tests uses PostgreSqlBuilder")]
    [Arguments("class Tests { object _builder = new Testcontainers.PostgreSql.PostgreSqlBuilder(\"postgres\"); }", "Tests uses PostgreSqlBuilder")]
    [Arguments("class Base; class Database : Base, INeedsDocker; class Tests { [ClassDataSource<Database>] public required Base Given { get; init; } }", "Tests is given a Database as a Base, so nothing knows that it needs Docker")]
    [Arguments("class Database : INeedsDocker; class Tests { [ClassDataSource<Database>] public required Database Given { get; init; } }", "Tests is given a Database and has no tests, so nothing knows that what is given a Tests needs Docker")]
    [Arguments("class Database : INeedsDocker; class Tests { [ClassDataSource<Database>] public required Database Given { get; init; } [Test] public void Run() { } }", null)]
    [Arguments("class Database : INeedsDocker; abstract class Tests { [ClassDataSource<Database>] public required Database Given { get; init; } }", null)]
    [Arguments("class Database : INeedsDocker; class Tests { Lazy<Database> _database = new(() => new()); }", "Tests makes a Database itself, so nothing knows that it needs Docker")]
    [Arguments("using Testcontainers.PostgreSql; class Tests { object _text = new StringBuilder(); object _address = new UriBuilder(); }", null)]
    public async Task Should_Find_A_Container_Nobody_Knows_Of(string source, string? found)
    {
        var types = Types(source).ToArray();
        var declared = Declared(types);
        await types.SelectMany(z => Undeclared(z, declared)).Should().BeEquivalentTo(found is null ? Array.Empty<string>() : [found]);
    }

    private static IEnumerable<TypeDeclarationSyntax> Types(string source) => CSharpSyntaxTree.ParseText(source).GetRoot().DescendantNodes().OfType<TypeDeclarationSyntax>();

    private static IEnumerable<string> Undeclared(TypeDeclarationSyntax type, IReadOnlySet<string> declared) =>
    [
        .. type.AncestorsAndSelf().OfType<TypeDeclarationSyntax>().Any(z => declared.Contains(z.Identifier.Text)) ? [] : Uses(type).Select(z => $"{type.Identifier.Text} uses {z}"),
        .. Own<BaseObjectCreationExpressionSyntax>(type)
          .Select(Made)
          .Where(z => z is { } && declared.Contains(z))
          .Select(z => $"{type.Identifier.Text} makes a {z} itself, so nothing knows that it needs Docker"),
        // Only a test's own properties are looked at, by their type.
        .. Own<PropertyDeclarationSyntax>(type)
          .SelectMany(
               z => z.AttributeLists.SelectMany(static list => list.Attributes)
                     .SelectMany(static attribute => attribute.Name is GenericNameSyntax name ? name.TypeArgumentList.Arguments : [])
                     .Where(given => declared.Contains(given.ToString()))
                     .Select(given => (Type: z.Type.ToString(), Given: given))
           )
          .Where(z => !declared.Contains(z.Type) || !( declared.Contains(type.Identifier.Text) || HasTests(type) ))
          .Select(
               z => declared.Contains(z.Type)
                   ? $"{type.Identifier.Text} is given a {z.Given} and has no tests, so nothing knows that what is given a {type.Identifier.Text} needs Docker"
                   : $"{type.Identifier.Text} is given a {z.Given} as a {z.Type}, so nothing knows that it needs Docker"
           ),
    ];

    // Or classes that derive from it have them.
    private static bool HasTests(TypeDeclarationSyntax type) =>
        type.Modifiers.Any(SyntaxKind.AbstractKeyword)
     || Own<MethodDeclarationSyntax>(type).Any(static z => z.AttributeLists.SelectMany(static list => list.Attributes).Any(static attribute => attribute.Name.ToString() == "Test"));

    // Those that say so, and what derives from them.
    private static HashSet<string> Declared(IEnumerable<TypeDeclarationSyntax> types)
    {
        var all = types.ToArray();
        var declared = new HashSet<string>(StringComparer.Ordinal) { Marker };
        while (all.Any(z => z.BaseList?.Types.Any(type => declared.Contains(type.Type.ToString())) == true && declared.Add(z.Identifier.Text))) { }

        declared.Remove(Marker);
        return declared;
    }

    // The name of the type that is made, which `new()` takes from the declaration it is in.
    private static string? Made(BaseObjectCreationExpressionSyntax made)
    {
        var type = made is ObjectCreationExpressionSyntax { Type: var named }
            ? named
            : made.Parent switch
            {
                EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax variable } } => variable.Type,
                EqualsValueClauseSyntax { Parent: PropertyDeclarationSyntax property } => property.Type,
                ArrowExpressionClauseSyntax { Parent: PropertyDeclarationSyntax property } => property.Type,
                ArrowExpressionClauseSyntax { Parent: MethodDeclarationSyntax method } => method.ReturnType,
                // That of a Lazy or a Func.
                LambdaExpressionSyntax lambda => lambda.FirstAncestorOrSelf<VariableDeclarationSyntax>()?.Type is GenericNameSyntax { TypeArgumentList.Arguments: [.., var last] } ? last : null,
                _ => null,
            };
        return type is QualifiedNameSyntax qualified ? qualified.Right.Identifier.Text : type?.ToString().TrimEnd('?');
    }

    // What starts a container: a builder of Testcontainers or Aspire, or LaunchPad's SQL Server, which is made of one itself.
    private static IEnumerable<string> Uses(TypeDeclarationSyntax type)
    {
        if (type.Identifier.Text == SqlServer) return [];
        var testcontainers = type.SyntaxTree.GetCompilationUnitRoot().Usings.Any(static z => z.Name?.ToString().Contains("Testcontainers", StringComparison.Ordinal) == true);
        return Own<IdentifierNameSyntax>(type)
              .Select(static z => z.Identifier.Text)
              .Where(static z => z is SqlServer or "DistributedApplicationTestingBuilder")
              .Concat(
                   Own<BaseObjectCreationExpressionSyntax>(type)
                      .Select(Made)
                      .OfType<string>()
                      .Where(z => z is "PostgreSqlBuilder" or "FlociAzBuilder" or "NetworkBuilder"
                               || ( testcontainers && z.EndsWith("Builder", StringComparison.Ordinal) && z is not ( "StringBuilder" or "UriBuilder" ) && !z.EndsWith("ConnectionStringBuilder", StringComparison.Ordinal) ))
               )
              .Distinct();
    }

    // Not those of the types inside it, which are looked at themselves.
    private static IEnumerable<T> Own<T>(TypeDeclarationSyntax type)
        where T : SyntaxNode => type.DescendantNodes().OfType<T>().Where(z => z.Ancestors().OfType<TypeDeclarationSyntax>().First() == type);

    private static bool Says(TypeDeclarationSyntax type) => type.BaseList?.Types.Any(static z => z.Type.ToString() == Marker) == true;
}
