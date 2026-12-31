using System.Runtime.Serialization;
using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Members;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.HotChocolate;

namespace Generators.Hosts.Tests;

/// <summary>
///     Requests in the project of their server, whose members other generators of LaunchPad write: the server treats each as if it was written by
///     hand.
/// </summary>
public class WrittenMemberTests() : GeneratorTest()
{
    private const string Seat = "[DataContract] public sealed record Seat { [DataMember(Order = 1)] public string? Row { get; init; } [DataMember(Order = 2), ApiIgnore] public int Bags { get; init; } }";

    [Test]
    // An input makes its request of members that have the types of the request's.
    [Arguments(
        HostCase.GraphQLMutation,
        "public sealed record Change(System.Guid Id) : IRequest<Model> { public Seat? Seat { get; init; } } public sealed partial record Send(System.Guid Id) : IRequest<Model>, IPropertyTracking<Change>; public partial record SendInput : IOptionalTracking<Send> { public System.Guid Id { get; init; } }",
        "(Input = typeof(SendInput))",
        "LPAD1062"
    )]
    // Its requests are inside of another one, where nothing fills them.
    [Arguments(
        HostCase.GraphQLMutation,
        "public sealed record Change(System.Guid Id) { [ApiIgnore] public int Bags { get; init; } } public sealed partial record Patch(System.Guid Id) : IPropertyTracking<Change>; public partial record PatchInput : IOptionalTracking<Patch> { public System.Guid Id { get; init; } } public sealed record SendInput(PatchInput Patch) { public Send Create() => new(Patch.Create()); } public sealed record Send(Patch Patch) : IRequest<Model>;",
        "(Input = typeof(SendInput))",
        "LPAD1062"
    )]
    // A view model has a property for each of its type's.
    [Arguments(HostCase.Controller, "public sealed record Plan(string Name, Seat Seat); [Mutable<Plan>] public partial class PlanEdit; public sealed record Send(PlanEdit Plan) : IRequest<Model>;", "(Verb = \"POST\")", "LPAD1062")]
    [Arguments(HostCase.Controller, "public sealed record Plan(string Name, [property: ApiIgnore] int Bags); [Mutable(typeof(Plan))] public partial class PlanEdit; public sealed record Send(PlanEdit Plan) : IRequest<Model>;", "(Verb = \"POST\")", "LPAD1062")]
    public async Task Should_Report_What_The_Server_Does_Not_Fill(HostCase host, string types, string settings, string expected)
    {
        var (reported, _) = await Generate(host, Seat + types, settings);

        await reported.Should().BeEqualTo(expected);
    }

    [Test]
    [Arguments(HostCase.MinimalApi)]
    [Arguments(HostCase.Controller)]
    [Arguments(HostCase.GrpcService)]
    [Arguments(HostCase.GraphQLMutation)]
    public async Task Should_Fill_A_Copy_That_Hides_A_Member_Of_The_Base_Class(HostCase host)
    {
        var (reported, server) = await Generate(
            host,
            "public class Base { public string? Role { get; set; } } public class Source { [DataMember(Order = 2), ApiIgnore] public string? Role { get; set; } } [DataContract, InheritFrom(typeof(Source))] public sealed partial class Send : Base, IRequest<Model> { [DataMember(Order = 1)] public string Name { get; set; } = \"\"; }",
            "(Route = \"\", Verb = \"POST\")"
        );

        await reported.Should().BeEmpty();
        await server.Should().Contain("__request.Role = __requestDefaults.Role");
    }

    // The attribute of a member goes for one that overrides it, and so for a copy of that.
    [Test]
    [Arguments("[DataContract, Mutable<Plan>] public partial class Send : IRequest<Model>;", "Role")]
    [Arguments("[DataContract, Mutable<Plan>] public partial class Send : IRequest<Model>;", "Clock")]
    [Arguments("[DataContract, InheritFrom(typeof(Plan))] public partial class Send : Other, IRequest<Model>;", "Role")]
    [Arguments("[DataContract, InheritFrom(typeof(Plan))] public partial class Send : Other, IRequest<Model>;", "Clock")]
    [Arguments("[DataContract, InheritFrom(typeof(Plan))] public partial class Send : IRequest<Model>;", "Role")]
    [Arguments("[DataContract, InheritFrom(typeof(Seats.Plan))] public partial class Send : Other, IRequest<Model>;", "Role")]
    [Arguments("[DataContract, Mutable(typeof(Seats.Plan))] public partial class Send : IRequest<Model>;", "Role")]
    public async Task Should_Fill_A_Copy_Of_An_Override(string request, string member)
    {
        const string Types = "public class Base { [ApiIgnore] public virtual string? Role { get; set; } } public class Plan : Base { public string? Name { get; set; } public override string? Role { get; set; } [Microsoft.AspNetCore.Mvc.FromServices] public System.TimeProvider Clock { get; set; } = null!; }";
        var (reported, server) = await Generate(HostCase.Controller, "public class Other { public int Number { get; set; } } " + Types + request, "(Route = \"\", Verb = \"POST\")", LibraryTypes);

        await reported.Should().BeEmpty();
        await server.Should().Contain($"__request.{member} = ");
    }

