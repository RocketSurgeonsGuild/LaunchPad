using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.Extensions.Testing.SourceGenerators;

using Rocket.Surgery.LaunchPad.Analyzers.Validation;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

namespace Analyzers.Tests;

/// <summary>
///     Validation as a union case: what makes the <c>UnprocessableEntity</c> case of a validated request's response, and LPAD1045 for a
///     validated request whose response can't carry the failures.
/// </summary>
public class ValidationResultGeneratorTests() : GeneratorTest()
{
    // The joint Foundation's template writes into the project: the registrations are written only where it is.
    private const string Joint = """
        namespace Rocket.Surgery.LaunchPad.Foundation.Generated
        {
            internal sealed class LaunchPadValidationResultsJoint;
        }

        // In a build, the compiler or another generator declares it.
        namespace Microsoft.CodeAnalysis
        {
            internal sealed class EmbeddedAttribute : System.Attribute;
        }
        """;

    private const string Requests = """
        #nullable enable
        using System.Collections.Generic;
        using Keryx;
        using Rocket.Surgery.LaunchPad.Foundation;
        using Rocket.Surgery.LaunchPad.Validation.Rules;

        namespace Sample.Core
        {
            public record RocketModel(System.Guid Id, string Name);

            [System.Runtime.CompilerServices.Union]
            public readonly struct RocketResult : System.Runtime.CompilerServices.IUnion
            {
                public RocketResult(RocketModel value) => Value = value;
                public RocketResult(NotFound value) => Value = value;
                public RocketResult(UnprocessableEntity value) => Value = value;
                public object? Value { get; }
            }

            // Any standard problem, UnprocessableEntity among them.
            [System.Runtime.CompilerServices.Union]
            public readonly struct AnyResult : System.Runtime.CompilerServices.IUnion
            {
                public AnyResult(RocketModel value) => Value = value;
                public AnyResult(Problem value) => Value = value;
                public object? Value { get; }
            }

            public static class GetRocket { [Validate] public sealed record Request([property: NotEmpty] string Name) : IRequest<RocketResult>; }
            public static class EditRocket { [Validate] public sealed record Request([property: NotEmpty] string Name) : IRequest<RocketResult>; }
            public static class ListRockets { [Validate] public sealed record Request([property: NotEmpty] string Name) : IStreamRequest<AnyResult>; }
            // No response: nothing is written for it.
            public static class DeleteRocket { public sealed record Request(System.Guid Id) : IRequest; }
            // Validated, but not a request: only its validator is written.
            [Validate] public sealed record Options([property: NotEmpty] string Name);
        }
        """;

    private GeneratorTestContextBuilder Validation => Builder
                                                     .WithGenerator<ValidationResultGenerator>()
                                                     .AddReferences(typeof(UnprocessableEntity), typeof(Keryx.IRequest<>), typeof(ValidateAttribute), typeof(IServiceCollection));

    [Test]
    public async Task Should_Register_The_Result_Of_Each_Validated_Response()
    {
        var result = await Validation.AddSources(Joint, Requests).CompileAsync(TestContext.CancellationToken);

        await Verify(result);
    }

    // The generated servers send such a request for the first of its responses, so that is the one that has to carry the failures.
    [Test]
    public async Task Should_Take_The_First_Response_Of_A_Request_With_Two()
    {
        // An error of Keryx's own (KRX011), which an application can turn off: the servers take the first too.
        var result = await Validation
                          .AddSources(
                               Joint,
                               """
                               using Keryx;
                               using Rocket.Surgery.LaunchPad.Foundation;
                               using Rocket.Surgery.LaunchPad.Validation.Rules;

                               namespace Sample;

                               public union First(string, UnprocessableEntity);
                               public union Second(int, UnprocessableEntity);
                               [Validate] public sealed record Twice([property: NotEmpty] string Name) : IRequest<First>, IRequest<Second>;
                               """
                           )
                          .CompileAsync(TestContext.CancellationToken);
        var written = result.Results[typeof(ValidationResultGenerator)].SyntaxTrees.Single().ToString();

        await written.Should().Contain("IUnprocessableEntityResult<global::Sample.First>");
        await written.Should().NotContain("global::Sample.Second");
    }

    [Test]
    public async Task Should_Write_No_Registrations_Without_The_Joint()
    {
        var result = await Validation.AddSources(Requests).CompileAsync(TestContext.CancellationToken);

        await Verify(result);
    }

    [Test]
    public async Task Should_Report_A_Validated_Request_Whose_Response_Cannot_Carry_The_Failures()
    {
        var result = await Validation
                          .AddSources(
                               Joint,
                               """
                               #nullable enable
                               using Keryx;
                               using Rocket.Surgery.LaunchPad.Foundation;
                               using Rocket.Surgery.LaunchPad.Validation.Rules;

                               namespace Sample.Core
                               {
                                   public record RocketModel(System.Guid Id, string Name);

                                   [System.Runtime.CompilerServices.Union]
                                   public readonly struct RocketResult : System.Runtime.CompilerServices.IUnion
                                   {
                                       public RocketResult(RocketModel value) => Value = value;
                                       public RocketResult(NotFound value) => Value = value;
                                       public object? Value { get; }
                                   }

                                   public static class GetRocket { [Validate] public sealed record Request([property: NotEmpty] string Name) : IRequest<RocketModel>; }
                                   public static class EditRocket { [Validate] public sealed record Request([property: NotEmpty] string Name) : IRequest<RocketResult>; }
                                   public static class ListRockets { [Validate] public sealed record Request([property: NotEmpty] string Name) : IStreamRequest<RocketModel>; }
                                   public static class DeleteRocket { [Validate] public sealed record Request([property: NotEmpty] string Name) : IRequest; }
                               }
                               """
                           )
                          .CompileAsync(TestContext.CancellationToken);

        await Verify(result);
    }

    // The outcome of a received event has its Reject case for the failures, which LaunchPad makes itself.
    [Test]
    public async Task Should_Reject_A_Received_Event_That_Is_Not_Valid()
    {
        var result = await Validation
                          .AddReferences(typeof(Rocket.Surgery.LaunchPad.Events.Outcome), typeof(Rocket.Surgery.LaunchPad.Events.Received<>))
                          .AddSources(
                               Joint,
                               """
                               #nullable enable
                               using Keryx;
                               using Rocket.Surgery.LaunchPad.Events;
                               using Rocket.Surgery.LaunchPad.Validation.Rules;

                               namespace Sample.Core
                               {
                                   [Validate] public record RocketLaunched([property: NotEmpty] string Pad);

                                   public static class OnLaunched { public sealed record Message(RocketLaunched Event) : Received<RocketLaunched>(Event); }
                                   public static class Forward { [Validate] public sealed record Request([property: NotEmpty] string Pad) : IRequest<Outcome>; }
                               }
                               """
                           )
                          .CompileAsync(TestContext.CancellationToken);

        await Verify(result);
    }
}
