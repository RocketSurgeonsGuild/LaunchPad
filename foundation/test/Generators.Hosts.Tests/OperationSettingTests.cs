using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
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

    // Where a server leaves a setting out: gRPC and GraphQL have no route, verb, tags, status code, API version or OpenAPI document. A gRPC contract
    // has no summary. A code-first contract names its methods after the requests.
    private static readonly Setting[] Settings =
    [
        new(Operation, "Route", "\"{id}/name\"", Does.Use, Does.LeaveOut, Does.LeaveOut, Does.LeaveOut),
        // A GET is a query, which a mutation host can't have.
        new(Operation, "Verb", "\"GET\"", Does.Use, Does.LeaveOut, Does.LeaveOut, Does.Report),
        // The proto-first service has a second rpc of this name.
        new(Operation, "Name", "\"RenameRocket\"", Does.Use, Does.LeaveOut, Does.Use, Does.Use),
        new(Operation, "Summary", "\"Another summary\"", Does.Use, Does.LeaveOut, Does.LeaveOut, Does.Use),
        new(Operation, "Description", "\"Another description\"", Does.Use, Does.LeaveOut, Does.LeaveOut, Does.Use),
        new(Operation, "Tags", "new[] { \"tag\" }", Does.Use, Does.LeaveOut, Does.LeaveOut, Does.LeaveOut),
        // Who may call an operation is never left out: a transport enforces it or reports it.
        new(Operation, "Policy", "new[] { \"policy\" }", Does.Use, Does.Use, Does.Use, Does.Use),
        new(Operation, "Roles", "new[] { \"role\" }", Does.Use, Does.Use, Does.Use, Does.Use),
        new(Operation, "AuthenticationSchemes", "new[] { \"scheme\" }", Does.Use, Does.Use, Does.Use, Does.Report),
        new(Operation, "AllowAnonymous", "true", Does.Use, Does.Use, Does.Use, Does.Use),
        new(Operation, "Version", "\"2.0\"", Does.Use, Does.LeaveOut, Does.LeaveOut, Does.LeaveOut),
        new(Operation, "Audience", "ApiAudience.Public", Does.Use, Does.LeaveOut, Does.LeaveOut, Does.LeaveOut),
        new(Operation, "Input", "typeof(EditRocketInput)", Does.Use, Does.Use, Does.Use, Does.Use),
        // The .proto names a proto-first service.
        new(Host, "Group", "\"ships\"", Does.Use, Does.Use, Does.Report, Does.LeaveOut),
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
        var result = await builder.AddSources(Source(transport, setting)).Build().GenerateAsync(TestContext.CancellationToken);
        return (
            string.Join("\n", result.Results.Values.SelectMany(z => z.SyntaxTrees).OrderBy(z => z.FilePath, StringComparer.Ordinal)),
            [
                .. result.Results.Values.SelectMany(z => z.Diagnostics)
                         .Concat(result.AnalyzerResults.Values.SelectMany(z => z.Diagnostics))
                         .Select(z => z.ToString())
                         .Distinct(StringComparer.Ordinal),
            ]
        );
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
