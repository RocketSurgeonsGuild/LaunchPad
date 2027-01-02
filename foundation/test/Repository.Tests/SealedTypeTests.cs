using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Repository.Tests.Scaffolding;

namespace Repository.Tests;

/// <summary>
///     Sealing a public type is a breaking change once it is released, and opening one is not. So a public class or record of a package is
///     sealed, static or abstract, or its documentation says what is derived from it.
/// </summary>
public partial class SealedTypeTests
{
    [Test]
    public async Task Should_Seal_Every_Public_Type_That_Nothing_Is_Meant_To_Derive_From()
    {
        string[] files = [.. RepositoryFiles.Tracked.Where(z => SourceFile().IsMatch(z))];
        await files.Length.Should().BeGreaterThan(100);

        await Open(files.Select(z => (z, RepositoryFiles.Read(z)))).Should().BeEmpty();
    }

    [Test]
    [Arguments("public class Launch;", "Sample.Launch")]
    [Arguments("public record Launch(string Name);", "Sample.Launch")]
    [Arguments("public partial class Launch<T>;", "Sample.Launch`1")]
    [Arguments("public static class Launches { public class Launch; }", "Sample.Launches.Launch")]
    [Arguments("public interface ILaunches { class Launch; }", "Sample.ILaunches.Launch")]
    [Arguments("/// <summary>A launch. A store has a type derived from it.</summary>\npublic partial class Launch; public partial class Launch { public class Pad; }", "Sample.Launch.Pad")]
    [Arguments("/// <summary>A launch. Nothing about deriving.</summary>\npublic class Launch;", "Sample.Launch")]
    [Arguments("public sealed class Launch;", null)]
    [Arguments("public abstract class Launch;", null)]
    [Arguments("public static class Launch;", null)]
    [Arguments("public closed class Launch;", null)]
    [Arguments("public readonly record struct Launch(string Name);", null)]
    [Arguments("class Launch; internal class Pad; internal static class Pads { public class Pad; }", null)]
    [Arguments("public static class Launches { private class Launch; protected internal sealed class Pad; }", null)]
    [Arguments("public partial class Launch; sealed partial class Launch;", null)]
    [Arguments("/// <summary>A launch.</summary>\n/// <remarks>A store can return a type derived from\n///     it.</remarks>\npublic class Launch;", null)]
    public async Task Should_Find_A_Type_That_Is_Open(string source, string? type)
    {
        string[] expected = type is null ? [] : [$"{type} is open: seal it, or say in its documentation what is derived from it"];
        await Open([("Launch.cs", $"namespace Sample;\n{source}")]).Should().BeEquivalentTo(expected);
    }

    private static IEnumerable<string> Open(IEnumerable<(string Path, string Text)> files) =>
        files.SelectMany(z => CSharpSyntaxTree.ParseText(z.Text, new(LanguageVersion.Preview)).GetRoot().DescendantNodes().OfType<TypeDeclarationSyntax>().Select(type => (Project: Project(z.Path), Type: type)))
              .Where(z => z.Type is ClassDeclarationSyntax || z.Type.IsKind(SyntaxKind.RecordDeclaration))
             // the parts of a type are one type
             .GroupBy(z => (z.Project, Name: Name(z.Type)), z => z.Type)
             .Where(z => IsPublic(z) && !z.Any(IsClosed) && !z.Any(SaysWhatDerives))
             .Select(z => $"{z.Key.Name} is open: seal it, or say in its documentation what is derived from it");

    private static string Project(string path) => string.Join('/', path.Split('/').Take(3));

    private static string Name(TypeDeclarationSyntax type) =>
        string.Join('.', type.Ancestors().OfType<BaseNamespaceDeclarationSyntax>().Select(z => z.Name.ToString()).Reverse().Concat(type.AncestorsAndSelf().OfType<TypeDeclarationSyntax>().Select(Identifier).Reverse()));

    private static string Identifier(TypeDeclarationSyntax type) => type.TypeParameterList is { Parameters.Count: var count } ? $"{type.Identifier.Text}`{count}" : type.Identifier.Text;

    // A type an application can name: it and the types around it are public. One part says so, and a member of an interface doesn't have to.
    private static bool IsPublic(IEnumerable<TypeDeclarationSyntax> parts) =>
        parts.Any(part => part.AncestorsAndSelf().OfType<TypeDeclarationSyntax>().All(z => z.Modifiers.Any(SyntaxKind.PublicKeyword) || z.Parent is InterfaceDeclarationSyntax && !z.Modifiers.Any(SyntaxKind.PrivateKeyword) && !z.Modifiers.Any(SyntaxKind.InternalKeyword)));

    private static bool IsClosed(TypeDeclarationSyntax type) => type.Modifiers.Any(z => z.Text is "sealed" or "static" or "abstract" or "closed");

    private static bool SaysWhatDerives(TypeDeclarationSyntax type) => Derived().IsMatch(DocumentationLine().Replace(type.GetLeadingTrivia().ToFullString(), " "));

    // The code the generators write into a project (Sources) is not what a package exports, and the showcase's applications are no packages.
    [GeneratedRegex(@"^(?!showcase/)[^/]+/src/(?!.*/Sources/).+\.cs$")]
    private static partial Regex SourceFile();

    [GeneratedRegex(@"\s*\r?\n\s*///\s*|\s+")]
    private static partial Regex DocumentationLine();

    [GeneratedRegex("types? derived from (this|it)")]
    private static partial Regex Derived();
}
