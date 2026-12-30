using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Foundation.Tasks;

namespace Analyzers.Tests;

// The core of the MSBuild task that writes an application's JSON context: reading the manifests of the referenced assemblies.
public class JsonContextManifestTaskTests
{
    [Test]
    [Arguments("Sample.Core.RocketModel, Sample.Core, Version=1.0.0.0", "global::Sample.Core.RocketModel", "RocketModel")]
    [Arguments("Sample.Core.CreateRocket+Request, Sample.Core", "global::Sample.Core.CreateRocket.Request", "CreateRocketRequest")]
    [Arguments("Sample.Core.RocketModel[], Sample.Core", "global::Sample.Core.RocketModel[]", "RocketModelArray")]
    [Arguments("Sample.Core.RocketModel[][], Sample.Core", "global::Sample.Core.RocketModel[][]", "RocketModelArrayArray")]
    [Arguments(
        "System.Collections.Generic.List`1[[Sample.Core.CreateRocket+Request, Sample.Core]][], System.Private.CoreLib",
        "global::System.Collections.Generic.List<global::Sample.Core.CreateRocket.Request>[]",
        "ListOfCreateRocketRequestArray"
    )]
    [Arguments(
        "System.Collections.Generic.List`1[[Sample.Core.RocketModel, Sample.Core, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]], System.Private.CoreLib",
        "global::System.Collections.Generic.List<global::Sample.Core.RocketModel>",
        "ListOfRocketModel"
    )]
    [Arguments(
        "System.Collections.Generic.Dictionary`2[[System.String, System.Private.CoreLib],[Sample.Core.RocketModel, Sample.Core]]",
        "global::System.Collections.Generic.Dictionary<global::System.String, global::Sample.Core.RocketModel>",
        "DictionaryOfStringAndRocketModel"
    )]
    [Arguments("Sample.Core.Outer`1+Inner`1[[System.Int32],[System.String]]", "global::Sample.Core.Outer<global::System.Int32>.Inner<global::System.String>", "OuterInnerOfInt32AndString")]
    [Arguments("Sample.event.CreateRocket+class, Sample.Core", "global::Sample.@event.CreateRocket.@class", "CreateRocketclass")]
    [Arguments("Sample.Core.lock`1[[Sample.Core.object, Sample.Core]][], Sample.Core", "global::Sample.Core.@lock<global::Sample.Core.@object>[]", "lockOfobjectArray")]
    public async Task Should_Read_Serialized_Type_Names(string serialized, string typeName, string propertyName) =>
        await SerializedTypeName.Parse(serialized).Should().BeEqualTo((typeName, propertyName));

    [Test]
    public async Task Should_Skip_A_Name_It_Cannot_Read() => await SerializedTypeName.Parse("System.Collections.Generic.List`1[[").Should().BeNull();

    [Test]
    public async Task Should_Write_The_Context_From_The_Manifests_Of_The_References()
    {
        var directory = Directory.CreateTempSubdirectory("launchpad-json-context-");
        try
        {
            var contracts = await Emit(
                directory,
                "Contracts",
                """
                [assembly: Rocket.Surgery.LaunchPad.Foundation.JsonContextType(typeof(Sample.Core.RocketModel))]
                [assembly: Rocket.Surgery.LaunchPad.Foundation.JsonContextType(typeof(Sample.Core.CreateRocket.Request))]
                [assembly: Rocket.Surgery.LaunchPad.Foundation.JsonContextType(typeof(System.Collections.Generic.List<Sample.Core.RocketModel>))]
                [assembly: Rocket.Surgery.LaunchPad.Foundation.JsonContextType(typeof(Sample.Core.Request), TypeInfoPropertyName = "RootRequest")]
                namespace Sample.Core
                {
                    public record RocketModel(string Name);
                    public record Request;
                    public static class CreateRocket { public record Request(string Name); }
                }
                """
            );
            // A second assembly lists a type with the same simple name, and one the first already lists.
            var other = await Emit(
                directory,
                "Other",
                """
                [assembly: Rocket.Surgery.LaunchPad.Foundation.JsonContextType(typeof(Other.RocketModel))]
                namespace Other { public record RocketModel(int Id); }
                """
            );
            // The framework assemblies carry no manifest and are skipped without being decoded.
            var references = new[] { contracts, other, typeof(object).Assembly.Location, typeof(JsonContextTypeAttribute).Assembly.Location };

            var entries = JsonContextManifest.Read(references);

            await Verify(JsonContextManifest.Write(entries, "Sample.App", "LaunchPadJsonContext"), "cs")
               .UseFileName($"{nameof(JsonContextManifestTaskTests)}.{nameof(Should_Write_The_Context_From_The_Manifests_Of_The_References)}");
        }
        finally
        {
            directory.Delete(true);
        }
    }

