using System.Runtime.Serialization;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Rocket.Surgery.Extensions.Testing.SourceGenerators;
using Rocket.Surgery.LaunchPad.Analyzers.Hosts;
using Rocket.Surgery.LaunchPad.Analyzers.Members;
using Rocket.Surgery.LaunchPad.Foundation;

namespace Generators.Hosts.Tests;

/// <summary>
///     The members of a request the server fills, <c>[ApiIgnore]</c> and <c>[ApiService]</c>, on every transport: whatever the shape of the request,
///     the server compiles without a warning and sets each of them after what the caller sent was read.
/// </summary>
public class ServerFillingTests() : GeneratorTest()
{
    private static readonly HostCase[] Hosts = [HostCase.MinimalApi, HostCase.Controller, HostCase.GrpcService, HostCase.GraphQLMutation];

    // The request, what else the contracts have, and the settings of the operation.
    private static readonly (string Name, string Request, string Types, string Settings)[] Shapes =
    [
        ("parameters", "public sealed record Send([property: DataMember(Order = 1)] string Name, [property: DataMember(Order = 2), ApiIgnore] string Role, [property: DataMember(Order = 3), ApiIgnore] int Bags = 1, [property: DataMember(Order = 4)] string? Note = null) : IRequest<Model>;", "", ""),
        ("optional parameters", "public sealed record Send([property: DataMember(Order = 1), ApiIgnore] int Bags = 1, [property: DataMember(Order = 2)] string Name = \"\") : IRequest<Model>;", "", ""),
        ("service", "public sealed record Send([property: DataMember(Order = 1)] string Name, [property: ApiService] TimeProvider Clock) : IRequest<Model>;", "", ""),
        ("optional service", "public sealed class Send : IRequest<Model> { [DataMember(Order = 1)] public string Name { get; set; } = \"\"; [ApiService] public TimeProvider? Clock { get; set; } }", "", ""),
        ("required members", "public sealed record Send : IRequest<Model> { [DataMember(Order = 1)] public required string Name { get; init; } [DataMember(Order = 2), ApiIgnore] public string Role { get; init; } = \"crew\"; [ApiService] public required TimeProvider Clock { get; init; } }", "", ""),
        ("constructor of required members", "[method: System.Diagnostics.CodeAnalysis.SetsRequiredMembers] public sealed record Send([property: DataMember(Order = 1)] string Name) : IRequest<Model> { [DataMember(Order = 2), ApiIgnore] public required string Role { get; init; } = \"crew\"; }", "", ""),
        ("service of an initializer", "public sealed record Send([property: DataMember(Order = 1)] string Name, [property: ApiService] TimeProvider Clock) : IRequest<Model> { [DataMember(Order = 2), ApiIgnore] public DateTimeOffset Role { get; init; } = Clock.GetUtcNow(); }", "", ""),
        ("nullable service of a parameter", "public sealed class Send(string name, TimeProvider clock) : IRequest<Model> { [DataMember(Order = 1)] public string Name { get; set; } = name; [ApiService] public TimeProvider? Clock { get; set; } = clock; [DataMember(Order = 2), ApiIgnore] public string? Role { get; set; } }", "", ""),
        ("service with nullable arguments", "public sealed record Send([property: DataMember(Order = 1)] string Name) : IRequest<Model> { [ApiService] public System.Collections.Generic.IReadOnlyDictionary<string, object?> Clock { get; init; } = null!; }", "", ""),
        ("experimental member", "public sealed record Send([property: DataMember(Order = 1)] string Name) : IRequest<Model> { [DataMember(Order = 2), ApiIgnore, System.Diagnostics.CodeAnalysis.Experimental(\"ACME1\")] public string? Role { get; init; } }", "", ""),
        ("experimental types", "public sealed record Send([property: DataMember(Order = 1)] string Name, [property: DataMember(Order = 2), ApiIgnore] Fuel[]? Role) : IRequest<Model> { [ApiService] public IPad Clock { get; init; } = null!; }", "[System.Diagnostics.CodeAnalysis.Experimental(\"ACME1\")] public enum Fuel { Methane } [System.Diagnostics.CodeAnalysis.Experimental(\"ACME2\")] public interface IPad;", ""),
        ("constructors that take the same members", "public sealed class Send : IRequest<Model> { public Send() { } public Send(System.Collections.Generic.IReadOnlyList<string> names) { } public Send(ICloneable names) { } [DataMember(Order = 1)] public string[] Names { get; set; } = []; [DataMember(Order = 2), ApiIgnore] public string? Role { get; set; } }", "", ""),
        ("obsolete type of a constructor's parameter", "public sealed class Send : IRequest<Model> { public Send() { } public Send(string? name) { } public Send(IOld? name) { } [DataMember(Order = 1)] public Fresh? Name { get; set; } [DataMember(Order = 2), ApiIgnore] public string? Role { get; set; } }", "[Obsolete(\"old\")] public interface IOld; [DataContract] public sealed class Fresh : IOld;", ""),
        ("constructor of any number", "public sealed class Send : IRequest<Model> { public Send(object name, object? role) { } public Send(params string?[] all) => Role = \"wrong\"; [DataMember(Order = 1)] public string? Name { get; set; } [DataMember(Order = 2)] public string? Tag { get; set; } [DataMember(Order = 3), ApiIgnore] public string? Role { get; set; } }", "", ""),
        ("override without a setter", "public sealed class Send : Base, IRequest<Model> { [DataMember(Order = 1)] public string Name { get; set; } = \"\"; public override string? Role { get => base.Role; } }", "public abstract class Base { [ApiIgnore] public virtual string? Role { get; set; } }", ""),
        ("obsolete member", "public sealed record Send([property: DataMember(Order = 1)] string Name, [property: DataMember(Order = 2), ApiIgnore, Obsolete] string? Role) : IRequest<Model>;", "", ""),
        ("struct", "public record struct Send([property: DataMember(Order = 1)] string Name, [property: DataMember(Order = 2), ApiIgnore] string? Role) : IRequest<Model>;", "", ""),
        ("keyword", "public sealed record Send([property: DataMember(Order = 1)] string @class, [property: DataMember(Order = 2), ApiIgnore] int @event = 1, [property: DataMember(Order = 3)] int @int = 2) : IRequest<Model>;", "", ""),
        ("another constructor", "public sealed record Send([property: DataMember(Order = 1)] string Name, [property: DataMember(Order = 2), ApiIgnore] string? Role) : IRequest<Model> { public Send(string name, int[]? role) : this(name, \"\") { } }", "", ""),
        ("nullability", "public sealed record Send : IRequest<Model> { [DataMember(Order = 1), System.Diagnostics.CodeAnalysis.MaybeNull] public required string Name { get; init; } [DataMember(Order = 2), ApiIgnore, System.Diagnostics.CodeAnalysis.DisallowNull] public string? Role { get; init; } }", "", ""),
        (
            "input",
            "public sealed record Send([property: DataMember(Order = 1)] string Name, [property: ApiService] TimeProvider Clock, [property: ApiIgnore] string? Role = null) : IRequest<Model>;",
            "[DataContract] public sealed class SendInput { [DataMember(Order = 1)] public string Name { get; set; } = \"\"; [ApiService] public TimeProvider Clock { get; set; } = null!; [DataMember(Order = 2), ApiIgnore] public string? Role { get; set; } public Send Create() => new(Name, Clock, Role); }",
            ", Input = typeof(SendInput)"
        ),
    ];

