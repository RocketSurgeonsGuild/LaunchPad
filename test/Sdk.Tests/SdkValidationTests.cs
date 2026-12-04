using Microsoft.Build.Utilities.ProjectCreation;

using Sdk.Tests.Scaffolding;

namespace Sdk.Tests;

/// <summary>
///     LaunchPad's validation from packed packages, across an assembly boundary: a contracts library declares types with rules, and an
///     application derives from them, copies their members with <c>[InheritFrom]</c> and adds rules of its own to one of them. The
///     application's generator has only the library's metadata to go by (the rule manifest), as it has for any package. And what the
///     SDK adds to a project that references <c>Rocket.Surgery.LaunchPad.Validation</c> directly: the integration package of each partner
///     it has (ASP.NET Core, gRPC, GraphQL, Blazor), unless <c>LaunchPadEnableValidation</c> is <c>false</c>.
/// </summary>
/// <param name="targetFramework">The target framework of the throwaway projects.</param>
[TargetFrameworks]
public class SdkValidationTests(string targetFramework)
{
    private const string Validation = "Rocket.Surgery.LaunchPad.Validation";
    private const string Foundation = "Rocket.Surgery.LaunchPad.Foundation";
    private const string DependencyInjection = "Microsoft.Extensions.DependencyInjection";

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    /// <summary>
    ///     A library that references Validation gets nothing more: there is no partner there.
    /// </summary>
    [Test]
    public async Task Should_Give_A_Library_No_Validation_Integration()
    {
        using var tree = new SdkTree(await PackedSdk.Pack(), targetFramework);
        tree.AddProject("library", HostModel.None, await WithValidation(HostModel.None));

        await Verify(await tree.Evaluate("library", Cancellation));
    }

    /// <summary>
    ///     An ASP.NET Core application gets the ASP.NET Core package, and with a gRPC server or HotChocolate theirs too.
    /// </summary>
    [Test]
    [Arguments("none")]
    [Arguments("Grpc.AspNetCore")]
    [Arguments("HotChocolate")]
    public async Task Should_Give_An_AspNetCore_Application_The_Validation_Integrations(string partner)
    {
        using var tree = new SdkTree(await PackedSdk.Pack(), targetFramework);
        var project = await WithValidation(HostModel.AspNetCore);
        if (partner != "none") project.ItemPackageReference(partner, Repository.PackageVersion(partner, targetFramework));
        tree.AddProject("app", HostModel.AspNetCore, project);

        await Verify(await tree.Evaluate("app", Cancellation));
    }

    /// <summary>
    ///     A Blazor WebAssembly application gets the Blazor package.
    /// </summary>
    [Test]
    public async Task Should_Give_A_WebAssembly_Application_Validation_For_Blazor()
    {
        using var tree = new SdkTree(await PackedSdk.Pack(), targetFramework);
        tree.AddProject("app", HostModel.WebAssembly, await WithValidation(HostModel.WebAssembly));

        await Verify(await tree.Evaluate("app", Cancellation));
    }

    /// <summary>
    ///     <c>LaunchPadEnableValidation</c> set to <c>false</c> in the project leaves every integration package out.
    /// </summary>
    [Test]
    public async Task Should_Not_Add_Validation_Integrations_When_Opted_Out()
    {
        using var tree = new SdkTree(await PackedSdk.Pack(), targetFramework);
        tree.AddProject("app", HostModel.AspNetCore, ( await WithValidation(HostModel.AspNetCore) ).Property("LaunchPadEnableValidation", "false"));

        await Verify(await tree.Evaluate("app", Cancellation));
    }

    private async Task<ProjectCreator> WithValidation(HostModel host) =>
        HostModelShape.Project(host, targetFramework).ItemPackageReference(Validation, ( await PackedSdk.Pack() ).Version);

