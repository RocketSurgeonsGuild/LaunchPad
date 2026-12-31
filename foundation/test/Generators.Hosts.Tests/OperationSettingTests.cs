using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Rocket.Surgery.Extensions.Testing.SourceGenerators;
using static Generators.Hosts.Tests.OperationSettingTests.On;
using static Generators.Hosts.Tests.OperationSettingTests.Transport;

namespace Generators.Hosts.Tests;

/// <summary>
///     What each transport does with each setting an application can write on an operation: use it, report it or leave it out. A new setting
///     fails <see cref="Should_Know_Every_Setting" /> until <see cref="Settings" /> says so for every transport, and each answer is compared with
///     what the generators really do.
/// </summary>
public class OperationSettingTests() : GeneratorTest()
{
    public enum Transport { MinimalApi, Controller, CodeFirstGrpc, ProtoFirstGrpc, GraphQL }

    public enum Does
    {
        /// <summary>The generated server is another one with the setting.</summary>
        Use,

        /// <summary>The setting can't be what it says there, and a diagnostic says so.</summary>
        Report,

        /// <summary>The setting is about something the transport doesn't have: the server is the same with and without it.</summary>
        LeaveOut,
    }

    /// <summary>The attributes a setting can be on.</summary>
    public enum On { Operation, Host, Request }

    /// <summary>A setting, a value to write, and what each transport does with it.</summary>
    /// <param name="Value">A value that isn't the default of the host in <see cref="Source" />.</param>
    /// <param name="Http">What a Minimal API and a controller do, which is always the same.</param>
    private sealed record Setting(On On, string Name, string Value, Does Http, Does CodeFirstGrpc, Does ProtoFirstGrpc, Does GraphQL)
    {
        /// <summary>The value for a Minimal API and a controller, where the setting needs another one beside it there.</summary>
        public string HttpValue { get; init; } = Value;
    }

    // What a server has no place for: gRPC and GraphQL have no route, verb, tags, status code, API version or OpenAPI document. A gRPC contract
    // has no summary. A code-first contract names its methods after the requests. On a host, which is of one transport, such a setting is reported
    // (LPAD1021). On a request it is right for another host, so it is left out.
    private static readonly Setting[] Settings =
    [
        new(Operation, "Route", "\"{id}/name\"", Does.Use, Does.Report, Does.Report, Does.Report),
        // A GET is a query, which a mutation host can't have.
        new(Operation, "Verb", "\"GET\"", Does.Use, Does.Report, Does.Report, Does.Report),
        // The proto-first service has a second rpc of this name.
        new(Operation, "Name", "\"RenameRocket\"", Does.Use, Does.Report, Does.Use, Does.Use),
        new(Operation, "Summary", "\"Another summary\"", Does.Use, Does.Report, Does.Report, Does.Use),
        new(Operation, "Description", "\"Another description\"", Does.Use, Does.Report, Does.Report, Does.Use),
        new(Operation, "Tags", "new[] { \"tag\" }", Does.Use, Does.Report, Does.Report, Does.Report),
        // Who may call an operation is never left out: a transport enforces it or reports it.
        new(Operation, "Policy", "new[] { \"policy\" }", Does.Use, Does.Use, Does.Use, Does.Use),
        new(Operation, "Roles", "new[] { \"role\" }", Does.Use, Does.Use, Does.Use, Does.Use),
        new(Operation, "AuthenticationSchemes", "new[] { \"scheme\" }", Does.Use, Does.Use, Does.Use, Does.Report),
        new(Operation, "AllowAnonymous", "true", Does.Use, Does.Use, Does.Use, Does.Use),
        new(Operation, "Version", "\"2.0\"", Does.Use, Does.Report, Does.Report, Does.Report),
        new(Operation, "Audience", "ApiAudience.Public", Does.Use, Does.Report, Does.Report, Does.Report),
        new(Operation, "Input", "typeof(EditRocketInput)", Does.Use, Does.Use, Does.Use, Does.Use),
        // The .proto names a proto-first service.
        new(Host, "Group", "\"ships\"", Does.Use, Does.Use, Does.Report, Does.Report),
        new(Host, "RoutePrefix", "\"internal\"", Does.Use, Does.Report, Does.Report, Does.Report),
        new(Host, "Version", "\"2.0\"", Does.Use, Does.Report, Does.Report, Does.Report),
        // Without Asp.Versioning nothing would map the version, which LPAD1024 says of an operation that has one.
        new(Host, "VersionInQueryString", "true", Does.Report, Does.Report, Does.Report, Does.Report) { HttpValue = "true, Version = \"2.0\"" },
        new(Request, "Path", "\"{id}/name\"", Does.Use, Does.LeaveOut, Does.LeaveOut, Does.LeaveOut),
        new(Request, "Verb", "\"GET\"", Does.Use, Does.LeaveOut, Does.LeaveOut, Does.Report),
        new(Request, "Name", "\"RenameRocket\"", Does.Use, Does.LeaveOut, Does.Use, Does.LeaveOut),
        new(Request, "Summary", "\"Another summary\"", Does.Use, Does.LeaveOut, Does.LeaveOut, Does.Use),
        new(Request, "Description", "\"Another description\"", Does.Use, Does.LeaveOut, Does.LeaveOut, Does.Use),
        new(Request, "Tags", "new[] { \"tag\" }", Does.Use, Does.LeaveOut, Does.LeaveOut, Does.LeaveOut),
        new(Request, "GraphQLName", "\"renameRocket\"", Does.LeaveOut, Does.LeaveOut, Does.LeaveOut, Does.Use),
        new(Request, "GraphQLOperation", "GraphQLOperation.Query", Does.LeaveOut, Does.LeaveOut, Does.LeaveOut, Does.Report),
        new(Request, "SuccessStatusCode", "202", Does.Use, Does.LeaveOut, Does.LeaveOut, Does.LeaveOut),
    ];