    public static IEnumerable<HostCase> AllHosts() => Hosts;

    public static IEnumerable<(HostCase, string)> Cases() => from host in Hosts from shape in Shapes select (host, shape.Name);

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Should_Fill_The_Members(HostCase host, string name)
    {
        var (_, request, types, settings) = Shapes.Single(z => z.Name == name);

        var result = await Generate(host, request, types, settings);

        await result.Results.Values.SelectMany(r => r.Diagnostics).Select(d => d.ToString()).Should().BeEmpty();
        var server = string.Join('\n', result.Results.Values.SelectMany(r => r.SyntaxTrees).Select(tree => tree.ToString()));
        foreach (var member in (string[])["Role", "Clock", "Bags", "@event"])
        {
            if (!request.Contains($" {member}", StringComparison.Ordinal)) continue;
            await Regex.IsMatch(server, $@"__request(\.{member} = | = __request with\s*\{{[^}}]*{member} = )").Should().BeTrue().Because(member);
        }
    }

    // A server says so on every transport, and serves nothing in its place.
    [Test]
    [MethodDataSource(nameof(Reports))]
    public async Task Should_Report_A_Member_That_Can_Not_Be_Filled(HostCase host, string request, string id)
    {
        var result = await Generate(host, request, "[DataContract] public sealed record Seat([property: DataMember(Order = 1), ApiIgnore] int Bags);", "");

        await result.Results.Values.SelectMany(r => r.Diagnostics).Select(d => d.Id).Should().BeEquivalentTo(id.Length == 0 ? [] : new[] { id });
    }

