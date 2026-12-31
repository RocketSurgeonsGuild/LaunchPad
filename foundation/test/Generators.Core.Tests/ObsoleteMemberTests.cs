using Microsoft.CodeAnalysis.CSharp;

using Rocket.Surgery.LaunchPad.Analyzers.Hosts;
using Rocket.Surgery.LaunchPad.Analyzers.Json;
using Rocket.Surgery.LaunchPad.Analyzers.Mediator;
using Rocket.Surgery.LaunchPad.Analyzers.Members;
using Rocket.Surgery.LaunchPad.Analyzers.Validation;

namespace Generators.Core.Tests;

/// <summary>
///     The generators that copy, compare or check the members of a type name an <c>[Obsolete]</c> one without the compiler's warning, which the
///     application gets where it uses the member itself.
/// </summary>
public class ObsoleteMemberTests
{
    [Test]
    public async Task Should_Compile_Without_A_Warning()
    {
        var result = await TestProjectBuilder
                          .Create("Application")
                          .WithLanguageVersion(LanguageVersion.Preview)
                          .AddPreprocessorSymbol("NET7_0_OR_GREATER")
                          .WithGenerator<AttributesGenerator>()
                          .WithGenerator<InheritFromGenerator>()
                          .WithGenerator<MutableGenerator>()
                          .WithGenerator<PropertyTrackingGenerator>()
                          .WithGenerator<GraphqlOptionalPropertyTrackingGenerator>()
                          .WithGenerator<PatchHandlerGenerator>()
                          .WithGenerator<ValidatorGenerator>()
                          .WithGenerator<JsonContextManifestGenerator>()
                          .AddReferences([.. GeneratorCachingTests.References])
                          .AddSources(Source)
                          .Build()
                          .GenerateAsync(TestContext.Current!.Execution.CancellationToken);

        await result.Results.Where(z => z.Value.SyntaxTrees.IsEmpty).Select(z => z.Key.Name).Should().BeEmpty();
        await result.Results.Values.SelectMany(z => z.Diagnostics).Should().BeEmpty();
    }

    private const string Source = """
        #nullable enable
        using System;
        using System.Threading;
        using System.Threading.Tasks;
        using Keryx;
        using Rocket.Surgery.LaunchPad.Foundation;
        using Rocket.Surgery.LaunchPad.HotChocolate;
        using Rocket.Surgery.LaunchPad.Validation;
        using Rocket.Surgery.LaunchPad.Validation.Rules;

        namespace Sample
        {
            [Obsolete] public enum Fuel { Methane, Kerosene }

            [Validate]
            public partial record Vehicle
            {
                public Guid Id { get; init; }
                [Obsolete("Use Name."), NotEmpty] public string Title { get; set; } = "";
                [Obsolete] public int? Stages { get; set; }
        #pragma warning disable CS0612
                public Fuel Fuel { get; set; }
        #pragma warning restore CS0612
            }

            [InheritFrom(typeof(Vehicle))] public partial record CopiedRocket { public int Other { get; init; } }
            [InheritFrom<Vehicle>] public partial record OtherRocket { public int Other { get; init; } }
            [Mutable(typeof(Vehicle))] public partial class RocketViewModel;
            [Mutable<Vehicle>] public partial class OtherViewModel;

            public record RocketModel(string Id);
            public partial record EditRocket : IRequest<RocketModel>
            {
                public Guid Id { get; init; }
                [Obsolete] public string? Title { get; set; }
            }

            public partial record PatchRocket : IPropertyTracking<EditRocket>, IRequest<RocketModel> { public Guid Id { get; init; } }
            public partial record GraphRocket : IOptionalTracking<PatchRocket> { public Guid Id { get; init; } }

            internal sealed partial class PatchRocketHandler(ISender sender)
            {
                private ValueTask<RocketModel> Handle(PatchRocket request, CancellationToken cancellationToken) => HandlePatch(request, cancellationToken);
                private partial ValueTask<EditRocket> GetRequest(PatchRocket request, CancellationToken cancellationToken) => ValueTask.FromResult(new EditRocket { Id = request.Id });
            }
        }
        """;
}