    public static IEnumerable<(On On, string Setting, Transport Transport, Does Does)> Cases() =>
        from setting in Settings
        from transport in Enum.GetValues<Transport>()
        select (setting.On, setting.Name, transport, transport switch
        {
            MinimalApi or Controller => setting.Http,
            CodeFirstGrpc => setting.CodeFirstGrpc,
            ProtoFirstGrpc => setting.ProtoFirstGrpc,
            GraphQL => setting.GraphQL,
            _ => throw new ArgumentOutOfRangeException(nameof(transport)),
        });

    [Test]
    public async Task Should_Know_Every_Setting()
    {
        var attributes = CSharpCompilation.Create("Attributes", [CSharpSyntaxTree.ParseText(AttributeSources, new(LanguageVersion.Preview, preprocessorSymbols: ["NET7_0_OR_GREATER"]))], ReferenceAssemblies.AspNetCore);
        IEnumerable<string> Of(On on, string attribute) =>
            attributes.GetTypeByMetadataName("Rocket.Surgery.LaunchPad.Api." + attribute)!
                      .GetMembers()
                      .OfType<IPropertySymbol>()
                      .Where(property => property.SetMethod is { })
                      .Select(property => $"{on}.{property.Name}");

        await Settings.Select(setting => $"{setting.On}.{setting.Name}")
                      .Should()
                      .BeEquivalentTo([.. Of(Operation, "OperationAttribute`1"), .. Of(Host, "OperationHostAttribute"), .. Of(Request, "ApiOperationAttribute")]);
    }

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Should_Use_Or_Report_A_Setting_Or_Leave_It_Out(On on, string setting, Transport transport, Does does)
    {
        var (server, _) = await Generate(transport, null);
        var (changed, reported) = await Generate(transport, Settings.Single(z => z.On == on && z.Name == setting));

        await ( reported.Length > 0 ? Does.Report : changed == server ? Does.LeaveOut : Does.Use ).Should().BeEqualTo(does).Because(string.Join("\n", reported));
        // It says that the setting has no effect, so it has to have none.
        if (reported.Any(z => z.Contains("LPAD1021", StringComparison.Ordinal))) await changed.Should().BeEqualTo(server);
    }