    public static IEnumerable<(HostCase, string, string)> Reports() =>
        from host in Hosts
        from report in ((string, string)[])
        [
            ("public sealed class Send : IRequest<Model> { [DataMember(Order = 1)] public string Name { get; set; } = \"\"; [DataMember(Order = 2), ApiIgnore] public string? Role { get; init; } }", "LPAD1006"),
            // Of a type in another assembly nobody sees whether it has a private setter, but for one that is computed.
            ("public sealed record Send : IRequest<Model> { [DataMember(Order = 1)] public string Name { get; init; } = \"\"; [DataMember(Order = 2), ApiIgnore] public string? Role { get; private set; } }", "LPAD1006"),
            ("public sealed record Send : IRequest<Model> { private string? _role; [DataMember(Order = 1)] public string Name { get; init; } = \"\"; [DataMember(Order = 2), ApiIgnore] public string? Role { get => _role; private set => _role = value; } }", "LPAD1006"),
            ("public sealed record Send : IRequest<Model> { [DataMember(Order = 1)] public string Name { get; init; } = \"\"; [ApiIgnore] public string Upper => Name.ToUpperInvariant(); }", ""),
            ("public sealed record Send([property: DataMember(Order = 1)] Seat Seat) : IRequest<Model>;", "LPAD1062"),
            // Nobody can use it, so the server can't either.
            ("public sealed record Send([property: DataMember(Order = 1)] string Name) : IRequest<Model> { [DataMember(Order = 2), ApiIgnore, Obsolete(\"No longer read.\", true)] public string? Role { get; init; } }", "LPAD1006"),
            // Whoever makes the request has to say what it is.
            ("public sealed record Send([property: DataMember(Order = 1)] string Name) : IRequest<Model> { [DataMember(Order = 2), ApiIgnore] public required string Role { get; init; } = \"crew\"; }", "LPAD1064"),
        ]
        select (host, report.Item1, report.Item2);

    // The header is not read for a member that isn't the caller's, and it says nothing about the operation.
    [Test]
    [Arguments(HostCase.MinimalApi)]
    [Arguments(HostCase.Controller)]
    public async Task Should_Read_No_Entity_Tag_For_A_Member_Of_The_Server(HostCase host)
    {
        var result = await Generate(host, "public sealed record Send(string Name) : IRequest<Model> { [IfMatch, ApiIgnore] public string ETag { get; init; } = \"none\"; }", "", "");

        await result.Results.Values.SelectMany(r => r.Diagnostics).Select(d => d.ToString()).Should().BeEmpty();
        var server = string.Join('\n', result.Results.Values.SelectMany(r => r.SyntaxTrees).Select(tree => tree.ToString()));
        await server.Should().NotContain("428");
        await server.Should().NotContain("If-Match\"");
    }

    [Test]
    [Arguments(HostCase.MinimalApi)]
    [Arguments(HostCase.Controller)]
    public async Task Should_Name_An_Experimental_Service_Without_A_Body(HostCase host)
    {
        var (builder, declaration) = Host(host, await CompileContracts(Contracts("[System.Diagnostics.CodeAnalysis.Experimental(\"ACME2\")] public interface IPad;", "public sealed record Send(string Name, [property: ApiService] IPad Pad) : IRequest<Model>;"), typeof(DataContractAttribute).Assembly));
        var result = await builder
                          .AddSources($"using Rocket.Surgery.LaunchPad.Api;\nusing Sample.Contracts;\n[Operation<Send>(Route = \"\", Verb = \"GET\")]\n{declaration}")
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await result.Results.Values.SelectMany(r => r.Diagnostics).Select(d => d.ToString()).Should().BeEmpty();
    }

