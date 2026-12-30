using Rocket.Surgery.Extensions.Testing.SourceGenerators;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Patch;

namespace Generators.Core.Tests;

/// <summary>
///     The patch helper of a patch operation: the application writes a partial class with the Keryx handler of the patch request and the
///     implementation of a partial <c>GetRequest</c>, and the generator writes <c>GetRequest</c>'s defining declaration and
///     <c>HandlePatch</c>, which applies the patch to the current request and sends the result through the class's sender.
/// </summary>
public class PatchHandlerGeneratorTests() : GeneratorTest()
{
    // Foundation's interface, declared here so the test needs no reference to Foundation; the generator binds it by metadata name.
    private const string PropertyTracking = """
        namespace Rocket.Surgery.LaunchPad.Foundation
        {
            public interface IPropertyTracking<T>
            {
                T ApplyChanges(T state);
                void ResetChanges();
            }
        }
        """;

    private static string Operations(string handler) => $$"""
        #nullable enable
        using Keryx;
        using System.Threading;
        using System.Threading.Tasks;
        using Rocket.Surgery.LaunchPad.Foundation;

        namespace Sample;

        public record RocketModel(string Id, string SerialNumber);

        public static partial class EditRocket
        {
            public record Request(string Id, string SerialNumber) : IRequest<RocketModel>;

            public record PatchRequest(string Id) : IRequest<RocketModel>, IPropertyTracking<Request>
            {
                public string? SerialNumber { get; init; }

                public Request ApplyChanges(Request state) => SerialNumber is { } serialNumber ? state with { SerialNumber = serialNumber } : state;

                public void ResetChanges() { }
            }

            {{handler}}
        }
        """;

    // The handler the application writes: Keryx finds Handle, which calls the generated HandlePatch.
    private static string Handler(string task = "ValueTask", string sender = "ISender") => $$"""
        internal sealed partial class EditRocketHandler({{sender}} mediator)
                {
                    private {{task}}<RocketModel> Handle(PatchRequest request, CancellationToken cancellationToken) => HandlePatch(request, cancellationToken);

                    private partial {{task}}<Request> GetRequest(PatchRequest request, CancellationToken cancellationToken) =>
                        {{task}}.FromResult(new Request(request.Id, "SN12345678"));
                }
        """;

    private Task<GeneratorTestResults> Generate(Mediator mediator, string source, params string[] sources) =>
        Generate(MediatorAssemblies(mediator), source, sources);

    // Nothing is written for a handler the generator reports: HandlePatch is missing, GetRequest has no declaration, and nobody uses the sender.
    private static readonly string[] _missing = ["CS0103", "CS0759", "CS9113"];

    private Task<GeneratorTestResults> LeftAlone(string source, params string[] sources) => LeftAlone(_missing, source, sources);

    private Task<GeneratorTestResults> LeftAlone(string[] compiler, string source, params string[] sources) =>
        Project(MediatorAssemblies(Mediator.Keryx), source, sources).ExpectCompilerDiagnostics(compiler).Build().GenerateAsync(TestContext.CancellationToken);

    private Task<GeneratorTestResults> Generate(System.Reflection.Assembly[] mediator, string source, params string[] sources) =>
        Project(mediator, source, sources).Build().GenerateAsync(TestContext.CancellationToken);

    private static TestProjectBuilder Project(System.Reflection.Assembly[] mediator, string source, string[] sources) =>
        TestProjectBuilder
             .Create("Server")
             .AddPreprocessorSymbol("NET7_0_OR_GREATER")
             .WithGenerator<PatchHandlerGenerator>()
             .AddReferences(FrameworkReferences)
             .AddReferences(mediator)
             .AddSources(PropertyTracking)
             .AddSources(source)
             .AddSources(sources);

    [Test]
    [Arguments(Mediator.Keryx)]
    public async Task Should_Generate_A_Patch_Handler(Mediator mediator)
    {
        var result = await Generate(mediator, Operations(Handler()));

        await Verify(result).UseParameters(mediator);
    }