    // [ApiOperation] is on the request, which hosts of several transports can serve.
    [Test]
    public async Task Should_Report_Every_Setting_On_A_Host_That_Has_No_Effect() =>
        await Settings.Where(setting => setting.On != Request && new[] { setting.Http, setting.CodeFirstGrpc, setting.ProtoFirstGrpc, setting.GraphQL }.Contains(Does.LeaveOut))
                      .Select(setting => setting.Name)
                      .Should()
                      .BeEmpty();

    // At the setting, with what to do instead where there is something.
    [Test]
    [Arguments(Operation, "Name", CodeFirstGrpc, "Name = \"RenameRocket\"", "Name of [Operation<EditRocket.Request>] has no effect on RocketsService, which is a gRPC service host: a code-first service names its methods after the requests, so rename the request")]
    [Arguments(Operation, "Route", ProtoFirstGrpc, "Route = \"{id}/name\"", "Route of [Operation<EditRocket.Request>] has no effect on RocketsService, which is a proto-first gRPC service host: gRPC has no routes and verbs")]
    [Arguments(Operation, "Summary", CodeFirstGrpc, "Summary = \"Another summary\"", "Summary of [Operation<EditRocket.Request>] has no effect on RocketsService, which is a gRPC service host: a gRPC service has no descriptions")]
    [Arguments(Operation, "Tags", GraphQL, "Tags = new[] { \"tag\" }", "Tags of [Operation<EditRocket.Request>] has no effect on RocketMutations, which is a GraphQL mutation host: no OpenAPI document describes it")]
    [Arguments(Operation, "Version", GraphQL, "Version = \"2.0\"", "Version of [Operation<EditRocket.Request>] has no effect on RocketMutations, which is a GraphQL mutation host: a GraphQL schema has no API versions")]
    [Arguments(Host, "Version", CodeFirstGrpc, "Version = \"2.0\"", "Version of [OperationHost] has no effect on RocketsService, which is a gRPC service host: a gRPC service is versioned by its package")]
    [Arguments(Host, "Group", ProtoFirstGrpc, "Group = \"ships\"", "Group of [OperationHost] has no effect on RocketsService, which is a proto-first gRPC service host: its .proto names the service")]
    [Arguments(Host, "Group", GraphQL, "Group = \"ships\"", "Group of [OperationHost] has no effect on RocketMutations, which is a GraphQL mutation host: a GraphQL field is in no group")]
    [Arguments(Host, "RoutePrefix", GraphQL, "RoutePrefix = \"internal\"", "RoutePrefix of [OperationHost] has no effect on RocketMutations, which is a GraphQL mutation host: a GraphQL field has no route")]
    public async Task Should_Say_Which_Setting_Has_No_Effect_And_Why(On on, string setting, Transport transport, string at, string message)
    {
        var diagnostics = await Diagnostics(transport, Settings.Single(z => z.On == on && z.Name == setting));

        await diagnostics.Select(z => $"{z.Id} {z.Severity} {z.GetMessage(CultureInfo.InvariantCulture)}").Should().BeEquivalentTo([$"LPAD1021 Warning {message}"]);
        var location = diagnostics.Single().Location;
        await location.SourceTree!.GetText(TestContext.CancellationToken).ToString(location.SourceSpan).Should().BeEqualTo(at);
    }

    // Each where it is written, whatever its value, and once where it is written twice.
    [Test]
    [Arguments("", "[Operation<EditRocket.Request>(Route = \"a\")] public partial class RocketsService; [OperationHost(Version = null!)] public partial class RocketsService;", "Route = \"a\" Version = null!")]
    [Arguments("", "[Listed(Tags = null!)] public partial class RocketsService;", "Tags = null!")]
    [Arguments("CS0643", "[Operation<EditRocket.Request>(Route = \"a\", Route = \"b\")] public partial class RocketsService;", "Route = \"a\"")]
    public async Task Should_Report_A_Setting_Where_It_Is_Written(string error, string hosts, string expected)
    {
        var result = await Hosts(error, $"#nullable enable\nusing Rocket.Surgery.LaunchPad.Api;\nusing Listed = Rocket.Surgery.LaunchPad.Api.OperationAttribute<Sample.Server.EditRocket.Request>;\nnamespace Sample.Server {{ {hosts} }}");

        var diagnostics = Reported(result).Where(z => z.Id == "LPAD1021").ToArray();
        await string.Join(' ', diagnostics.OrderBy(z => z.Location.SourceSpan.Start).Select(z => z.Location.SourceTree!.ToString().Substring(z.Location.SourceSpan.Start, z.Location.SourceSpan.Length))).Should().BeEqualTo(expected);
    }

