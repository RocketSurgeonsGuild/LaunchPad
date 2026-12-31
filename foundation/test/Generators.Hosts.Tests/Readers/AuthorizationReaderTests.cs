using Rocket.Surgery.LaunchPad.Analyzers.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;

namespace Generators.Hosts.Tests.Readers;

/// <summary>
///     Who may call an operation: what is read is what was written, or nothing at all. The transports' own tests are in
///     <c>Generators.Authorization.Tests</c>.
/// </summary>
public class AuthorizationReaderTests : ReaderTest
{
    private const string Request = "public sealed record EditRocket(string Name) : IRequest<RocketModel>;";

    [Test]
    public async Task Should_Read_All_Settings()
    {
        var operation = Operation(HostKind.MinimalApi, $$"""
            {{Request}}
            [Operation<EditRocket>(Policy = new[] { "crew", "adult" }, Roles = new[] { "pilot" }, AuthenticationSchemes = new[] { "Bearer" })]
            public static partial class Host;
            """);

        var read = await AuthorizationReader.Read(operation).Should().NotBeNull();

        await string.Join(',', read!.Policies).Should().BeEqualTo("crew,adult");
        await string.Join(',', read.Roles).Should().BeEqualTo("pilot");
        await string.Join(',', read.AuthenticationSchemes).Should().BeEqualTo("Bearer");
        await read.AllowAnonymous.Should().BeFalse();
        await Reported(operation).Should().BeEmpty();
    }

    [Test]
    [Arguments("")]
    [Arguments("(AllowAnonymous = false)")]
    public async Task Should_Read_An_Operation_Without_Settings(string settings)
    {
        var operation = Operation(HostKind.GrpcService, $"{Request} [Operation<EditRocket>{settings}] public partial class Host;");

        var read = await AuthorizationReader.Read(operation).Should().NotBeNull();

        await read!.Should().BeEqualTo(new([], [], [], false, []));
        await Reported(operation).Should().BeEmpty();
    }

    // Each of these would ask for less than it says, so the operation is left out.
    [Test]
    [Arguments("Policy = new string[0]", "LPAD1059")]
    [Arguments("Policy = null", "LPAD1059")]
    [Arguments("Policy = new[] { \"crew\", \" \" }", "LPAD1059")]
    [Arguments("Roles = new[] { \"pilot,captain\" }", "LPAD1059")]
    [Arguments("Roles = new[] { \"pilot\" }, AllowAnonymous = true", "LPAD1057")]
    public async Task Should_Read_Nothing_Of_A_Setting_That_Asks_For_Less(string settings, string id)
    {
        var operation = Operation(HostKind.MinimalApi, $"{Request} [Operation<EditRocket>({settings})] public static partial class Host;");

        await AuthorizationReader.Read(operation).Should().BeNull();
        await Reported(operation).Should().BeEqualTo(id);
    }

    // A constant another generator writes has no value while the server is generated.
    [Test]
    [Arguments("Policy = new[] { Missing.Policy }")]
    [Arguments("Roles = Missing.Roles")]
    [Arguments("AuthenticationSchemes = new[] { Missing.Scheme }")]
    [Arguments("AllowAnonymous = Missing.Open")]
    public async Task Should_Read_Nothing_Of_A_Setting_Without_A_Value(string settings)
    {
        var operation = Operation(HostKind.MinimalApi, $"{Request} [Operation<EditRocket>({settings})] public static partial class Host;", "CS0103");

        await AuthorizationReader.Read(operation).Should().BeNull();
        await Reported(operation).Should().BeEqualTo("LPAD1059");
    }

    [Test]
    [Arguments(HostKind.MinimalApi, "")]
    [Arguments(HostKind.Controller, "")]
    [Arguments(HostKind.GrpcService, "")]
    [Arguments(HostKind.GrpcProtoService, "")]
    [Arguments(HostKind.GraphQLMutation, "LPAD1056")]
    [Arguments(HostKind.GraphQLQuery, "LPAD1056")]
    public async Task Should_Say_Which_Transports_Have_No_Scheme(object kind, string id)
    {
        var operation = Operation((HostKind)kind, $"{Request} [Operation<EditRocket>(AuthenticationSchemes = new[] {{ \"Bearer\" }})] public partial class Host;");

        await ( AuthorizationReader.Read(operation) is null ).Should().BeEqualTo(id.Length > 0);
        await Reported(operation).Should().BeEqualTo(id);
    }

    // A controller and a gRPC service have the attributes of their class on every endpoint; nothing else reads them.
    [Test]
    [Arguments(HostKind.MinimalApi, "Authorize", false)]
    [Arguments(HostKind.GraphQLMutation, "Authorize", false)]
    [Arguments(HostKind.Controller, "Authorize", true)]
    [Arguments(HostKind.GrpcService, "Authorize", true)]
    [Arguments(HostKind.GrpcProtoService, "Authorize", true)]
    [Arguments(HostKind.MinimalApi, "AllowAnonymous", false)]
    [Arguments(HostKind.Controller, "AllowAnonymous", true)]
    public async Task Should_Say_Which_Transports_Read_The_Attributes_Of_The_Class(object kind, string attribute, bool isRead)
    {
        var host = Host((HostKind)kind, $"{Request} [Microsoft.AspNetCore.Authorization.{attribute}] [Operation<EditRocket>] public partial class Host;");

        await AuthorizationReader.CanRead(host).Should().BeEqualTo(isRead);
        await Reported(host).Should().BeEqualTo(isRead ? "" : "LPAD1058");
    }

    [Test]
    public async Task Should_Read_Nothing_Of_A_Setting_On_A_Class_That_Lets_Everyone_In()
    {
        var operation = Operation(
            HostKind.Controller,
            $"{Request} [Microsoft.AspNetCore.Authorization.AllowAnonymous] public abstract class Open; [Operation<EditRocket>(Policy = new[] {{ \"crew\" }})] public partial class Host : Open;"
        );

        await AuthorizationReader.Read(operation).Should().BeNull();
        await Reported(operation).Should().BeEqualTo("LPAD1057");
    }
}
