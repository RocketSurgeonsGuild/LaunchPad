using Rocket.Surgery.LaunchPad.Analyzers.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;

namespace Generators.Hosts.Tests.Readers;

/// <summary>Which part of a call carries a member, and what the call names it.</summary>
public class MemberOriginTests : ReaderTest
{
    private static TypeMember Member(string attributes, string name, params string[] expectedErrors) => TypeMember
                                                                                                      .Of(Operation(HostKind.MinimalApi, $"public sealed record EditRocket({attributes} {( name == "IdempotencyKey" ? "Rocket.Surgery.LaunchPad.Foundation.IdempotencyKey" : "string" )}? {name}) : IRequest<RocketModel>{( name == "IdempotencyKey" ? ", Rocket.Surgery.LaunchPad.Foundation.IIdempotent" : "" )}; [Operation<EditRocket>] public static partial class Host;", expectedErrors).Request)
                                                                                                      .Single();

    // Id is a value of the route in every case.
    [Test]
    [Arguments("", BindingSource.Route)]
    [Arguments("[property: ApiQuery]", BindingSource.Route)]
    [Arguments("[property: ApiHeader]", BindingSource.Header)]
    [Arguments("[property: ApiBody]", BindingSource.Body)]
    [Arguments("[property: ApiBody, ApiHeader]", BindingSource.Header)]
    [Arguments("[property: ApiService, ApiHeader]", BindingSource.Service)]
    [Arguments("[property: ApiIgnore, ApiService]", BindingSource.Ignored)]
    [Arguments("[property: Microsoft.AspNetCore.Mvc.FromHeader]", BindingSource.Header)]
    [Arguments("[property: Microsoft.AspNetCore.Mvc.FromBody]", BindingSource.Body)]
    [Arguments("[property: Microsoft.AspNetCore.Mvc.FromServices]", BindingSource.Service)]
    public async Task Should_Let_An_Attribute_Win_Over_The_Route(string attributes, object expected)
    {
        var origin = MemberOrigin.Of(Member(attributes, "Id"), ["ID"], true);

        await origin.Source.Should().BeEqualTo((BindingSource)expected);
        // As the route writes it.
        await origin.Token.Should().BeEqualTo("ID");
    }

    [Test]
    [Arguments("", true, BindingSource.Body)]
    [Arguments("", false, BindingSource.Query)]
    [Arguments("[property: ApiQuery]", true, BindingSource.Query)]
    [Arguments("[property: ApiRoute]", true, BindingSource.Route)]
    [Arguments("[property: Microsoft.AspNetCore.Mvc.FromQuery]", true, BindingSource.Query)]
    [Arguments("[property: Microsoft.AspNetCore.Mvc.FromRoute]", false, BindingSource.Route)]
    public async Task Should_Ask_The_Verb_Last(string attributes, bool hasBody, object expected)
    {
        var origin = MemberOrigin.Of(Member(attributes, "Name"), ["id"], hasBody);

        await origin.Source.Should().BeEqualTo((BindingSource)expected);
        await origin.Token.Should().BeNull();
    }

    // Neither can be taken from the body or the route, but both can be kept from the caller.
    [Test]
    [Arguments("[property: IfMatch]", "Id", BindingSource.Header, true, false)]
    [Arguments("[property: IfMatch, ApiQuery]", "Id", BindingSource.Header, true, false)]
    [Arguments("[property: IfMatch, ApiIgnore]", "Id", BindingSource.Ignored, false, false)]
    [Arguments("[property: ApiBody]", "IdempotencyKey", BindingSource.Header, false, true)]
    [Arguments("", "IdempotencyKey", BindingSource.Header, false, true)]
    [Arguments("[property: ApiService]", "IdempotencyKey", BindingSource.Service, false, false)]
    public async Task Should_Take_A_Header_With_A_Meaning_From_The_Header(string attributes, string name, object expected, bool isEntityTag, bool isIdempotencyKey)
    {
        var origin = MemberOrigin.Of(Member(attributes, name), ["id", "idempotencyKey"], true);

        await origin.Should().BeEqualTo(new((BindingSource)expected, isEntityTag, isIdempotencyKey, name == "Id" ? "id" : "idempotencyKey"));
    }