    private const string LibraryTypes = "namespace Seats { public class Base { [Rocket.Surgery.LaunchPad.Api.ApiIgnore] public virtual string? Role { get; set; } } public class Plan : Base { public string? Name { get; set; } public override string? Role { get; set; } } }";

    // The compiler's warning is the application's, where it uses the member itself.
    [Test]
    [Arguments(HostCase.MinimalApi)]
    [Arguments(HostCase.Controller)]
    [Arguments(HostCase.GrpcService)]
    [Arguments(HostCase.GraphQLMutation)]
    public async Task Should_Fill_An_Obsolete_Copy_Without_A_Warning(HostCase host)
    {
        var (reported, server) = await Generate(
            host,
            "public class Source { [DataMember(Order = 2), ApiIgnore, System.Obsolete] public string? Role { get; set; } } [DataContract, InheritFrom(typeof(Source))] public sealed partial class Send : IRequest<Model> { [DataMember(Order = 1)] public string Name { get; set; } = \"\"; }",
            "(Route = \"\", Verb = \"POST\")"
        );

        await reported.Should().BeEmpty();
        await server.Should().Contain("__request.Role = __requestDefaults.Role");
    }

    // Without a body the server makes the request, of every member it has.
    [Test]
    [Arguments(HostCase.MinimalApi)]
    [Arguments(HostCase.Controller)]
    public async Task Should_Make_A_Request_Of_The_Copies(HostCase host)
    {
        var (reported, server) = await Generate(
            host,
            "public class Source { [ApiService] public required System.TimeProvider Clock { get; set; } public required string Name { get; set; } [ApiIgnore] public int Bags { get; set; } = 1; } [InheritFrom(typeof(Source))] public sealed partial class Send : IRequest<Model>;",
            "(Route = \"\", Verb = \"GET\")"
        );

        await reported.Should().BeEmpty();
        await server.Should().Contain("Clock = @clock");
        await server.Should().Contain("Name = @name");
        await server.Should().NotContain("Bags = ");
    }

    private async Task<(string Reported, string Server)> Generate(HostCase host, string types, string settings, string library = "namespace Sample.Contracts { public sealed record Placeholder; }")
    {
        var contracts = await CompileContracts("#nullable enable\n" + library, typeof(DataContractAttribute).Assembly);
        var (builder, declaration) = host switch
        {
            HostCase.MinimalApi => (Server(contracts), "public static partial class SendEndpoints;"),
            HostCase.Controller => (Controllers(contracts), "public partial class SendController;"),
            HostCase.GrpcService => (GrpcServer(contracts), "public partial class SendGrpcService;"),
            HostCase.GraphQLMutation => (GraphQLServer(contracts), "public partial class SendMutations;"),
            _ => throw new ArgumentOutOfRangeException(nameof(host), host, null),
        };
        var result = await builder
                          .WithGenerator<InheritFromGenerator>()
                          .WithGenerator<MutableGenerator>()
                          .WithGenerator<PropertyTrackingGenerator>()
                          .WithGenerator<GraphqlOptionalPropertyTrackingGenerator>()
                          .AddReferences(typeof(InheritFromAttribute).Assembly, typeof(IOptionalTracking<>).Assembly)
                          .AddSources(
                               $$"""
                                 #nullable enable
                                 using System.Runtime.Serialization;
                                 using Keryx;
                                 using Rocket.Surgery.LaunchPad.Api;
                                 using Rocket.Surgery.LaunchPad.Foundation;
                                 using Rocket.Surgery.LaunchPad.HotChocolate;
                                 [DataContract] public sealed record Model([property: DataMember(Order = 1)] string Name);
                                 {{types}}
                                 [Operation<Send>{{settings}}]
                                 {{declaration}}
                                 """
                           )
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);
        return (
            string.Join(' ', result.Results.Values.SelectMany(r => r.Diagnostics).Select(d => d.Id)),
            string.Join('\n', result.Results.Where(r => r.Key.Namespace != typeof(MutableGenerator).Namespace).SelectMany(r => r.Value.SyntaxTrees).Select(tree => tree.ToString()))
        );
    }
}
