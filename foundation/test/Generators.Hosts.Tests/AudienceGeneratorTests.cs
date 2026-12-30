using Rocket.Surgery.LaunchPad.Analyzers.Api;

namespace Generators.Hosts.Tests;

/// <summary>
///     Each operation of an HTTP host says who it is for, <c>Private</c>, <c>Internal</c> (the default) or <c>Public</c>, and is described by the
///     OpenAPI document of its audience and version: <c>public-v2</c>, or <c>internal</c> for an operation with no version. The generated endpoint
///     carries the document's name as its group name, and where Foundation's <c>LaunchPadOpenApiDocumentsJoint</c> template is, the generator writes
///     what registers one document for each audience and version the assembly's operations have.
/// </summary>
public class AudienceGeneratorTests() : GeneratorTest()
{
    private const string Usings = "using Rocket.Surgery.LaunchPad.Api;\nusing Sample.Contracts.Rockets;\n";

    // What Foundation's template declares: the generator writes AddLaunchPadOpenApiDocuments where it is.
    private const string Joint = """
        namespace Rocket.Surgery.LaunchPad.Foundation.Generated
        {
            internal sealed class LaunchPadOpenApiDocumentsJoint
            {
                public static void Register(Microsoft.Extensions.DependencyInjection.IServiceCollection services) => services.AddLaunchPadOpenApiDocuments();
            }
        }
        """;

    // One host mixes audiences; an operation with no audience is internal, and the host's version applies to the operations without their own.
    private const string Endpoints = Usings + """
        [OperationHost(Version = "2.0")]
        [Operation<ListRockets.Request>(Audience = ApiAudience.Public)]
        [Operation<GetRocket.Request>(Audience = ApiAudience.Public, Version = "1.0")]
        [Operation<CreateRocket.Request>]
        [Operation<EditRocket.Request>(Audience = ApiAudience.Private)]
        public static partial class RocketsEndpoints;

        [Operation<DeleteRocket.Request>(Audience = ApiAudience.Public)]
        public static partial class RetiredRocketsEndpoints;
        """;

    private const string Controller = Usings + """
        [OperationHost(Version = "2.0")]
        [Operation<ListRockets.Request>(Audience = ApiAudience.Public)]
        [Operation<GetRocket.Request>(Audience = ApiAudience.Public, Version = "1.0")]
        [Operation<CreateRocket.Request>]
        [Operation<EditRocket.Request>(Audience = ApiAudience.Private)]
        public partial class RocketsController;

        [Operation<DeleteRocket.Request>(Audience = ApiAudience.Public)]
        public partial class RetiredRocketsController;
        """;

    [Test]
    [Arguments(HostCase.MinimalApi)]
    [Arguments(HostCase.Controller)]
    public async Task Should_Describe_Each_Operation_In_The_Document_Of_Its_Audience_And_Version(HostCase host)
    {
        var contracts = await CompileContracts(Mediator.Keryx, Contracts.For(Mediator.Keryx));
        var builder = host == HostCase.MinimalApi ? Server(Mediator.Keryx, contracts) : Controllers(Mediator.Keryx, contracts);
        var result = await builder.WithGenerator<OpenApiDocumentsGenerator>()
                                  .AddReferences(typeof(Microsoft.AspNetCore.OpenApi.OpenApiOptions).Assembly, typeof(Microsoft.OpenApi.OpenApiOperation).Assembly)
                                  .AddSources(host == HostCase.MinimalApi ? Endpoints : Controller, Joint)
                                  .Build()
                                  .GenerateAsync(TestContext.CancellationToken);

        AssertCompiles(result);
        await Verify(result).UseParameters(host);
    }

    [Test]
    public async Task Should_Register_No_Documents_Without_The_Joint()
    {
        var contracts = await CompileContracts(Mediator.Keryx, Contracts.For(Mediator.Keryx));
        var result = await Server(Mediator.Keryx, contracts)
                          .WithGenerator<OpenApiDocumentsGenerator>()
                          .AddReferences(typeof(Microsoft.AspNetCore.OpenApi.OpenApiOptions).Assembly, typeof(Microsoft.OpenApi.OpenApiOperation).Assembly)
                          .AddSources(Endpoints)
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        AssertCompiles(result);
        await result.FinalCompilation.SyntaxTrees
                    .Select(tree => tree.FilePath)
                    .Where(name => name.Contains("OpenApiDocuments", StringComparison.Ordinal))
                    .Should()
                    .BeEmpty();
    }

    [Test]
    public async Task Should_Register_The_Documents_Of_A_Project_Without_Hosts_As_None()
    {
        var contracts = await CompileContracts(Mediator.Keryx, Contracts.For(Mediator.Keryx));
        var result = await Server(Mediator.Keryx, contracts)
                          .WithGenerator<OpenApiDocumentsGenerator>()
                          .AddReferences(typeof(Microsoft.AspNetCore.OpenApi.OpenApiOptions).Assembly, typeof(Microsoft.OpenApi.OpenApiOperation).Assembly)
                          .AddSources(Joint)
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        // The joint calls AddLaunchPadOpenApiDocuments in every project the template is written into, so it compiles with no host as well.
        AssertCompiles(result);
    }
}