    // Without a body the server makes the request, and leaves a default to the constructor that sets it.
    [Test]
    [Arguments(HostCase.MinimalApi)]
    [Arguments(HostCase.Controller)]
    public async Task Should_Leave_A_Required_Member_To_A_Constructor_That_Sets_It(HostCase host)
    {
        var (builder, declaration) = Host(host, await CompileContracts(Contracts("", "[method: System.Diagnostics.CodeAnalysis.SetsRequiredMembers] public sealed record Send(string Name) : IRequest<Model> { [ApiIgnore] public required string Role { get; init; } = \"crew\"; }"), typeof(DataContractAttribute).Assembly));
        var result = await builder
                          .AddSources($"using Rocket.Surgery.LaunchPad.Api;\nusing Sample.Contracts;\n[Operation<Send>(Route = \"\", Verb = \"GET\")]\n{declaration}")
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await result.Results.Values.SelectMany(r => r.Diagnostics).Select(d => d.ToString()).Should().BeEmpty();
        await string.Join('\n', result.Results.Values.SelectMany(r => r.SyntaxTrees).Select(tree => tree.ToString())).Should().NotContain("Role = ");
    }

    // The request is in the project of its server, whose generator reads the members another one writes as well.
    [Test]
    [Arguments(HostCase.MinimalApi, "POST")]
    [Arguments(HostCase.MinimalApi, "GET")]
    [Arguments(HostCase.Controller, "POST")]
    [Arguments(HostCase.Controller, "GET")]
    [Arguments(HostCase.GrpcService, "POST")]
    [Arguments(HostCase.GraphQLMutation, "POST")]
    public async Task Should_Fill_The_Members_Another_Generator_Writes(HostCase host, string verb)
    {
        var contracts = await CompileContracts(Contracts("", ""), typeof(DataContractAttribute).Assembly);
        var (builder, declaration) = Host(host, contracts);
        var result = await builder
                          .WithGenerator<InheritFromGenerator>()
                          .AddReferences(typeof(InheritFromAttribute).Assembly)
                          .AddSources(
                               $$"""
                                 #nullable enable
                                 using System.Runtime.Serialization;
                                 using Rocket.Surgery.LaunchPad.Api;
                                 using Rocket.Surgery.LaunchPad.Foundation;
                                 using Sample.Contracts;
                                 public class Source { [ApiService] public System.TimeProvider Clock { get; set; } = null!; [DataMember(Order = 2), ApiIgnore] public string? Role { get; set; } }
                                 [DataContract, InheritFrom(typeof(Source))] public sealed partial class Send : Keryx.IRequest<Model> { [DataMember(Order = 1)] public string Name { get; set; } = ""; }
                                 [Operation<Send>(Route = "", Verb = "{{verb}}")]
                                 {{declaration}}
                                 """
                           )
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await result.Results.Values.SelectMany(r => r.Diagnostics).Select(d => d.ToString()).Should().BeEmpty();
        var server = string.Join('\n', result.Results.Values.SelectMany(r => r.SyntaxTrees).Select(tree => tree.ToString()));
        // Over GET the server makes the request, without anything of the caller's for the member.
        await server.Should().Contain(verb == "GET" ? "Clock = @clock" : "__request.Clock = ");
        if (verb == "POST") await server.Should().Contain("__request.Role = __requestDefaults.Role");
    }