    [Test]
    public async Task Should_Generate_A_Patch_Handler_When_GetRequest_Returns_A_Task()
    {
        // HandlePatch returns the task type GetRequest does.
        var result = await Generate(Mediator.Keryx, Operations(Handler("Task")));

        await Verify(result);
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Write_A_Patch_Handler_Only_Where_Keryx_Is_Referenced(bool isReferenced)
    {
        var project = isReferenced
            ? Project(MediatorAssemblies(Mediator.Keryx), Operations(Handler()), [])
            // no mediator, no patch handler and no types of Keryx
            : Project([], Operations(Handler()), []).ExpectCompilerDiagnostics([.. _missing, "CS0246"]);
        var result = await project.Build().GenerateAsync(TestContext.CancellationToken);

        var written = result.Results[typeof(PatchHandlerGenerator)];
        await written.SyntaxTrees.Length.Should().BeEqualTo(isReferenced ? 1 : 0);
        // The compiler says what is missing.
        await written.Diagnostics.Should().BeEmpty();
    }

    [Test]
    public async Task Should_Send_Through_An_IMediator()
    {
        // The sender is anything that is or implements ISender; Keryx's IMediator is one.
        var result = await Generate(Mediator.Keryx, Operations(Handler(sender: "IMediator")));

        await Verify(result);
    }

    [Test]
    public async Task Should_Report_A_Handler_Without_A_Sender()
    {
        var result = await LeftAlone(Operations(Handler(sender: "string")));

        await VerifyDiagnostics(result);
    }

    [Test]
    public async Task Should_Report_A_Handler_In_A_Type_That_Is_Not_Partial()
    {
        var result = await LeftAlone(
            Operations(Handler()).Replace("public static partial class EditRocket", "public static class EditRocket")
        );

        await VerifyDiagnostics(result);
    }

    [Test]
    public async Task Should_Report_A_GetRequest_That_Does_Not_Return_A_Task_Of_The_Request()
    {
        var result = await LeftAlone(
            ["CS9113", "CS0759"],
            Operations(
                """
                internal sealed partial class EditRocketHandler(ISender mediator)
                        {
                            private partial Request GetRequest(PatchRequest request, CancellationToken cancellationToken) => new(request.Id, "SN12345678");
                        }
                """
            )
        );

        await VerifyDiagnostics(result);
    }

    [Test]
    public async Task Should_Report_A_Patched_Request_That_Is_Not_A_Request_With_A_Response()
    {
        // The full request implements none of Keryx's request interfaces, so there is nothing to send the patched request as.
        var result = await LeftAlone(
            Operations(Handler()).Replace("public record Request(string Id, string SerialNumber) : IRequest<RocketModel>;", "public record Request(string Id, string SerialNumber);")
        );

        await VerifyDiagnostics(result);
    }

    // LaunchPad's attribute, which the API generators write into a project; declared here because only the patch generator runs.
    private const string IfMatch = """
        namespace Rocket.Surgery.LaunchPad.Api
        {
            internal sealed class IfMatchAttribute : System.Attribute { }
        }
        """;

    private static string TaggedOperations(string request, string patchMember = "[Rocket.Surgery.LaunchPad.Api.IfMatch] public string? IfMatch { get; init; }") => $$"""
        #nullable enable
        using Keryx;
        using System.Threading;
        using System.Threading.Tasks;
        using Rocket.Surgery.LaunchPad.Foundation;

        namespace Sample;

        public record RocketModel(string Id, string SerialNumber);

        public static partial class EditRocket
        {
            {{request}}

            public record PatchRequest(string Id) : IRequest<RocketModel>, IPropertyTracking<Request>
            {
                public string? SerialNumber { get; init; }

                {{patchMember}}

                public Request ApplyChanges(Request state) => SerialNumber is { } serialNumber ? state with { SerialNumber = serialNumber } : state;

                public void ResetChanges() { }
            }

            internal sealed partial class EditRocketHandler(ISender mediator)
            {
                private ValueTask<RocketModel> Handle(PatchRequest request, CancellationToken cancellationToken) => HandlePatch(request, cancellationToken);

                private partial ValueTask<Request> GetRequest(PatchRequest request, CancellationToken cancellationToken) =>
                    ValueTask.FromResult(new Request(request.Id, "SN12345678", "current"));
            }
        }
        """;

    [Test]
    public async Task Should_Copy_The_Entity_Tag_To_The_Patched_Request()
    {
        // The full request's member has another name; neither is nullable, so PATCH requires If-Match as PUT does.
        var result = await Generate(
            Mediator.Keryx,
            TaggedOperations(
                "public record Request(string Id, string SerialNumber, [property: Rocket.Surgery.LaunchPad.Api.IfMatch] string Version) : IRequest<RocketModel>;",
                "[Rocket.Surgery.LaunchPad.Api.IfMatch] public string IfMatch { get; init; } = \"\";"
            ),
            IfMatch
        );

        await Verify(result);
    }

    [Test]
    public async Task Should_Copy_The_Entity_Tag_To_A_Patched_Class()
    {
        // A class isn't a record, so its member is set rather than copied with `with`.
        var result = await Generate(
            Mediator.Keryx,
            TaggedOperations(
                """
                public class Request(string id, string serialNumber, string? ifMatch) : IRequest<RocketModel>
                    {
                        public string Id { get; set; } = id;
                        public string SerialNumber { get; set; } = serialNumber;
                        [Rocket.Surgery.LaunchPad.Api.IfMatch] public string? IfMatch { get; set; } = ifMatch;
                        public Request With(string serialNumber) => new(Id, serialNumber, IfMatch);
                    }
                """
            ).Replace("state with { SerialNumber = serialNumber }", "state.With(serialNumber)"),
            IfMatch
        );

        await Verify(result);
    }

    [Test]
    public async Task Should_Report_An_Entity_Tag_The_Patched_Request_Has_No_Member_For()
    {
        var result = await LeftAlone(
            TaggedOperations("public record Request(string Id, string SerialNumber, string Version) : IRequest<RocketModel>;"),
            IfMatch
        );

        await VerifyDiagnostics(result);
    }

    // An optional entity tag on the patch would let PATCH change the resource without one where PUT requires it: the full request's handler
    // would get null in a member declared non-nullable. The patch's member must be required too.
    [Test]
    public async Task Should_Report_An_Optional_Entity_Tag_Copied_To_A_Required_One()
    {
        var result = await LeftAlone(
            TaggedOperations("public record Request(string Id, string SerialNumber, [property: Rocket.Surgery.LaunchPad.Api.IfMatch] string Version) : IRequest<RocketModel>;"),
            IfMatch
        );

        await VerifyDiagnostics(result);
    }

    [Test]
    public async Task Should_Report_An_Entity_Tag_Of_Another_Type_Than_The_Patched_Request_Has()
    {
        var result = await LeftAlone(
            TaggedOperations(
                "public record Request(string Id, string SerialNumber, [property: Rocket.Surgery.LaunchPad.Api.IfMatch] string Version) : IRequest<RocketModel>;",
                "[Rocket.Surgery.LaunchPad.Api.IfMatch] public int? IfMatch { get; init; }"
            ),
            IfMatch
        );

        await VerifyDiagnostics(result);
    }

    // PATCH takes what PUT takes: a list goes to a list, and a single entity tag doesn't become one of several, or the other way round.
    [Test]
    [Arguments("System.Collections.Generic.IReadOnlyList<string>?", "System.Collections.Generic.IReadOnlyList<string>?", true)]
    [Arguments("string[]", "string[]", true)]
    [Arguments("string", "System.Collections.Generic.IReadOnlyList<string>?", false)]
    [Arguments("System.Collections.Generic.IReadOnlyList<string>?", "string?", false)]
    [Arguments("System.Collections.Generic.IReadOnlyList<string>?", "System.Collections.Generic.IReadOnlyList<string>", false)]
    public async Task Should_Copy_A_List_Of_Entity_Tags_To_A_List(string patch, string full, bool isCopied)
    {
        var result = await LeftAlone(
            isCopied ? [] : _missing,
            TaggedOperations(
                $"public record Request(string Id, string SerialNumber, [property: Rocket.Surgery.LaunchPad.Api.IfMatch] {full} Versions) : IRequest<RocketModel>;",
                $"[Rocket.Surgery.LaunchPad.Api.IfMatch] public {patch} Versions {{ get; init; }} = default!;"
            ).Replace("\"current\"", "default!"),
            IfMatch
        );

        await result.FinalDiagnostics.Any(d => d.Id == "LPAD1050").Should().BeEqualTo(!isCopied);
    }

    [Test]
    public async Task Should_Leave_A_Handler_That_Implements_The_Patch()
    {
        // No partial GetRequest: the handler applies the patch itself, and nothing is generated for it.
        var result = await Generate(
            Mediator.Keryx,
            Operations(
                """
                internal sealed partial class EditRocketHandler(ISender mediator)
                        {
                            private ValueTask<RocketModel> Handle(PatchRequest request, CancellationToken cancellationToken) =>
                                mediator.Send(request.ApplyChanges(new Request(request.Id, "SN12345678")), cancellationToken);
                        }
                """
            )
        );

        await Verify(result);
    }
}
