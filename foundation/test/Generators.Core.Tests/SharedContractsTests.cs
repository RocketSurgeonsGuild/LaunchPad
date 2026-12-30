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
        var all = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() => CompileContracts(Mediator.Keryx, Source))));

        await all.Distinct(ReferenceEqualityComparer.Instance).Count().Should().BeEqualTo(1);
    }

    [Test]
    public async Task Shares_Contracts_Whatever_The_Order_Of_Their_References()
    {
        var one = await CompileContracts(Mediator.Keryx, Source, typeof(TestContext).Assembly, typeof(ProtoBuf.ProtoContractAttribute).Assembly);
        var other = await CompileContracts(Mediator.Keryx, Source, typeof(ProtoBuf.ProtoContractAttribute).Assembly, typeof(TestContext).Assembly);

        await other.Should().BeSameReferenceAs(one);
    }

    [Test]
    public async Task Compiles_Contracts_That_Differ_On_Their_Own()
    {
        var contracts = await CompileContracts(Mediator.Keryx, Source);

        await ( await CompileContracts(Mediator.Keryx, Source + " public sealed class Launch;") ).Should().NotBeSameReferenceAs(contracts);
        await ( await CompileContracts(Mediator.Keryx, Source, typeof(ProtoBuf.ProtoContractAttribute).Assembly) ).Should().NotBeSameReferenceAs(contracts);
        await ( await CompileContracts(Mediator.Keryx, Source, LanguageVersion.CSharp14) ).Should().NotBeSameReferenceAs(contracts);
    }

    [Test]
    public async Task Says_Why_Contracts_Do_Not_Compile_To_Every_Case()
    {
        const string source = "namespace Shared.Contracts; public sealed class Broken : Missing;";

        await Assert.That(() => CompileContracts(Mediator.Keryx, source)).Throws<InvalidOperationException>().WithMessageContaining("CS0246");
        await Assert.That(() => CompileContracts(Mediator.Keryx, source)).Throws<InvalidOperationException>().WithMessageContaining("CS0246");
    }

    [Test]
    public async Task Makes_One_Reference_To_An_Assembly()
    {
        var path = typeof(Keryx.ISender).Assembly.Location;

        await TestProjectBuilder.Reference(path).Should().BeSameReferenceAs(TestProjectBuilder.Reference(path));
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