    // The key is the member that implements the interface, so one of that name in a request that doesn't is a member like any other.
    [Test]
    public async Task Should_Take_A_Member_Named_As_The_Key_As_Any_Other_Without_The_Interface()
    {
        var member = TypeMember
                    .Of(Operation(HostKind.MinimalApi, "public sealed record EditRocket(string? IdempotencyKey) : IRequest<RocketModel>; [Operation<EditRocket>] public static partial class Host;").Request)
                    .Single();

        await MemberOrigin.Of(member, [], true).Should().BeEqualTo(new(BindingSource.Body, false, false, null));
    }

    [Test]
    [Arguments("", BindingSource.Body, false, false)]
    [Arguments("[property: ApiRoute]", BindingSource.Body, false, false)]
    [Arguments("[property: ApiQuery]", BindingSource.Body, false, false)]
    [Arguments("[property: ApiHeader]", BindingSource.Body, false, false)]
    [Arguments("[property: IfMatch]", BindingSource.Body, true, false)]
    [Arguments("[property: ApiService, ApiHeader]", BindingSource.Service, false, false)]
    [Arguments("[property: ApiIgnore, ApiRoute]", BindingSource.Ignored, false, false)]
    public async Task Should_Take_A_Member_From_The_One_Value_Of_Another_Transport(string attributes, object expected, bool isEntityTag, bool isIdempotencyKey) =>
        await MemberOrigin.InOneValue(Member(attributes, "Id")).Should().BeEqualTo(new((BindingSource)expected, isEntityTag, isIdempotencyKey, null));

    [Test]
    public async Task Should_Take_The_Idempotency_Key_From_The_One_Value_Of_Another_Transport() =>
        await MemberOrigin.InOneValue(Member("", "IdempotencyKey")).Should().BeEqualTo(new(BindingSource.Body, false, true, null));

    [Test]
    [Arguments(BindingSource.Route, true, true)]
    [Arguments(BindingSource.Query, true, true)]
    [Arguments(BindingSource.Header, true, true)]
    [Arguments(BindingSource.Body, false, true)]
    [Arguments(BindingSource.Service, false, false)]
    [Arguments(BindingSource.Ignored, false, false)]
    public async Task Should_Say_What_Is_Text_And_What_A_Caller_Sends(object source, bool isText, bool isSent)
    {
        var origin = new MemberOrigin((BindingSource)source, false, false, null);

        await origin.IsText.Should().BeEqualTo(isText);
        await origin.IsSent.Should().BeEqualTo(isSent);
    }

    // A member of the body is named as the serializer names it, the others as a parameter in C# is.
    [Test]
    [Arguments("[property: ApiHeader(Name = \"X-Url\")]", BindingSource.Header, "X-Url")]
    [Arguments("[property: Microsoft.AspNetCore.Mvc.FromQuery(Name = \"u\")]", BindingSource.Query, "u")]
    [Arguments("[property: ApiHeader]", BindingSource.Header, "uRL")]
    [Arguments("[property: ApiQuery(Name = \"q\")]", BindingSource.Header, "uRL")]
    [Arguments("[property: System.ComponentModel.DataAnnotations.Display(Name = \"Shown\")]", BindingSource.Query, "uRL")]
    [Arguments("[property: ApiQuery(Name = \"q\")]", BindingSource.Route, "URL")]
    [Arguments("", BindingSource.Body, "url")]
    public async Task Should_Name_A_Value(string attributes, object source, string expected)
    {
        var name = WireName.Of(Member(attributes, "URL"), new((BindingSource)source, false, false, (BindingSource)source == BindingSource.Route ? "URL" : null));

        await name.Name.Should().BeEqualTo(expected);
        await name.Unreadable.Should().BeNull();
    }

    [Test]
    public async Task Should_Name_A_Header_With_A_Meaning_By_Its_Own_Name()
    {
        var member = Member("[property: ApiHeader(Name = \"X-Other\")]", "Value");

        await WireName.Of(member, new(BindingSource.Header, true, false, null)).Name.Should().BeEqualTo("If-Match");
        await WireName.Of(member, new(BindingSource.Header, false, true, null)).Name.Should().BeEqualTo("Idempotency-Key");
    }

    [Test]
    public async Task Should_Say_Which_Attribute_Has_A_Name_That_Can_Not_Be_Read()
    {
        var member = Member("[property: ApiHeader(Name = Missing.Name)]", "Tenant", "CS0103");

        await WireName.Of(member, new(BindingSource.Header, false, false, null)).Unreadable!.AttributeClass!.Name.Should().BeEqualTo("ApiHeaderAttribute");
        // The attribute says nothing of a value of the query string.
        await WireName.Of(member, new(BindingSource.Query, false, false, null)).Unreadable.Should().BeNull();
    }
}
