using Rocket.Surgery.LaunchPad.Analyzers.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;

namespace Generators.Hosts.Tests.Readers;

/// <summary>Where the value of each member of a request comes from.</summary>
public class BindingReaderTests : ReaderTest
{
    private static RequestBinding? Read(OperationContext operation, bool isHttp = true)
    {
        var members = TypeMember.Of(operation.Request);
        return BindingReader.Read(operation, operation.Request, members, isHttp ? AddressReader.Read(operation, members) : null);
    }

    private static OperationContext Edit(string members, string settings = "Verb = \"PUT\"", params string[] expectedErrors) =>
        Operation(HostKind.MinimalApi, $"public sealed record EditRocket({members}) : IRequest<RocketModel>{( members.Contains(" IdempotencyKey") ? ", Rocket.Surgery.LaunchPad.Foundation.IIdempotent" : "" )}; [Operation<EditRocket>({settings})] public static partial class Host;", expectedErrors);

    // An attribute wins, then a value of the route; then the verb decides between the body and the query string.
    [Test]
    [Arguments("PUT", "Id:Route:id Name:Body:name Page:Query:page Tenant:Header:X-Tenant Tag:Header:If-Match IdempotencyKey:Header:Idempotency-Key Clock:Service:clock Note:Ignored:note")]
    [Arguments("GET", "Id:Route:id Name:Query:name Page:Query:page Tenant:Header:X-Tenant Tag:Header:If-Match IdempotencyKey:Header:Idempotency-Key Clock:Service:clock Note:Ignored:note")]
    public async Task Should_Say_Where_Each_Member_Comes_From(string verb, string expected)
    {
        var operation = Edit(
            """
            int Id, string Name, [property: ApiQuery] int Page, [property: ApiHeader(Name = "X-Tenant")] string Tenant, [property: IfMatch] string? Tag,
            Rocket.Surgery.LaunchPad.Foundation.IdempotencyKey? IdempotencyKey, [property: ApiService] System.TimeProvider Clock, [property: ApiIgnore] string? Note
            """,
            $"Verb = \"{verb}\", Route = \"{{id}}\""
        );

        var binding = await Read(operation).Should().NotBeNull();

        await string.Join(' ', binding!.Members.Select(m => $"{m.Name}:{m.Source}:{m.WireName}")).Should().BeEqualTo(expected);
        await Reported(operation).Should().BeEmpty();
    }

    [Test]
    [Arguments("string", ParseKind.String)]
    [Arguments("System.DayOfWeek", ParseKind.Enum)]
    [Arguments("System.Uri", ParseKind.Uri)]
    [Arguments("int?", ParseKind.Parsable)]
    [Arguments("System.Guid", ParseKind.Parsable)]
    [Arguments("bool", ParseKind.ParsableExplicitly)]
    [Arguments("System.DateOnly[]", ParseKind.Parsable)]
    public async Task Should_Say_How_A_Value_Is_Parsed(string type, object expected)
    {
        var binding = await Read(Edit($"[property: ApiQuery] {type} Value")).Should().NotBeNull();

        await binding!.Members.Single().ParseKind.Should().BeEqualTo((ParseKind)expected);
    }

    [Test]
    [Arguments("[property: IfMatch] string Tag", EntityTagKind.String, true)]
    [Arguments("[property: IfMatch] byte[]? Tag", EntityTagKind.Bytes, false)]
    [Arguments("[property: IfMatch] int Tag", EntityTagKind.Value, true)]
    [Arguments("[property: IfMatch] System.Net.IPAddress? Tag", EntityTagKind.Object, false)]
    public async Task Should_Read_An_Entity_Tag(string member, object kind, bool isRequired)
    {
        var binding = await Read(Edit(member)).Should().NotBeNull();

        var tag = binding!.Members.Single();
        await tag.EntityTag.Should().BeEqualTo((EntityTagKind)kind);
        await tag.IsRequiredEntityTag.Should().BeEqualTo(isRequired);
        // Always bound as optional text, or the binder would answer before the server does.
        await tag.Type.Should().BeEqualTo("string?");
    }

    [Test]
    [Arguments("string Name", "Route = \"{id}\"", "LPAD1003")]
    [Arguments("[property: ApiRoute] string Name", "Route = \"names\"", "LPAD1004")]
    [Arguments("[property: ApiQuery] RocketModel Rocket", "Verb = \"PUT\"", "LPAD1005")]
    [Arguments("[property: IfMatch] object Tag", "Verb = \"PUT\"", "LPAD1046")]
    public async Task Should_Report_A_Member_That_Can_Not_Be_Bound(string members, string settings, string id)
    {
        var operation = Edit(members, settings);

        await Read(operation).Should().BeNull();
        await Reported(operation).Should().BeEqualTo(id);
    }