    // An analyzer can't report in generated code, so it is reported on the host.
    [Test]
    public async Task Should_Report_A_Setting_In_Generated_Code_On_The_Host()
    {
        var result = await Hosts(
            "",
            "namespace Sample.Server { public partial class RocketsService; }",
            "// <auto-generated/>\nusing Rocket.Surgery.LaunchPad.Api;\nnamespace Sample.Server { [Operation<EditRocket.Request>(Route = \"a\")] public partial class RocketsService; }"
        );

        var diagnostic = Reported(result).Single(z => z.Id == "LPAD1021");
        await diagnostic.Location.SourceTree!.ToString().Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length).Should().BeEqualTo("RocketsService");
        await diagnostic.Location.SourceTree.ToString().Should().NotContain("auto-generated");
    }

    private async Task<GeneratorTestResults> Hosts(string error, params string[] sources)
    {
        var contracts = await CompileContracts("namespace Sample.Contracts { public sealed record Placeholder; }");
        var builder = GrpcServer(contracts).AddSources([Source(CodeFirstGrpc, null).Replace("[OperationHost]\n", "", StringComparison.Ordinal).Replace("[Operation<EditRocket.Request>]", "", StringComparison.Ordinal).Replace("public partial class RocketsService;", "", StringComparison.Ordinal), .. sources]);
        return await ( error.Length == 0 ? builder : builder.ExpectCompilerDiagnostics(error) ).Build().GenerateAsync(TestContext.CancellationToken);
    }

    // The compiler accepts it, and an exception would take every file of the generator out of the project.
    [Test]
    [Arguments(Operation, MinimalApi)]
    [Arguments(Operation, Controller)]
    [Arguments(Request, MinimalApi)]
    [Arguments(Request, Controller)]
    public async Task Should_Read_Tags_That_Are_Null_As_None(On on, Transport transport)
    {
        var (server, _) = await Generate(transport, null);
        var (changed, reported) = await Generate(transport, new(on, "Tags", "null!", Does.LeaveOut, Does.LeaveOut, Does.LeaveOut, Does.LeaveOut));

        await changed.Should().BeEqualTo(server);
        await reported.Should().BeEmpty();
    }

    private async Task<(string Server, string[] Reported)> Generate(Transport transport, Setting? setting)
    {
        var result = await Run(transport, setting);
        return (
            string.Join("\n", result.Results.Values.SelectMany(z => z.SyntaxTrees).OrderBy(z => z.FilePath, StringComparer.Ordinal)),
            [.. Reported(result).Select(z => z.ToString()).Distinct(StringComparer.Ordinal)]
        );
    }

    private async Task<Diagnostic[]> Diagnostics(Transport transport, Setting setting) => [.. Reported(await Run(transport, setting))];

    private static IEnumerable<Diagnostic> Reported(GeneratorTestResults result) =>
        result.Results.Values.SelectMany(z => z.Diagnostics).Concat(result.AnalyzerResults.Values.SelectMany(z => z.Diagnostics));

    private async Task<GeneratorTestResults> Run(Transport transport, Setting? setting)
    {
        var contracts = await CompileContracts("namespace Sample.Contracts { public sealed record Placeholder; }");
        var builder = transport switch
        {
            MinimalApi => Server(contracts),
            Controller => Controllers(contracts),
            CodeFirstGrpc => GrpcServer(contracts),
            ProtoFirstGrpc => ProtoGrpcServer(contracts).AddSources(Proto),
            GraphQL => GraphQLServer(contracts),
            _ => throw new ArgumentOutOfRangeException(nameof(transport)),
        };
        return await builder.AddSources(Source(transport, setting)).Build().GenerateAsync(TestContext.CancellationToken);
    }

    private static string Source(Transport transport, Setting? setting)
    {
        string On(On on) => setting?.On == on ? $"({setting.Name} = {( transport is MinimalApi or Controller ? setting.HttpValue : setting.Value )})" : "";
        var host = transport switch
        {
            MinimalApi => "public static partial class RocketsEndpoints;",
            Controller => "public partial class RocketsController;",
            CodeFirstGrpc => "public partial class RocketsService;",
            ProtoFirstGrpc => "public partial class RocketsService : Sample.Protos.Rockets.RocketsBase;",
            GraphQL => "public partial class RocketMutations;",
            _ => throw new ArgumentOutOfRangeException(nameof(transport)),
        };
        return $$"""
            #nullable enable
            using Keryx;
            using Rocket.Surgery.LaunchPad.Api;
            using System.Runtime.Serialization;

            namespace Sample.Server
            {
                [DataContract] public sealed record RocketModel([property: DataMember(Order = 1)] System.Guid Id, [property: DataMember(Order = 2)] string Name);

                public static class EditRocket
                {
                    /// <summary>Edits a rocket.</summary>
                    [ApiOperation{{On(Request)}}]
                    [DataContract] public sealed record Request([property: DataMember(Order = 1)] System.Guid Id, [property: DataMember(Order = 2)] string? Name) : IRequest<RocketModel>;
                }

                [DataContract] public sealed record EditRocketInput([property: DataMember(Order = 1)] System.Guid Id, [property: DataMember(Order = 2)] string? Name)
                {
                    public EditRocket.Request Create() => new(Id, Name);
                }

                [OperationHost{{On(Host)}}]
                [Operation<EditRocket.Request>{{On(Operation)}}]
                {{host}}
            }
            """;
    }

    // What Grpc.Tools writes for a service with two rpcs, and ZeroAlloc.Mapping for the mappings.
    private const string Proto = """
        #nullable enable
        using ZeroAlloc.Mapping;

        namespace Sample.Protos
        {
            public sealed partial class EditRocketRequest { public string Id { get; set; } = ""; public string Name { get; set; } = ""; }
            public sealed partial class RocketReply { public string Id { get; set; } = ""; }

            public static partial class Rockets
            {
                [global::Grpc.Core.BindServiceMethod(typeof(Rockets), "BindService")]
                public abstract partial class RocketsBase
                {
                    public virtual global::System.Threading.Tasks.Task<RocketReply> EditRocket(EditRocketRequest request, global::Grpc.Core.ServerCallContext context) => throw new global::System.NotSupportedException();
                    public virtual global::System.Threading.Tasks.Task<RocketReply> RenameRocket(EditRocketRequest request, global::Grpc.Core.ServerCallContext context) => throw new global::System.NotSupportedException();
                }

                public static global::Grpc.Core.ServerServiceDefinition BindService(RocketsBase serviceImpl) => global::Grpc.Core.ServerServiceDefinition.CreateBuilder().Build();
            }
        }

        namespace Sample.Server
        {
            [Map<Sample.Protos.EditRocketRequest, EditRocket.Request>]
            [Map<RocketModel, Sample.Protos.RocketReply>]
            public static partial class RequestMappings;

            public static partial class RequestMappings
            {
                public static Sample.Protos.RocketReply Map(RocketModel src) => new() { Id = src.Id.ToString() };
                public static EditRocket.Request Map(Sample.Protos.EditRocketRequest src) => new(System.Guid.Parse(src.Id), src.Name);
            }

            [Map<Sample.Protos.EditRocketRequest, EditRocketInput>]
            public static partial class InputMappings;

            public static partial class InputMappings
            {
                public static EditRocketInput Map(Sample.Protos.EditRocketRequest src) => new(System.Guid.Parse(src.Id), src.Name);
            }
        }
        """;
}