    [Test]
    public async Task Should_Check_The_Rules_Of_A_Library_In_The_Application()
    {
        var packed = await PackedSdk.Pack();
        using var tree = new SdkTree(packed, targetFramework);

        var library = HostModelShape
                     .Project(HostModel.None, targetFramework)
                     .ItemPackageReference(Validation, packed.Version)
                     .ItemPackageReference(DependencyInjection, Repository.PackageVersion(DependencyInjection, targetFramework));
        tree.AddProject("contracts", HostModel.None, library);
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "contracts", "Program.cs"), Contracts, Cancellation);

        var application = ProjectCreator
                         .Templates.SdkCsproj(sdk: "Microsoft.NET.Sdk", targetFramework: targetFramework, outputType: "Exe")
                         .Property("RootNamespace", HostModelShape.RootNamespace)
                         .ItemProjectReference("../contracts/contracts.csproj")
                         .ItemPackageReference(Validation, packed.Version)
                         .ItemPackageReference(Foundation, packed.Version)
                         .ItemPackageReference(DependencyInjection, Repository.PackageVersion(DependencyInjection, targetFramework));
        tree.AddProject("app", HostModel.None, application);
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "app", "Program.cs"), App, Cancellation);

        await tree.Build("app", Cancellation);

        await Verify(await tree.Run("app", Cancellation), "txt");
    }

    private const string Contracts = """
        #nullable enable
        using Rocket.Surgery.LaunchPad.Validation;
        using Rocket.Surgery.LaunchPad.Validation.Rules;

        namespace Throwaway.Contracts;

        public interface IHasName
        {
            [NotEmpty]
            string? Name { get; }
        }

        public interface IPostCodes
        {
            bool Exists(string code);
        }

        public abstract partial class Vehicle
        {
            [GreaterThan(0)]
            public int Wheels { get; set; } = 4;

            public string? Plate { get; set; } = "ABC-123";

            private static void Validate(IValidationBuilder<Vehicle> v) => v.Ensure(x => x.Plate).NotEmpty().MaxLength(7);
        }

        public sealed partial class Address
        {
            [NotEmpty]
            public string? City { get; set; }

            [MaxLength(8)]
            public string? PostCode { get; set; }

            private static void Validate(IValidationBuilder<Address> v, IPostCodes postCodes) =>
                v.Ensure(x => x.PostCode).Must(code => code is null || postCodes.Exists(code)).WithCode("UnknownPostCode");
        }

        public sealed class Parcel
        {
            [GreaterThan(0)]
            public int Weight { get; set; } = 1;

            public string? Label { get; set; }
        }
        """;

    private const string App = """
        #nullable enable
        using System;
        using System.Linq;
        using Microsoft.Extensions.DependencyInjection;
        using Rocket.Surgery.LaunchPad.Foundation;
        using Rocket.Surgery.LaunchPad.Validation;
        using Rocket.Surgery.LaunchPad.Validation.Rules;
        using Throwaway.Contracts;

        using var services = new ServiceCollection().AddSingleton<IPostCodes, PostCodes>().AddappValidators().BuildServiceProvider(true);
        using var scope = services.CreateScope();

        await Report(new Car { Wheels = 0, Plate = "", Name = "", Doors = 9, });
        await Report(new Car { Name = "Mini", });
        await Report(new ShippingAddress { City = "", PostCode = "10001", Recipient = "", });
        await Report(new ShippingAddress { City = "Portland", PostCode = "97201", Recipient = "Ada", });
        await Report(new Parcel { Weight = 0, Label = "", });
        Console.WriteLine($"Validators of Parcel: {services.GetServices<IValidator<Parcel>>().Count()}");

        async System.Threading.Tasks.Task Report<T>(T value) where T : notnull =>
            Console.WriteLine($"{typeof(T).Name}: {string.Join(", ", (await scope.ServiceProvider.GetRequiredService<IValidator<T>>().ValidateAsync(value)).Failures.Select(z => z.Path + ":" + z.Code))}");

        public sealed class PostCodes : IPostCodes
        {
            public bool Exists(string code) => code.StartsWith('9');
        }

        public sealed class Car : Vehicle, IHasName
        {
            public string? Name { get; set; }

            [InclusiveBetween(2, 5)]
            public int Doors { get; set; } = 3;
        }

        [InheritFrom<Address>]
        public sealed partial class ShippingAddress
        {
            [NotEmpty]
            public string? Recipient { get; set; }
        }

        public static partial class ParcelRules
        {
            private static void Validate(IValidationBuilder<Parcel> v) => v.Ensure(x => x.Label).NotEmpty();
        }
        """;
}
