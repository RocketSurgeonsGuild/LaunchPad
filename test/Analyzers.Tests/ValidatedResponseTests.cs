using System.Globalization;

using Microsoft.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.Extensions.Testing.SourceGenerators;

using Rocket.Surgery.LaunchPad.Analyzers.Validation;
using Rocket.Surgery.LaunchPad.Foundation;

namespace Analyzers.Tests;

/// <summary>
///     LPAD1045: a request has rules, wherever they are declared, and its response has no case for the failures. What the mediator does with
///     such a request is in <c>Validation.Transports.Tests</c>.
/// </summary>
public class ValidatedResponseTests() : GeneratorTest()
{
    private const string Header = """
        #nullable enable
        using System.Threading.Tasks;
        using Keryx;
        using Rocket.Surgery.LaunchPad.Foundation;
        using Rocket.Surgery.LaunchPad.Validation;
        using Rocket.Surgery.LaunchPad.Validation.Rules;

        """;

    private const string Responses = """

        namespace Sample.Core
        {
            public record Rocket(string Name);

            [System.Runtime.CompilerServices.Union]
            public readonly struct Found : System.Runtime.CompilerServices.IUnion
            {
                public Found(Rocket value) => Value = value;
                public Found(NotFound value) => Value = value;
                public object? Value { get; }
            }

            [System.Runtime.CompilerServices.Union]
            public readonly struct Validated : System.Runtime.CompilerServices.IUnion
            {
                public Validated(Rocket value) => Value = value;
                public Validated(UnprocessableEntity value) => Value = value;
                public object? Value { get; }
            }

            [System.Runtime.CompilerServices.Union]
            public readonly struct AnyProblem : System.Runtime.CompilerServices.IUnion
            {
                public AnyProblem(Rocket value) => Value = value;
                public AnyProblem(Problem value) => Value = value;
                public object? Value { get; }
            }
        }
        """;

    private const string Attributes = "[Validate] public sealed record Request([property: NotEmpty] string Name) : IRequest<TResponse>;";
    private const string Function = "public sealed record Request(string Name) : IRequest<TResponse>; private static void Validate(IValidationBuilder<Request> v) => v.Ensure(x => x.Name).NotEmpty();";
    private const string Class = "public sealed record Request(string Name) : IRequest<TResponse>; public sealed partial class Rules : IValidatorDefinition<Request> { public void Validate(IValidationBuilder<Request> v) => v.Ensure(x => x.Name).NotEmpty(); }";
    private const string Interface = "public sealed record Request(string Name) : IRequest<TResponse>, INamed; [Validate] public interface INamed { [NotEmpty] string Name { get; } }";
    private const string Base = "public sealed record Request(string Name) : Named(Name), IRequest<TResponse>; [Validate] public abstract record Named([property: NotEmpty] string Name);";
    private const string BaseFunction = "public sealed record Request(string Name) : Named(Name), IRequest<TResponse>; public abstract record Named(string Name); private static void Validate(IValidationBuilder<Named> v) => v.Ensure(x => x.Name).NotEmpty();";
    private const string ResponseOfBase = "[Validate] public sealed record Request([property: NotEmpty] string Name) : Query; public abstract record Query : IRequest<TResponse>;";

    private GeneratorTestContextBuilder Application =>
        Builder
           .WithGenerator<ValidatorGenerator>()
           .WithGenerator<ValidationResultGenerator>()
           .AddReferences(typeof(UnprocessableEntity), typeof(Keryx.IRequest<>), typeof(IServiceCollection))
           .AddReferences(System.Reflection.Assembly.Load("System.ComponentModel"));

    [Test]
    [MatrixDataSource]
    public async Task Should_Report_A_Request_With_Rules_Whose_Response_Cannot_Carry_The_Failures(
        [Matrix(Attributes, Function, Class, Interface, Base, BaseFunction, ResponseOfBase)] string request,
        [Matrix("Rocket", "Found", "string")] string response
    )
    {
        var source = Operation(request, response);
        var reported = await Report(source);

        var diagnostic = await reported.Should().HaveSingleItem();
        await diagnostic.Severity.Should().BeEqualTo(DiagnosticSeverity.Error);
        await diagnostic.GetMessage(CultureInfo.InvariantCulture).Should().StartWith("Sample.Core.GetRocket.Request is validated, but its response ");
        await Text(source, diagnostic).Should().BeEqualTo("Request");
    }