    // A serializer uses what isn't public as well, which a host in another project can't see.
    [Test]
    [Arguments("[ApiIgnore] public string? Role { get => _role; private set => _role = value; } private string? _role;", "LPAD1065")]
    [Arguments("[ApiIgnore] public string? Role { get => _role; internal init => _role = value; } private string? _role;", "LPAD1065")]
    [Arguments("[ApiIgnore] public string? Role { get => field; private set; }", "LPAD1065")]
    [Arguments("[System.Text.Json.Serialization.JsonConstructor] internal Send(string? role) => _role = role; [ApiIgnore] public string? Role => _role; private string? _role;", "LPAD1065")]
    [Arguments("[System.Text.Json.Serialization.JsonInclude] internal Seat? Seat { get; init; }", "LPAD1065")]
    [Arguments("[System.Text.Json.Serialization.JsonInclude] internal System.Collections.Generic.List<Seat>? Seats = [];", "LPAD1065")]
    [Arguments("public Row[] Rows { get => _rows; private set => _rows = value; } private Row[] _rows = [];", "LPAD1065")]
    // The host sees that there is an accessor.
    [Arguments("[ApiIgnore] public string? Role { get; private set; }", "")]
    [Arguments("[ApiIgnore] public string? Role { get => _role; set => _role = value; } private string? _role;", "")]
    [Arguments("[ApiIgnore] public string? Role => _role; private string? _role = null; internal Send(string? role) => _role = role;", "LPAD1065")]
    [Arguments("[ApiIgnore] public string? Role => _role; private string? _role = null; internal Send(string? value) => _role = value;", "")]
    [Arguments("public string? Role { get => _role; private set => _role = value; } private string? _role;", "")]
    [Arguments("internal Seat? Seat { get; init; }", "")]
    public async Task Should_Report_What_A_Host_In_Another_Project_Does_Not_See(string member, string expected)
    {
        var contracts = await CompileContracts("namespace Sample.Contracts { public sealed record Placeholder; }");
        var result = await Server(contracts)
                          .WithAnalyzer<FilledMemberAnalyzer>()
                          .AddSources($"#nullable enable\nusing Rocket.Surgery.LaunchPad.Api;\npublic sealed class Seat {{ [ApiIgnore] public int Bags {{ get; set; }} }}\npublic struct Row {{ public Seat Seat {{ get; set; }} }}\npublic sealed class Send {{ {member} }}")
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await string.Join(' ', result.AnalyzerResults.Values.SelectMany(r => r.Diagnostics).Select(d => d.Id)).Should().BeEqualTo(expected);
    }

