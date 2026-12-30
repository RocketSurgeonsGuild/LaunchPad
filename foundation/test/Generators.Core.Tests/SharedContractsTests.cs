using Microsoft.CodeAnalysis.CSharp;

namespace Generators.Core.Tests;

/// <summary>
///     The cases share what is expensive to make: the reference to each assembly and the contracts projects. A project is only shared by the
///     cases that would compile the same one.
/// </summary>
public class SharedContractsTests() : GeneratorTest()
{
    private const string Source = "namespace Shared.Contracts; public sealed class Rocket;";

    [Test]
    public async Task Compiles_The_Same_Contracts_Once()
    {
        var all = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() => CompileContracts(Source))));

        await all.Distinct(ReferenceEqualityComparer.Instance).Count().Should().BeEqualTo(1);
    }

    [Test]
    public async Task Shares_Contracts_Whatever_The_Order_Of_Their_References()
    {
        var one = await CompileContracts(Source, typeof(TestContext).Assembly, typeof(ProtoBuf.ProtoContractAttribute).Assembly);
        var other = await CompileContracts(Source, typeof(ProtoBuf.ProtoContractAttribute).Assembly, typeof(TestContext).Assembly);

        await other.Should().BeSameReferenceAs(one);
    }

    [Test]
    public async Task Compiles_Contracts_That_Differ_On_Their_Own()
    {
        var contracts = await CompileContracts(Source);

        await ( await CompileContracts(Source + " public sealed class Launch;") ).Should().NotBeSameReferenceAs(contracts);
        await ( await CompileContracts(Source, typeof(ProtoBuf.ProtoContractAttribute).Assembly) ).Should().NotBeSameReferenceAs(contracts);
        await ( await CompileContracts(Source, LanguageVersion.CSharp14) ).Should().NotBeSameReferenceAs(contracts);
    }

    [Test]
    public async Task Says_Why_Contracts_Do_Not_Compile_To_Every_Case()
    {
        const string source = "namespace Shared.Contracts; public sealed class Broken : Missing;";

        await Assert.That(() => CompileContracts(source)).Throws<InvalidOperationException>().WithMessageContaining("CS0246");
        await Assert.That(() => CompileContracts(source)).Throws<InvalidOperationException>().WithMessageContaining("CS0246");
    }

    [Test]
    public async Task Makes_One_Reference_To_An_Assembly()
    {
        var path = typeof(Keryx.ISender).Assembly.Location;

        await ReferenceAssemblies.Of(path).Should().BeSameReferenceAs(ReferenceAssemblies.Of(path));
    }

    [Test]
    public async Task Emits_No_Assembly_For_A_Server()
    {
        var contracts = await CompileContracts(Contracts.Source);

        var result = await Server(contracts).AddSources("public static class Application;").Build().GenerateAsync(TestContext.CancellationToken);

        await result.Assembly.Should().BeNull();
        await result.MetadataReference.Should().BeNull();
    }

    // They would have to be compiler options as well, and a test that turns an error off would pass without having done so.
    [Test]
    [Arguments("dotnet_diagnostic.LPAD1056.severity")]
    [Arguments("generated_code")]
    public async Task Takes_No_Option_That_Nothing_Would_Read(string key)
    {
        await Assert.That(() => TestProjectBuilder.Create("Server").AddGlobalOption(key, "none")).Throws<NotSupportedException>();
        await Assert.That(() => TestProjectBuilder.Create("Server").AddOption("Input0.cs", key, "none")).Throws<NotSupportedException>();
    }
}