    [Test]
    [MatrixDataSource]
    public async Task Should_Not_Report_A_Response_That_Carries_The_Failures(
        [Matrix(Attributes, Function, Class, Interface, Base, BaseFunction, ResponseOfBase)] string request,
        [Matrix("Validated", "AnyProblem")] string response
    ) =>
        await ( await Report(Operation(request, response)) ).Should().BeEmpty();

    [Test]
    // Nothing validates it.
    [Arguments("public sealed record Request(string Name) : IRequest<Rocket>;")]
    // Its type doesn't say that it is validated (LPAD3002).
    [Arguments("public sealed record Request([property: NotEmpty] string Name) : IRequest<Rocket>;")]
    // These throw, as there is no response to carry anything.
    [Arguments("[Validate] public sealed record Request([property: NotEmpty] string Name) : IRequest;")]
    [Arguments("[Validate] public sealed record Request([property: NotEmpty] string Name) : IStreamRequest<Rocket>;")]
    // Nobody sends it.
    [Arguments("[Validate] public abstract record Request([property: NotEmpty] string Name) : IRequest<Rocket>;")]
    [Arguments("[Validate] public sealed record Options([property: NotEmpty] string Name);")]
    public async Task Should_Not_Report_What_Has_Nothing_To_Answer(string request) =>
        await ( await Report(Operation(request, "Rocket")) ).Should().BeEmpty();

    // The rules are in the library, which its manifest says.
    [Test]
    public async Task Should_Report_A_Request_Whose_Rules_Are_In_A_Referenced_Assembly()
    {
        var library = await Application
                           .WithProjectName("Contracts")
                           .AddSources(Header + "namespace Contracts { [Validate] public interface INamed { [NotEmpty] string Name { get; } } }")
                           .Build()
                           .GenerateAsync(TestContext.CancellationToken);
        var reported = await Report(Operation("public sealed record Request(string Name) : IRequest<Rocket>, Contracts.INamed;", ""), library);

        await reported.Should().HaveSingleItem();
    }

    // The application adds the rules, so it is told, at its function.
    [Test]
    [Arguments("Contracts.Rocket", 1)]
    [Arguments("Rocket.Surgery.LaunchPad.Events.Outcome", 0)]
    public async Task Should_Report_A_Function_For_A_Request_Of_A_Referenced_Assembly(string response, int count)
    {
        var library = await Application
                           .WithProjectName("Contracts")
                           .AddReferences(typeof(Rocket.Surgery.LaunchPad.Events.Outcome))
                           .AddSources(Header + $"namespace Contracts {{ public record Rocket(string Name); public sealed record GetRocket(string Name) : IRequest<global::{response}>; }}")
                           .Build()
                           .GenerateAsync(TestContext.CancellationToken);
        var source = Header + "namespace Sample.Core { public static partial class Rules { private static void Validate(IValidationBuilder<Contracts.GetRocket> v) => v.Ensure(x => x.Name).NotEmpty(); } }";
        var reported = await Report(source, library);

        await reported.Length.Should().BeEqualTo(count);
        foreach (var diagnostic in reported)
        {
            await Text(source, diagnostic).Should().BeEqualTo("Validate");
        }
    }

    [Test]
    public async Task Should_Report_Nothing_Where_Validation_Is_Off()
    {
        var result = await Application
                          .AddGlobalOption("build_property.LaunchPadEnableValidation", "false")
                          .AddSources(Operation(Attributes, "Rocket"))
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await Reported(result).Should().BeEmpty();
    }

    private static string Operation(string request, string response) =>
        Header + "namespace Sample.Core { public static partial class GetRocket { " + request.Replace("TResponse", response, StringComparison.Ordinal) + " } }" + Responses;

    private async Task<Diagnostic[]> Report(string source, GeneratorTestResults? library = null)
    {
        var builder = Application.AddReferences(typeof(Rocket.Surgery.LaunchPad.Events.Outcome));
        if (library is { }) builder = builder.AddCompilationReferences(library);
        var result = await builder.AddSources(source).Build().GenerateAsync(TestContext.CancellationToken);
        await result.FinalCompilation.GetDiagnostics().Where(x => x.Severity == DiagnosticSeverity.Error).Select(x => x.ToString()).Should().BeEmpty();
        return Reported(result);
    }

    // What is underlined: a generator reports a position in a file, without its syntax tree.
    private static string Text(string source, Diagnostic diagnostic) => source.Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length);

    private static Diagnostic[] Reported(GeneratorTestResults result) =>
        [.. result.Results.Values.SelectMany(x => x.Diagnostics).Where(x => x.Id == "LPAD1045")];
}
