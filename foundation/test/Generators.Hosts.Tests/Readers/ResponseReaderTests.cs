using Rocket.Surgery.LaunchPad.Analyzers.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;
using Rocket.Surgery.LaunchPad.Analyzers.Mediator;

namespace Generators.Hosts.Tests.Readers;

/// <summary>
///     What a request answers: which type the transports carry, which cases are errors, and what is sent as headers. The same responses, compared
///     between the servers and the JSON context, are in <c>Generators.Json.Tests</c>.
/// </summary>
public class ResponseReaderTests : ReaderTest
{
    private static OperationContext Ask(string answers, string declarations = "") =>
        Operation(HostKind.MinimalApi, $"public sealed record GetRocket(int? After) : {answers}; {declarations} [Operation<GetRocket>] public static partial class Host;");

    private static ResponseTypes? Read(OperationContext operation) => Requests.Of(operation.Request) is var (kind, returned) ? ResponseReader.Read(operation, kind, returned) : null;

    [Test]
    [Arguments("IRequest<RocketModel>", "", "Unary Server.RocketModel ")]
    [Arguments("IRequest<RocketModel?>", "", "Unary Server.RocketModel? null ")]
    [Arguments("IRequest<int?>", "", "Unary int? null ")]
    [Arguments("IRequest", "", "Void  ")]
    [Arguments("IRequest<NoContent>", "", "Void Rocket.Surgery.LaunchPad.Foundation.NoContent ")]
    [Arguments("IStreamRequest<RocketModel>", "", "Stream Server.RocketModel ")]
    // The value case is what the transports carry, wherever it is in the union.
    [Arguments("IRequest<Result>", "public union Result(NotFound, RocketModel);", "Unary Server.RocketModel 404")]
    [Arguments("IRequest<Result?>", "public union Result(RocketModel, NotFound);", "Unary Server.RocketModel null 404")]
    [Arguments("IRequest<Result>", "public union Result(NoContent, NotFound);", "Void Rocket.Surgery.LaunchPad.Foundation.NoContent 404")]
    [Arguments("IStreamRequest<Result>", "public sealed record NameConflict(string Name); public union Result(RocketModel, NameConflict);", "Stream Server.RocketModel 409")]
    // One case is no choice: the type is a plain response.
    [Arguments("IRequest<Result>", "public union Result(RocketModel);", "Unary Server.Result ")]
    public async Task Should_Read_What_Is_Answered(string answers, string declarations, string expected)
    {
        var operation = Ask(answers, declarations);

        var response = await Read(operation).Should().NotBeNull();

        await $"{response!.Kind} {response.Value?.ToDisplayString()} {( response.IsNullable ? "null " : "" )}{string.Join(',', response.Union?.Errors.Select(c => c.StatusCode) ?? [])}".Should().BeEqualTo(expected);
        await Reported(operation).Should().BeEmpty();
    }

    [Test]
    public async Task Should_Report_A_Second_Value_Of_A_Union()
    {
        var operation = Ask("IRequest<Result>", "public sealed record Shuttle(string Name); public union Result(RocketModel, Shuttle);");

        await Read(operation).Should().BeNull();
        await Reported(operation).Should().BeEqualTo("LPAD1028");
    }

    [Test]
    [Arguments("[Creates<GetRocket>]", "GetRocket created")]
    [Arguments("[Creates(typeof(GetRocket))]", "GetRocket created")]
    [Arguments("[Starts<GetRocket>]", "GetRocket started")]
    [Arguments("", " created")]
    public async Task Should_Read_The_Operation_A_Response_Points_At(string attribute, string expected)
    {
        var operation = Ask("IRequest<Launch>", $"{attribute} public sealed record Launch(int Id);");

        var target = await ResponseReader.Target(operation, Read(operation)!).Should().NotBeNull();

        await $"{target!.Request?.Name} {( target.StartsWork ? "started" : "created" )}".Should().BeEqualTo(expected);
    }

    [Test]
    public async Task Should_Report_A_Response_That_Is_Created_And_Started()
    {
        var operation = Ask("IRequest<Launch>", "[Creates<GetRocket>] [Starts<GetRocket>] public sealed record Launch(int Id);");

        await ResponseReader.Target(operation, Read(operation)!).Should().BeNull();
        await Reported(operation).Should().BeEqualTo("LPAD1047");
    }

    // A stream has no one value whose members could be headers.
    [Test]
    [Arguments("IRequest<Launch>", "Tag Wait")]
    [Arguments("IStreamRequest<Launch>", " ")]
    public async Task Should_Read_The_Headers_Of_One_Value(string answers, string expected)
    {
        var operation = Ask(answers, "public sealed record Launch([property: ETag] string Tag, [property: RetryAfter] System.TimeSpan? Wait);");

        var headers = await ResponseReader.Headers(operation, Read(operation)!).Should().NotBeNull();

        await $"{headers!.ETag} {headers.RetryAfter}".Should().BeEqualTo(expected);
    }

    [Test]
    [Arguments("[property: ETag] object Tag", "LPAD1046")]
    [Arguments("[property: RetryAfter] string Wait", "LPAD1048")]
    public async Task Should_Report_A_Header_Of_A_Wrong_Type(string member, string id)
    {
        var operation = Ask("IRequest<Launch>", $"public sealed record Launch({member});");

        await ResponseReader.Headers(operation, Read(operation)!).Should().BeNull();
        await Reported(operation).Should().BeEqualTo(id);
    }

    [Test]
    [Arguments("IRequest<CursorPage<RocketModel>>", "Cursor after")]
    [Arguments("IRequest<OffsetPage<RocketModel>>", "Offset page")]
    [Arguments("IStreamRequest<CursorPage<RocketModel>>", "None ")]
    [Arguments("IRequest<RocketModel>", "None ")]
    public async Task Should_Read_Which_Page_Is_Asked_For(string answers, string expected)
    {
        var operation = Ask(answers);
        var members = TypeMember.Of(operation.Request);

        var (kind, parameter) = ResponseReader.Paging(Read(operation)!, operation.Request, BindingReader.Read(operation, operation.Request, members, AddressReader.Read(operation, members))!.Members);

        await $"{kind} {parameter}".Should().BeEqualTo(expected);
    }
}