    // A project's root namespace is its name unless it says otherwise, whatever the name is.
    [Test]
    [Arguments("rocket-api", "rocket_api")]
    [Arguments("2fast", "_2fast")]
    [Arguments("Sample.Rocket Api.2nd", "Sample.Rocket_Api._2nd")]
    [Arguments("event.Sample", "@event.Sample")]
    [Arguments("Sample.@event.Api", "Sample.@event.Api")]
    [Arguments("Räket.Api", "Räket.Api")]
    [Arguments("Sample..Api.", "Sample.Api")]
    public async Task Should_Write_A_Namespace_CSharp_Can_Read(string rootNamespace, string expected)
    {
        var source = JsonContextManifest.Write([new("global::Sample.RocketModel", "RocketModel")], rootNamespace, "LaunchPadJsonContext");

        await source.Should().Contain($"namespace {expected}{Environment.NewLine}");
        await CSharpSyntaxTree.ParseText(source).GetDiagnostics().Should().BeEmpty();
    }

    [Test]
    [Arguments("")]
    [Arguments("...")]
    public async Task Should_Write_No_Namespace_Without_A_Name(string rootNamespace) =>
        await JsonContextManifest.Write([new("global::Sample.RocketModel", "RocketModel")], rootNamespace, "LaunchPadJsonContext").Should().NotContain("namespace");

    // System.Text.Json writes the property name as it is given.
    [Test]
    public async Task Should_Name_No_Property_As_A_Keyword()
    {
        var directory = Directory.CreateTempSubdirectory("launchpad-json-context-");
        try
        {
            var contracts = await Emit(
                directory,
                "Keywords",
                """
                [assembly: Rocket.Surgery.LaunchPad.Foundation.JsonContextType(typeof(Sample.@namespace.@class))]
                namespace Sample.@namespace { public record @class(string Name); }
                """
            );

            await JsonContextManifest.Read([contracts]).Should().BeEquivalentTo([new JsonContextEntry("global::Sample.@namespace.@class", "class2")]);
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [Test]
    public async Task Should_Find_Nothing_Without_Manifests() => await JsonContextManifest.Read([typeof(object).Assembly.Location, "missing.dll"]).Should().BeEmpty();

    private static async Task<string> Emit(DirectoryInfo directory, string name, string source)
    {
        var references = ( (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")! )
                        .Split(Path.PathSeparator)
                        .Where(path => Path.GetFileName(path) is "System.Runtime.dll" or "System.Private.CoreLib.dll" or "netstandard.dll" or "System.Collections.dll")
                        .Append(typeof(JsonContextTypeAttribute).Assembly.Location)
                        .Select(path => MetadataReference.CreateFromFile(path));
        var compilation = CSharpCompilation.Create(
            name,
            [CSharpSyntaxTree.ParseText(source, new(LanguageVersion.Latest))],
            references,
            new(OutputKind.DynamicallyLinkedLibrary)
        );
        var path = Path.Combine(directory.FullName, name + ".dll");
        var result = compilation.Emit(path);
        await result.Success.Should().Because(string.Join("\n", result.Diagnostics.Select(d => d.ToString()))).BeTrue();
        return path;
    }
}
