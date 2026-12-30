namespace Generators.Hosts.Tests;

/// <summary>
///     A generated server has no compiler warning for a request and a response an application may well have: one with something nullable inside
///     its type, and one with an obsolete part. The application couldn't do anything about it.
/// </summary>
public class ServerWarningTests() : GeneratorTest()
{
    private static readonly HostCase[] Hosts = [HostCase.MinimalApi, HostCase.Controller, HostCase.GrpcService, HostCase.GraphQLMutation];

    // What the operation sends, and the types it needs.
    private static readonly (string Name, string Request, string Types)[] Requests =
    [
        ("list of nullable strings", "IRequest<List<string?>>", ""),
        ("list of nullable numbers", "IRequest<List<int?>>", ""),
        ("dictionary of nullables", "IRequest<Dictionary<string, Model?>?>", ""),
        ("nested nullables", "IRequest<Dictionary<string, List<Model?>>>", ""),
        ("array of nullables", "IRequest<Model?[]>", ""),
        ("nullable", "IRequest<Model?>", ""),
        ("nullable number", "IRequest<int?>", ""),
        ("generic of nullable", "IRequest<Page<string?>>", ""),
        ("stream", "IStreamRequest<Model>", ""),
        ("stream of nullables", "IStreamRequest<Model?>", ""),
        ("stream of nullable numbers", "IStreamRequest<int?>", ""),
        ("stream of nullable strings", "IStreamRequest<string?>", ""),
        ("stream of lists of nullables", "IStreamRequest<List<string?>>", ""),
        ("union", "IRequest<Result>", "public union Result(List<string?>, NotFound);"),
        ("nullable union", "IRequest<Result?>", "public union Result(List<string?>, NotFound);"),
        ("stream of unions", "IStreamRequest<Result>", "public union Result(List<string?>, NotFound);"),
        ("stream of generic unions", "IStreamRequest<Result<string?>>", "public union Result<T>(List<T>, NotFound);"),
        ("obsolete response", "IRequest<Old>", """[Obsolete("Use Model.")] [DataContract] public sealed record Old([property: DataMember(Order = 1)] string Name);"""),
        ("list of an obsolete type", "IRequest<List<Old>>", """[Obsolete] [DataContract] public sealed record Old([property: DataMember(Order = 1)] string Name);"""),
        ("stream of an obsolete type", "IStreamRequest<Old>", """[Obsolete] [DataContract] public sealed record Old([property: DataMember(Order = 1)] string Name);"""),
        ("obsolete member of the response", "IRequest<Tagged>", """[DataContract] public sealed record Tagged([property: DataMember(Order = 1), ETag, Obsolete("Use Version.")] string Tag);"""),
        ("obsolete union", "IRequest<Result>", "[Obsolete] public union Result(Model, NotFound);"),
        ("stream of obsolete unions", "IStreamRequest<Result>", "[Obsolete] public union Result(Model, NotFound);"),
        ("obsolete error case", "IRequest<Result>", "[Obsolete] [DataContract] public sealed record NameConflict([property: DataMember(Order = 1)] string Reason);\n#pragma warning disable CS0612\npublic union Result(Model, NameConflict);"),
    ];

    // The parameters of the request.
    private static readonly (string Name, string Parameters)[] Members =
    [
        ("obsolete member", """[property: DataMember(Order = 1), Obsolete("Use Name.")] string Text"""),
        ("obsolete optional member", """[property: DataMember(Order = 1), Obsolete] int? Number"""),
        ("member of an obsolete type", """[property: DataMember(Order = 1)] OldKind Kind"""),
    ];

    /// <summary>Each request on each transport; a GraphQL mutation doesn't answer a stream.</summary>
    public static IEnumerable<(HostCase, string)> Cases() =>
        from host in Hosts
        from name in Requests.Where(z => host != HostCase.GraphQLMutation || !z.Request.StartsWith("IStreamRequest", StringComparison.Ordinal)).Select(z => z.Name).Concat(Members.Select(z => z.Name))
        select (host, name);

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Should_Compile_Without_A_Warning(HostCase host, string name)
    {
        var (_, request, types) = Requests.FirstOrDefault(z => z.Name == name);
        var parameters = Members.FirstOrDefault(z => z.Name == name).Parameters ?? "[property: DataMember(Order = 1)] string Text";
        var contracts = await CompileContracts(
            Mediator.Keryx,
            $$"""
              #nullable enable
              using System;
              using System.Collections.Generic;
              using System.Runtime.Serialization;
              using Keryx;
              using Rocket.Surgery.LaunchPad.Api;

              namespace Sample.Contracts;

              [DataContract] public sealed record Model([property: DataMember(Order = 1)] string Name);
              [DataContract] public sealed record Page<T>([property: DataMember(Order = 1)] T Item);
              public record NotFound;
              [Obsolete] public enum OldKind { One, Two }
              {{types}}
              #pragma warning disable CS0612, CS0618
              [DataContract] public sealed record Find({{parameters}}) : {{request ?? "IRequest<Model>"}};
              """,
            typeof(System.Runtime.Serialization.DataContractAttribute).Assembly
        );
        var (builder, declaration) = host switch
        {
            HostCase.MinimalApi => (Server(Mediator.Keryx, contracts), "public static partial class FindEndpoints;"),
            HostCase.Controller => (Controllers(Mediator.Keryx, contracts), "public partial class FindController;"),
            HostCase.GrpcService => (GrpcServer(Mediator.Keryx, contracts), "public partial class FindGrpcService;"),
            HostCase.GraphQLMutation => (GraphQLServer(Mediator.Keryx, contracts), "public partial class FindMutations;"),
            _ => throw new ArgumentOutOfRangeException(nameof(host), host, null),
        };

        var result = await builder
                          .AddSources($"using Rocket.Surgery.LaunchPad.Api;\nusing Sample.Contracts;\n[Operation<Find>(Route = \"\", Verb = \"{( host == HostCase.GraphQLMutation ? "POST" : "GET" )}\")]\n{declaration}")
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await result.Results.Values.SelectMany(r => r.Diagnostics).Where(d => d.Id is not "LPAD1005").Select(d => d.ToString()).Should().BeEmpty();
        await result.Results.Values.SelectMany(r => r.SyntaxTrees).Should().NotBeEmpty();
    }
}
