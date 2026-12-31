using Rocket.Surgery.LaunchPad.Analyzers.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;

namespace Generators.Hosts.Tests.Readers;

/// <summary>Where an operation is served over HTTP: at the address that was written, or the one its name and its request's members say, or nowhere.</summary>
public class AddressReaderTests : ReaderTest
{
    private const string Requests = """
        public sealed record GetRocket(System.Guid Id) : IRequest<RocketModel>;
        public sealed record ListRockets(string? Name) : IRequest<RocketModel>;
        public sealed record CreateRocket(string Name) : IRequest<RocketModel>;
        [ApiOperation(Verb = "POST", Path = "{id}/launch")] public sealed record EditRocket(int Id, string Name) : IRequest<RocketModel>;
        """;

    [Test]
    [Arguments("GetRocket", "", "Get {id:guid} id")]
    [Arguments("ListRockets", "", "Get  ")]
    [Arguments("CreateRocket", "", "Post  ")]
    // Only what the host isn't about is in the route.
    [Arguments("GetRocket", "", "Get {id:guid}/rocket id", "CrewEndpoints")]
    // What the request says, and the operation's own settings, which win.
    [Arguments("EditRocket", "", "Post {id}/launch id")]
    [Arguments("EditRocket", "(Route = \"{id}/name\")", "Post {id}/name id")]
    [Arguments("EditRocket", "(Verb = \"PATCH\", Route = \"{id:int}/{name}\")", "Patch {id:int}/{name} id,name")]
    public async Task Should_Read_The_Verb_And_The_Route(string request, string settings, string expected, string host = "RocketsEndpoints")
    {
        var operation = Operation(HostKind.MinimalApi, $"{Requests} [Operation<{request}>{settings}] public static partial class {host};");

        var address = AddressReader.Read(operation, TypeMember.Of(operation.Request));

        await $"{address.Verb} {address.Route} {string.Join(',', address.Tokens)}".Should().BeEqualTo(expected);
    }

    [Test]
    [Arguments("CreateRocket", true, true)]
    [Arguments("EditRocket", false, true)]
    [Arguments("GetRocket", false, false)]
    public async Task Should_Say_What_Creates_And_What_Has_A_Body(string request, bool creates, bool hasBody)
    {
        var operation = Operation(HostKind.MinimalApi, $"{Requests} [Operation<{request}>] public static partial class Host;");

        var address = AddressReader.Read(operation, TypeMember.Of(operation.Request));

        await address.Creates.Should().BeEqualTo(creates);
        await address.HasBody.Should().BeEqualTo(hasBody);
    }

    // Taken for one that isn't there, it would put the operation at another address.
    [Test]
    public async Task Should_Report_A_Setting_Without_A_Value()
    {
        var host = Host(
            HostKind.MinimalApi,
            $"{Requests} [OperationHost(Group = Missing.Group, Version = \"1.0\")] [Operation<GetRocket>(Route = Missing.Route)] public static partial class Host;",
            "CS0103"
        );
        var operation = Operation(host);

        await AddressReader.CanRead(host, ["Version"]).Should().BeTrue();
        await AddressReader.CanRead(operation, [("Verb", "Verb")]).Should().BeTrue();
        await Reported(host).Should().BeEmpty();
        await AddressReader.CanRead(host, ["Group", "Version"]).Should().BeFalse();
        await AddressReader.CanRead(operation, [("Route", "Path"), ("Verb", "Verb")]).Should().BeFalse();
        await Reported(host).Should().BeEqualTo("LPAD1059 LPAD1059");
    }

    // The operation's own setting is the one that counts, so nothing is asked of the request's.
    [Test]
    [Arguments("", false)]
    [Arguments("(Route = \"{id}\")", true)]
    public async Task Should_Report_A_Setting_Of_The_Request_Only_Where_It_Counts(string settings, bool isRead)
    {
        var operation = Operation(
            HostKind.MinimalApi,
            $"[ApiOperation(Path = Missing.Path)] public sealed record GetRocket(int Id) : IRequest<RocketModel>; [Operation<GetRocket>{settings}] public static partial class Host;",
            "CS0103"
        );

        await AddressReader.CanRead(operation, [("Route", "Path")]).Should().BeEqualTo(isRead);
    }

    // MVC takes the routes of the nearest class that has any; a Group or RoutePrefix on the host is nearer than a base class.
    [Test]
    [Arguments("[Microsoft.AspNetCore.Mvc.Route(\"own\")]", "own")]
    [Arguments("", "base")]
    [Arguments("[OperationHost(Group = \"ships\")]", "")]
    public async Task Should_Find_The_Routes_Of_A_Controller(string attributes, string expected)
    {
        var host = Host(HostKind.Controller, $"{Requests} [Microsoft.AspNetCore.Mvc.Route(\"base\")] public abstract class Base; {attributes} [Operation<GetRocket>] public partial class Host : Base;");

        await string.Join(',', AddressReader.DeclaredRoutes(host).Select(AddressReader.Template)).Should().BeEqualTo(expected);
    }

    [Test]
    public async Task Should_Report_A_Route_Whose_Template_Is_In_The_Code_Of_Its_Attribute()
    {
        var host = Host(HostKind.Controller, $"{Requests} public sealed class ShipsAttribute() : Microsoft.AspNetCore.Mvc.RouteAttribute(\"ships\"); [Ships] [Operation<GetRocket>] public partial class Host;");

        await AddressReader.CanReadRoutes(host, AddressReader.DeclaredRoutes(host)).Should().BeFalse();
        await Reported(host).Should().BeEqualTo("LPAD1059");
    }

    // The names of a route's values don't matter; the version does.
    [Test]
    public async Task Should_Find_The_Operations_With_One_Address()
    {
        var duplicates = AddressReader.DuplicateRoutes(
            [
                (HttpVerb.Get, "{id}", null), (HttpVerb.Get, "/{rocketId:guid}/", null), (HttpVerb.Get, "{id}", "2.0"), (HttpVerb.Put, "{id}", null), (HttpVerb.Get, "Names", null), (HttpVerb.Get, "names", null),
            ]
        );

        await string.Join(' ', duplicates.Select(same => string.Join(',', same))).Should().BeEqualTo("0,1 4,5");
    }
}