    // The whole request counts, what its base class and the arguments of a generic one have included.
    [Test]
    [Arguments("a member of a generic base", "public abstract class Envelope<T> { [JsonInclude] internal T? Body { get; set; } } public sealed class Send : Envelope<Seat>, IRequest<int>;", "LPAD1065")]
    [Arguments("a setter of a generic base", "public abstract class Envelope<T> { private T[] _body = []; public T[] Body { get => _body; private set => _body = value; } } public sealed class Send : Envelope<Seat>, IRequest<int>;", "LPAD1065")]
    [Arguments("a generic base of a type inside", "public abstract class Envelope<T> { [JsonInclude] internal T? Body { get; set; } } public sealed class Line : Envelope<Seat>;", "LPAD1065")]
    [Arguments("a generic base of another project", "public sealed class Send : Sample.Contracts.Sealed<Seat>, IRequest<int>;", "LPAD1065")]
    [Arguments("its response", "public sealed class Send : Sample.Contracts.Sealed<Seat>, IRequest<Seat>;", "")]
    [Arguments("itself", "public sealed class Send : Sample.Contracts.Sealed<Send>, IRequest<int> { [ApiIgnore] public string? Role { get; set; } }", "")]
    [Arguments("a constructor of a derived type", "public abstract class Base { private protected string _cabin = \"economy\"; [ApiIgnore] public string Cabin => _cabin; } public sealed class Send : Base, IRequest<int> { public Send() { } private Send(string cabin) => _cabin = cabin; }", "LPAD1065")]
    [Arguments("a constructor that sets what has one", "public sealed class Send : IRequest<int> { private readonly Seat[] _seats = []; public Send() { } private Send(Seat[] seats) => _seats = seats; public Seat[] Seats => _seats; }", "LPAD1065")]
    [Arguments("a copy", "public class Source<T> { [JsonInclude] internal T? Body { get; set; } } [InheritFrom(typeof(Source<Seat>))] public sealed partial class Send : IRequest<int>;", "LPAD1065")]
    [Arguments("a service", "public sealed class Send : IRequest<int> { [Microsoft.AspNetCore.Mvc.FromServices, JsonInclude] internal Seat? Body { get; set; } }", "LPAD1065")]
    [Arguments("named by the type", "[ProtoBuf.ProtoPartialMember(5, \"Body\")] public sealed class Send : IRequest<int> { internal Seat? Body { get; set; } }", "LPAD1065")]
    [Arguments("every field", "[ProtoBuf.ProtoContract(ImplicitFields = ProtoBuf.ImplicitFields.AllFields)] public sealed class Send : IRequest<int> { private Seat? _body = null; public bool HasBody => _body is { }; }", "LPAD1065")]
    // Once, where it is declared.
    [Arguments("a base class", "public abstract class Base { private string _cabin = \"economy\"; [ApiIgnore] public string Cabin { get => _cabin; private set => _cabin = value; } } public sealed class Send : Base, IRequest<int>;", "LPAD1065")]
    // The request inside is no part of another one.
    [Arguments("a view model", "public sealed record Send(string Name) : IRequest<int> { [ApiIgnore] public string? Role { get; init; } } public sealed class Booking { private Send _request = new(\"\"); public Send Request { get => _request; private set => _request = value; } }", "")]
    [Arguments("a list", "public sealed record Send(string Name) : IRequest<int> { [ApiIgnore] public string? Role { get; init; } } public sealed class Outbox { private System.Collections.Generic.List<Send>? _items; public System.Collections.Generic.List<Send> Items { get => _items ??= []; private set => _items = value; } }", "")]
    [Arguments("what is saved", "public sealed record Send(string Name) : IRequest<int> { [ApiIgnore] public string? Role { get; init; } } public sealed class Saga { [JsonInclude] internal Send? Pending { get; set; } }", "")]
    [Arguments("the type of an input", "public sealed record Send(string Name) : IRequest<int> { [ApiIgnore] public string? Role { get; init; } } public sealed class SendInput { public string Name { get; set; } = \"\"; [ApiIgnore] public string? Role { get; set; } public Send Create() => new(Name); } public sealed class SendInputType : Sample.Contracts.Sealed<SendInput>;", "")]
    [Arguments("a list of inputs", "public sealed record Send(string Name) : IRequest<int> { [ApiIgnore] public string? Role { get; init; } } public sealed class SendInput { public string Name { get; set; } = \"\"; [ApiIgnore] public string? Role { get; set; } public Send Create() => new(Name); } public sealed class Drafts { private SendInput[] _inputs = []; public SendInput[] Inputs { get => _inputs; private set => _inputs = value; } }", "")]
    [Arguments("a list of the framework", "public sealed class Seats : System.Collections.Generic.List<Seat>;", "")]
    [Arguments("a part of its response", "public sealed class Send : Sample.Contracts.Sealed<Seat>, IRequest<System.Collections.Generic.List<Seat>>;", "")]
    [Arguments("its response in an array", "public sealed class Send : Sample.Contracts.Sealed<Seat>, IRequest<Seat[]>;", "")]
    [Arguments("a request for anything", "public sealed class Send<T> : Sample.Contracts.Sealed<Seat>, IRequest<T>;", "LPAD1065")]
    // What makes something else is no input, so what it has isn't left out.
    [Arguments("a factory", "public sealed class Factory { [ApiIgnore] public string? Role { get; set; } public string Create() => \"\"; public int Create(int number) => number; } public sealed class Drafts { private Factory[] _items = []; public Factory[] Items { get => _items; private set => _items = value; } }", "LPAD1065")]
    [Arguments("an input that makes its request", "public sealed record Send(string Name) : IRequest<int>; public sealed class SendInput { [ApiIgnore] public string? Role { get; set; } public Send Create() => new(\"\"); } public sealed class Drafts { private SendInput[] _items = []; public SendInput[] Items { get => _items; private set => _items = value; } }", "")]
    [Arguments("conditions", "public sealed class Send : IRequest<int> { [ApiIgnore, JsonIgnore(Condition = JsonIgnoreCondition.Never)] public System.Collections.Generic.List<string> Tags => []; [ApiIgnore, JsonIgnore(Condition = JsonIgnoreCondition.Always)] public System.Collections.Generic.List<string> Names => []; [ApiIgnore, JsonIgnore] public System.Collections.Generic.List<string> Sites => []; }", "")]
    [Arguments("a condition of the application", "[System.AttributeUsage(System.AttributeTargets.Property)] public sealed class JsonIgnoreAttribute : System.Attribute { public int[] Condition { get; set; } = []; public string? Name { get; set; } } public sealed class Send : IRequest<int> { [ApiIgnore, JsonIgnore(Name = \"a\", Condition = new[] { 2 })] public System.Collections.Generic.List<string> Tags => []; }", "")]
    [Arguments("made once", "public sealed class Send(string name) : IRequest<int> { public string Name { get; } = name; [ApiIgnore] public string Slug => field ??= Name.ToLowerInvariant(); }", "")]
    // What is behind a request that is inside another one.
    [Arguments("a batch", "public sealed record Book(string Name) : IRequest<int> { [ApiIgnore] public string? Role { get; init; } } public sealed class Item { private Book[] _books = []; public Book[] Books { get => _books; private set => _books = value; } } public sealed class Send : IRequest<int> { public Item[] Items { get; set; } = []; }", "LPAD1065")]
    [Arguments("a base with another request", "public sealed record Book(string Name) : IRequest<int> { [ApiIgnore] public string? Role { get; init; } } public sealed class Send : Sample.Contracts.Sealed<Book[]>, IRequest<int>;", "LPAD1065")]
    [Arguments("a base with the request itself", "public sealed class Send : Sample.Contracts.Sealed<Send>, IRequest<int> { [ApiIgnore] public string? Role { get; set; } }", "")]
    [Arguments("a base of what is inside", "public sealed class Row : Sample.Contracts.Sealed<Seat>; public sealed class Send : IRequest<int> { public Row? Row { get; set; } }", "LPAD1065")]
    [Arguments("a base in a generic type", "public sealed class Send : Sample.Contracts.Outer<Seat>.Sealed, IRequest<int>;", "LPAD1065")]
    [Arguments("three levels", "public abstract class Base { private string _cabin = \"economy\"; [ApiIgnore] public string Cabin { get => _cabin; private set => _cabin = value; } } public abstract class Middle : Base; public sealed class Send : Middle, IRequest<int>;", "LPAD1065")]
    [Arguments("a class between", "public abstract class Middle : Sample.Contracts.Sealed<Seat>; public sealed class Send : Middle, IRequest<int>;", "LPAD1065")]
    [Arguments("attributes of the application", "[System.AttributeUsage(System.AttributeTargets.Class)] public sealed class ProtoPartialMemberAttribute(params string[] names) : System.Attribute { public string[] Names => names; } [System.AttributeUsage(System.AttributeTargets.Class)] public sealed class ProtoContractAttribute : System.Attribute { public int[] ImplicitFields { get; set; } = []; } [ProtoPartialMember(\"a\", \"b\"), ProtoContract(ImplicitFields = new[] { 2 })] public sealed class Send : IRequest<int> { internal Seat? Body = null; }", "")]
    // The host sees it.
    [Arguments("a protected setter", "public class Send : IRequest<int> { private string? _role; [ApiIgnore] public string? Role { get => _role; protected set => _role = value; } }", "")]
    public async Task Should_Report_What_A_Host_Does_Not_See_In_A_Request(string name, string types, string expected)
    {
        var contracts = await CompileContracts("#nullable enable\nnamespace Sample.Contracts { public abstract class Sealed<T> { internal T? Body { get; set; } } public static class Outer<T> { public abstract class Sealed { internal T? Body { get; set; } } } }");
        var result = await Server(contracts)
                          .WithGenerator<InheritFromGenerator>()
                          .WithAnalyzer<FilledMemberAnalyzer>()
                          .AddReferences(typeof(ProtoBuf.ProtoContractAttribute).Assembly, typeof(InheritFromAttribute).Assembly)
                          .AddSources($"#nullable enable\nusing System.Text.Json.Serialization;\nusing Keryx;\nusing Rocket.Surgery.LaunchPad.Foundation;\nusing Rocket.Surgery.LaunchPad.Api;\npublic sealed class Seat {{ [ApiIgnore] public int Bags {{ get; set; }} }}\n{types}")
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await string.Join(' ', result.AnalyzerResults.Values.SelectMany(r => r.Diagnostics).Select(d => d.Id)).Should().BeEqualTo(expected).Because(name);
    }

