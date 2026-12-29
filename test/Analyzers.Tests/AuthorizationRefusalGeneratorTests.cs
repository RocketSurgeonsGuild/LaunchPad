using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.Extensions.Testing.SourceGenerators;

using Rocket.Surgery.LaunchPad.Analyzers.Authorization;
using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;

namespace Analyzers.Tests;

/// <summary>What answers a refused request with its response's <c>Unauthorized</c> or <c>Forbidden</c> case.</summary>
public class AuthorizationRefusalGeneratorTests() : GeneratorTest()
{
    // The joint Foundation's template writes into the project: the registrations are written only where it is.
    private const string Joint = """
        namespace Rocket.Surgery.LaunchPad.Foundation.Generated
        {
            internal sealed class LaunchPadAuthorizationRefusalsJoint;
        }

        // In a build, the compiler or another generator declares it.
        namespace Microsoft.CodeAnalysis
        {
            internal sealed class EmbeddedAttribute : System.Attribute;
        }
        """;

    private const string Requests = """
        #nullable enable
        using Keryx;
        using Rocket.Surgery.LaunchPad.Authorization;
        using Rocket.Surgery.LaunchPad.Foundation;

        namespace Sample.Core
        {
            public record RocketModel(string Name);
            public union RocketResult(RocketModel, NotFound, Unauthorized, Forbidden);
            // Problem holds any refusal, also beside a case for one of them.
            public union AnyResult(RocketModel, Problem);
            public union MixedResult(RocketModel, Problem, Forbidden);
            public union HalfResult(RocketModel, Unauthorized);

            public static class GetRocket { [RequireScope("a")] public sealed record Request : IRequest<RocketResult>; }
            // The same response again, and one of a request without a rule, which is refused as well.
            public static class EditRocket { public sealed record Request : IRequest<RocketResult>; }
            public static class FindRocket { [RequireSignedIn] public sealed record Request : IRequest<AnyResult?>; }
            public static class MixRocket { [RequireSignedIn] public sealed record Request : IRequest<MixedResult>; }
            // Nothing is written for a response that can't carry both, a stream, or a request with no response.
            public static class HalfRocket { [RequireSignedIn] public sealed record Request : IRequest<HalfResult>; }
            public static class NameRocket { [RequireSignedIn] public sealed record Request : IRequest<string>; }
            public static class WatchRockets { [RequireSignedIn] public sealed record Request : IStreamRequest<RocketResult>; }
            public static class DeleteRocket { [RequireSignedIn] public sealed record Request : IRequest; }
            public abstract record Base : IRequest<RocketResult>;
        }
        """;

    private GeneratorTestContextBuilder Refusals => Builder
                                                   .WithGenerator<AuthorizationRefusalGenerator>()
                                                   .WithLanguageVersion(Microsoft.CodeAnalysis.CSharp.LanguageVersion.Preview)
                                                   .AddReferences(typeof(Unauthorized), typeof(Keryx.IRequest<>), typeof(RequireScopeAttribute), typeof(IServiceCollection));

    [Test]
    public async Task Should_Register_The_Refusal_Of_Each_Response()
    {
        var result = await Refusals.AddSources(Joint, Requests).Build().GenerateAsync(TestContext.CancellationToken);

        await Verify(result);
    }

    [Test]
    public async Task Should_Write_Nothing_Without_The_Joint()
    {
        var result = await Refusals.AddSources(Requests).Build().GenerateAsync(TestContext.CancellationToken);

        await result.Results[typeof(AuthorizationRefusalGenerator)].SyntaxTrees.Should().BeEmpty();
    }
}