    // From a header of another name the value would be the caller's to say. gRPC and GraphQL have no headers, so there the name doesn't matter.
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Report_A_Header_Without_A_Readable_Name_Over_Http(bool isHttp)
    {
        var operation = Edit("[property: ApiHeader(Name = Missing.Header)] string Tenant", expectedErrors: "CS0103");

        await ( Read(operation, isHttp) is null ).Should().BeEqualTo(isHttp);
        await Reported(operation).Should().BeEqualTo(isHttp ? "LPAD1059" : "");
    }

    // Another transport carries the request as one value, so where HTTP takes a member from can't be wrong there.
    [Test]
    [Arguments("[ApiRoute] public string? Name { get; init; }", "LPAD1004 LPAD1006")]
    [Arguments("[Microsoft.AspNetCore.Mvc.FromRoute] public string? Name { get; set; }", "LPAD1004")]
    [Arguments("[ApiQuery] public RocketModel? Rocket { get; set; }", "LPAD1005")]
    [Arguments("[ApiHeader] public RocketModel? Rocket { get; set; }", "LPAD1005")]
    [Arguments("[ApiHeader] public string? Tenant { get; init; }", "LPAD1006")]
    [Arguments("[IfMatch] public string? Tag { get; init; }", "LPAD1006")]
    [Arguments("public Rocket.Surgery.LaunchPad.Foundation.IdempotencyKey? IdempotencyKey { get; init; }", "LPAD1006")]
    public async Task Should_Leave_Out_Where_Http_Binds_A_Member_From_On_Another_Transport(string member, string overHttp)
    {
        const string Settings = "(Verb = \"PUT\", Route = \"rockets\")";
        await Made("class", member, Settings, overHttp);

        var operation = Operation(HostKind.GrpcService, $"public sealed class ChangeRocket{( member.Contains(" IdempotencyKey") ? " : IRequest<RocketModel>, Rocket.Surgery.LaunchPad.Foundation.IIdempotent" : " : IRequest<RocketModel>" )} {{ {member} }} [Operation<ChangeRocket>] public partial class Host;");
        var binding = await Read(operation, isHttp: false).Should().NotBeNull();

        await binding!.Members.Single().Source.Should().BeEqualTo(BindingSource.Body);
        await Reported(operation).Should().BeEmpty();
    }

    // An entity tag of a type LaunchPad can't compare is as wrong on every transport.
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Report_The_Type_Of_An_Entity_Tag_On_Every_Transport(bool isHttp)
    {
        var operation = Edit("[property: IfMatch] object Tag");

        await Read(operation, isHttp).Should().BeNull();
        await Reported(operation).Should().BeEqualTo("LPAD1046");
    }

    // Without a body the server makes the request, and the first member it can't set is enough to say so.
    [Test]
    [Arguments("class", "public string? Name { get; } public string? Site { get; }", "LPAD1006")]
    [Arguments("class", "public string? Name { get; init; }", "")]
    public async Task Should_Report_A_Request_That_Can_Not_Be_Made(string kind, string members, string expected) =>
        await Made(kind, members, "(Verb = \"GET\")", expected);

    // With one it is changed after it was read: a record by `with`, a class by an assignment, which every member from elsewhere needs. What the
    // body has is the serializer's to set.
    [Test]
    [Arguments("class", "public int Id { get; } public string? Name { get; }", "LPAD1006")]
    [Arguments("class", "public int Id { get; init; } [ApiHeader] public string? Tenant { get; init; }", "LPAD1006 LPAD1006")]
    [Arguments("class", "public int Id { get; set; } public string? Name { get; }", "")]
    [Arguments("record", "public int Id { get; init; } [ApiHeader] public string? Tenant { get; init; }", "")]
    public async Task Should_Report_A_Request_That_Can_Not_Be_Changed(string kind, string members, string expected) =>
        await Made(kind, members, "(Verb = \"PUT\", Route = \"{id}\")", expected);

    private static async Task Made(string kind, string members, string settings, string expected)
    {
        var operation = Operation(HostKind.MinimalApi, $"public sealed {kind} ChangeRocket{( members.Contains(" IdempotencyKey") ? " : IRequest<RocketModel>, Rocket.Surgery.LaunchPad.Foundation.IIdempotent" : " : IRequest<RocketModel>" )} {{ {members} }} [Operation<ChangeRocket>{settings}] public static partial class Host;");

        await ( Read(operation) is null ).Should().BeEqualTo(expected.Length > 0);
        await Reported(operation).Should().BeEqualTo(expected);
    }
}