    // Another constructor would take the values as well.
    [Test]
    [Arguments("params string?[] all", true)]
    [Arguments("string? name, string? tag, int bags = 0", true)]
    [Arguments("string? name", false)]
    public async Task Should_Call_The_Constructor_It_Read(string parameters, bool expected)
    {
        var result = await Generate(HostCase.MinimalApi, $"public sealed class Send : IRequest<Model> {{ public Send(object? name, object? tag) {{ }} public Send({parameters}) {{ }} public string? Name {{ get; set; }} public string? Tag {{ get; set; }} [ApiIgnore] public string? Role {{ get; set; }} }}", "", "");

        var server = string.Join('\n', result.Results.Values.SelectMany(r => r.SyntaxTrees).Select(t => t.ToString())).Replace(" ", "", StringComparison.Ordinal);
        await server.Should().Contain(expected ? "Send((object?)__request.Name!,(object?)__request.Tag!)" : "Send(__request.Name!,__request.Tag!)");
    }

    // What the arguments of a type around it are is in a type as well.
    [Test]
    [MethodDataSource(nameof(AllHosts))]
    public async Task Should_Report_A_Member_In_A_Type_Of_A_Generic_One(HostCase host)
    {
        var result = await Generate(host, "public sealed class Send : IRequest<Model> { [DataMember(Order = 1)] public Paged<Seat>.Window? Window { get; set; } }", "public static class Paged<T> { [DataContract] public sealed class Window { [DataMember(Order = 1)] public T[] Items { get; set; } = []; } } [DataContract] public sealed class Seat { [DataMember(Order = 1), ApiIgnore] public int Bags { get; set; } = 1; }", "");

        await string.Join(' ', result.Results.Values.SelectMany(r => r.Diagnostics).Select(d => d.Id)).Should().BeEqualTo("LPAD1062");
    }

    // Where it is declared, as a host in another project doesn't see it.
    [Test]
    [Arguments("[ApiIgnore] internal string? Role { get; set; }", "LPAD1063")]
    [Arguments("[ApiService] private string? Role { get; set; }", "LPAD1063")]
    [Arguments("[ApiIgnore] public string? Role { set { } }", "LPAD1063")]
    [Arguments("[ApiIgnore] public string? Role { private get; set; }", "LPAD1063")]
    [Arguments("[ApiIgnore] public string? Role { get; set; }", "")]
    [Arguments("internal string? Role { get; set; }", "")]
    public async Task Should_Report_A_Member_That_Is_Not_Public(string member, string expected)
    {
        var contracts = await CompileContracts("namespace Sample.Contracts { public sealed record Placeholder; }");
        var result = await Server(contracts)
                          .WithAnalyzer<FilledMemberAnalyzer>()
                          .AddSources($"#nullable enable\nusing Rocket.Surgery.LaunchPad.Api;\npublic sealed class Send {{ {member} }}")
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await string.Join(' ', result.AnalyzerResults.Values.SelectMany(r => r.Diagnostics).Select(d => d.Id)).Should().BeEqualTo(expected);
    }

    private async Task<GeneratorTestResults> Generate(HostCase host, string request, string types, string settings)
    {
        var (builder, declaration) = Host(host, await CompileContracts(Contracts(types, "[DataContract] " + request), typeof(DataContractAttribute).Assembly));
        return await builder
                    .AddSources($"using Rocket.Surgery.LaunchPad.Api;\nusing Sample.Contracts;\n[Operation<Send>(Route = \"\", Verb = \"POST\"{settings})]\n{declaration}")
                    .Build()
                    .GenerateAsync(TestContext.CancellationToken);
    }

    private static string Contracts(string types, string request) =>
        $$"""
          #nullable enable
          #pragma warning disable ACME1, ACME2, CS0618
          using System;
          using System.Runtime.Serialization;
          using Keryx;
          using Rocket.Surgery.LaunchPad.Api;

          namespace Sample.Contracts;

          [DataContract] public sealed record Model([property: DataMember(Order = 1)] string Name);
          {{types}}
          {{request}}
          """;

    private (TestProjectBuilder Builder, string Declaration) Host(HostCase host, MetadataReference contracts) => host switch
    {
        HostCase.MinimalApi => (Server(contracts), "public static partial class SendEndpoints;"),
        HostCase.Controller => (Controllers(contracts), "public partial class SendController;"),
        HostCase.GrpcService => (GrpcServer(contracts), "public partial class SendGrpcService;"),
        HostCase.GraphQLMutation => (GraphQLServer(contracts), "public partial class SendMutations;"),
        _ => throw new ArgumentOutOfRangeException(nameof(host), host, null),
    };
}
