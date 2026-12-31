using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;

namespace Generators.Hosts.Tests.Readers;

/// <summary>Which members of a request the server fills after it was read, and how the request they have their default from is made.</summary>
public class FillingReaderTests : ReaderTest
{
    private static OperationContext Request(string request, string types = "") =>
        Operation(HostKind.GrpcService, $"{types} {request} [Operation<Send>] public partial class SendGrpcService;");

    private static string Describe(RequestFilling? filling) => filling is null
        ? "nothing"
        : $"{string.Join(' ', filling.Members.Select(m => $"{m.Name}{( m.Service is { } service ? $"={service}{( m.IsNullable ? "?" : "" )}" : "" )}"))}"
        + $" ({string.Join(", ", filling.Arguments.Select(a => a.Member ?? a.Default))})"
        + $" {{{string.Join(", ", filling.Required.Select(m => m.IsRead ? m.Name : m.Name + ": default"))}}}"
        + ( filling.SupportsWith ? " with" : "" );

    [Test]
    // A request without such members is sent as it was read.
    [Arguments("public sealed record Send(string Name) : IRequest<RocketModel>;", "nothing")]
    [Arguments("public sealed record Send(string Name, [property: ApiIgnore] bool IsCrew) : IRequest<RocketModel>;", "IsCrew (Name, default(bool)!) {} with")]
    [Arguments("public sealed record Send(string Name, [property: ApiIgnore] bool IsCrew = true) : IRequest<RocketModel>;", "IsCrew (Name, (bool)(true)) {} with")]
    [Arguments("public sealed record Send(string Name) : IRequest<RocketModel> { [ApiIgnore] public int Bags { get; init; } = 1; }", "Bags (Name) {} with")]
    [Arguments("public sealed class Send : IRequest<RocketModel> { public string? Name { get; set; } [ApiIgnore] public int Bags { get; set; } = 1; }", "Bags () {}")]
    [Arguments("public record struct Send(string Name) : IRequest<RocketModel> { [ApiIgnore] public int Bags { get; init; } }", "Bags (Name) {} with")]
    [Arguments("public sealed record Send : IRequest<RocketModel> { public required string Name { get; init; } [ApiIgnore] public required int Bags { get; init; } }", "Bags () {Name, Bags: default} with")]
    [Arguments("public sealed class Send : IRequest<RocketModel> { public required string Name; [ApiIgnore] public int Bags { get; set; } }", "Bags () {Name}")]
    [Arguments("[method: System.Diagnostics.CodeAnalysis.SetsRequiredMembers] public sealed record Send(string Site) : IRequest<RocketModel> { public required string Name { get; init; } = \"\"; [ApiIgnore] public int Bags { get; init; } }", "Bags (Site) {} with")]
    // A nullable member of a parameter that isn't.
    [Arguments("public sealed class Send(string name) : IRequest<RocketModel> { public string? Name { get; } = name; [ApiIgnore] public int Bags { get; set; } }", "Bags (Name) {}")]
    [Arguments("public sealed record Send(string Name) : IRequest<RocketModel> { [ApiService] public System.TimeProvider Clock { get; init; } = null!; }", "Clock=global::System.TimeProvider (Name) {} with")]
    [Arguments("public sealed record Send(string Name) : IRequest<RocketModel> { [ApiService] public System.TimeProvider? Clock { get; init; } }", "Clock=global::System.TimeProvider? (Name) {} with")]
    // Nobody can set these, so they are what the type makes them.
    [Arguments("public sealed record Send(string Name) : IRequest<RocketModel> { [ApiIgnore] public string Text => Name; }", "nothing")]
    [Arguments("public sealed record Send(string Name) : IRequest<RocketModel> { [ApiIgnore] public System.Uri Place => new(Name); }", "nothing")]
    [Arguments("public sealed record Send(string Name) : IRequest<RocketModel> { [ApiIgnore] internal string? Role { get; set; } }", "nothing")]
    // The change of a member another generator writes in a base class isn't tracked.
    [Arguments("public class Origin { [ApiIgnore] public int Bags { get; set; } } [InheritFrom(typeof(Origin))] public partial class SourceBase; public class Source : SourceBase { public string? Name { get; set; } } public sealed partial class Send : IRequest<RocketModel>, IPropertyTracking<Source>;", "nothing")]
    // The longest constructor that takes what the members hold.
    [Arguments("public sealed class Send : IRequest<RocketModel> { public Send() { } public Send(System.Collections.Generic.List<string> tags) => Tags = tags; public System.Collections.Generic.IReadOnlyList<string> Tags { get; set; } = []; [ApiIgnore] public int Bags { get; set; } }", "Bags () {}")]
    // A change that is tracked by a member of the type's own.
    [Arguments("public class Source { [ApiIgnore] public int Bags { get; set; } } public sealed record Send : IRequest<RocketModel>, IPropertyTracking<Source> { [ApiIgnore] public Assigned<int> Bags { get; set; } = null!; }", "Bags () {} with")]
    public async Task Should_Say_What_The_Server_Fills(string request, string expected)
    {
        var operation = Operation(HostKind.GrpcService, $"{request} [Operation<Send>] public partial class SendGrpcService;", "CS0535");

        await FillingReader.TryRead(operation, operation.Request, true, out var filling).Should().BeTrue();
        await Describe(filling).Should().BeEqualTo(expected);
        await Reported(operation).Should().BeEmpty();
    }

    [Test]
    [Arguments("public abstract class Base { [ApiIgnore] public int Bags { get; set; } }", "public sealed class Send : Base, IRequest<RocketModel>;")]
    [Arguments("public abstract class Base { [ApiIgnore] public virtual int Bags { get; set; } }", "public sealed class Send : Base, IRequest<RocketModel> { public override int Bags { get; set; } }")]
    [Arguments("public class Source { [ApiIgnore] public int Bags { get; set; } }", "[InheritFrom(typeof(Source))] public sealed partial class Send : IRequest<RocketModel>;")]
    [Arguments("public class Source { [ApiIgnore] public int Bags { get; set; } }", "public sealed partial class Send : IRequest<RocketModel>, IPropertyTracking<Source>;")]
    [Arguments("public class Source { [ApiService] public int Bags { get; set; } }", "public sealed partial class Send : IRequest<RocketModel>, IPropertyTracking<Source>;")]
    // Of a base class.
    [Arguments("public class Source { [ApiIgnore] public int Bags { get; set; } } [InheritFrom(typeof(Source))] public partial class Base;", "public sealed class Send : Base, IRequest<RocketModel>;")]
    [Arguments("public class Source { [ApiIgnore] public int Bags { get; set; } } public partial class Base : IPropertyTracking<Source>;", "public sealed class Send : Base, IRequest<RocketModel>;")]
    public async Task Should_Find_A_Member_Of_Another_Type(string types, string request)
    {
        var operation = Operation(HostKind.GrpcService, $"{types} {request} [Operation<Send>] public partial class SendGrpcService;", "CS0535");

        await FillingReader.TryRead(operation, operation.Request, true, out var filling).Should().BeTrue();
        await Describe(filling).Should().BeEqualTo("Bags () {}");
    }

    // A member the request declares itself is what it says there.
    [Test]
    public async Task Should_Leave_A_Member_The_Request_Declares_Itself()
    {
        var source = Library("Source", "public class Source { [ApiIgnore] public int Bags { get; set; } }");
        var operation = Operation(Host(HostKind.GrpcService, "[InheritFrom(typeof(Source))] public partial class Send : IRequest<string> { public int Bags { get; set; } } [Operation<Send>] public partial class SendGrpcService;", [source]));

        await FillingReader.TryRead(operation, operation.Request, true, out var filling).Should().BeTrue();
        await filling.Should().BeNull();
    }

    // Without a body the server makes the request, and lacks only the services of members it doesn't see.
    [Test]
    [Arguments("public sealed partial class Send : IRequest<RocketModel> { [ApiService] public System.TimeProvider Clock { get; init; } = null!; [ApiIgnore] public int Bags { get; init; } }", "nothing")]
    [Arguments("public class Source { [ApiService] public System.TimeProvider Clock { get; set; } = null!; [ApiIgnore] public int Bags { get; set; } } [InheritFrom(typeof(Source))] public sealed partial class Send : IRequest<RocketModel>;", "Clock=global::System.TimeProvider () {}")]
    public async Task Should_Fill_The_Services_Of_A_Request_The_Server_Makes(string request, string expected)
    {
        var operation = Request(request);

        await FillingReader.TryRead(operation, operation.Request, false, out var filling).Should().BeTrue();
        await Describe(filling).Should().BeEqualTo(expected);
    }

    [Test]
    [Arguments("string value = \"a\\\"b\"", "(string)(\"a\\\"b\")")]
    [Arguments("string? value = null", "default(string)!")]
    [Arguments("char value = '\\n'", "(char)('\\n')")]
    [Arguments("System.DayOfWeek value = System.DayOfWeek.Friday", "(global::System.DayOfWeek)(5)")]
    [Arguments("long? value = -1", "(long?)(-1)")]
    [Arguments("decimal value = 0.1m", "(decimal)(0.1M)")]
    [Arguments("double value = double.NaN", "(double)(double.NaN)")]
    [Arguments("float value = 0.5f", "(float)(0.5F)")]
    [Arguments("System.Guid value = default", "default(global::System.Guid)!")]
    public async Task Should_Write_The_Default_Of_A_Parameter(string parameter, string expected)
    {
        var operation = Request($"public sealed record Send({parameter}) : IRequest<RocketModel>;");

        await ParameterDefault.Of(operation.Request.InstanceConstructors.First(c => c.DeclaredAccessibility == Accessibility.Public).Parameters[0]).Should().BeEqualTo(expected);
    }

    [Test]
    // A class is assigned, which an init accessor doesn't take.
    [Arguments("public sealed class Send : IRequest<RocketModel> { [ApiIgnore] public int Bags { get; init; } }")]
    [Arguments("public sealed class Send(int bags) : IRequest<RocketModel> { [ApiIgnore] public int Bags { get; } = bags; }")]
    [Arguments("public sealed record Send : IRequest<RocketModel> { [ApiIgnore] public int Bags { get; private set; } }")]
    // A serializer adds to what a member holds.
    [Arguments("public sealed record Send : IRequest<RocketModel> { [ApiIgnore] public System.Collections.Generic.List<int> Bags { get; } = []; }")]
    [Arguments("public sealed record Send : IRequest<RocketModel> { [ApiService] public System.TimeProvider Clock { get; } = null!; }")]
    // protobuf-net writes the field behind a property.
    [Arguments("public sealed record Send(string Name) : IRequest<RocketModel> { [ApiIgnore] public int Bags { get; } = 1; }")]
    // A serializer sets these, and the server can't.
    [Arguments("public sealed record Send : IRequest<RocketModel> { [ApiIgnore, System.Text.Json.Serialization.JsonInclude] internal string? Role { get; set; } }")]
    [Arguments("public sealed record Send : IRequest<RocketModel> { private string? _role; [ApiIgnore] public string? Role { set => _role = value; } public override string ToString() => _role ?? \"\"; }")]
    [Arguments("public sealed record Send : IRequest<RocketModel> { [ApiIgnore] public string? Role { private get; set; } }")]
    [Arguments("public class Base { [ApiIgnore] public string? Role { get; set; } } public sealed class Send : Base, IRequest<RocketModel> { public new string? Role { get; set; } }")]
    // The type can't be made, so nothing says what the member is without the caller.
    [Arguments("public abstract record Send : IRequest<RocketModel> { [ApiIgnore] public int Bags { get; init; } }")]
    [Arguments("public sealed record Send : IRequest<RocketModel> { private Send() { } [ApiIgnore] public int Bags { get; init; } }")]
    [Arguments("public sealed class Send(ref int count) : IRequest<RocketModel> { public int Count { get; } = count; [ApiIgnore] public int Bags { get; set; } }")]
    [Arguments("public sealed class Send(string name) : IRequest<RocketModel> { public int Name { get; } = name.Length; [ApiIgnore] public int Bags { get; set; } }")]
    public async Task Should_Report_A_Member_The_Server_Can_Not_Set(string request)
    {
        var operation = Request(request);

        await FillingReader.TryRead(operation, operation.Request, true, out var filling).Should().BeFalse();
        await filling.Should().BeNull();
        await Reported(operation).Should().BeEqualTo("LPAD1006");
    }

    [Test]
    [Arguments("public Seat? Seat { get; init; }", "")]
    [Arguments("public System.Collections.Generic.List<Seat> Seats { get; init; } = [];", "")]
    [Arguments("public System.Collections.Generic.Dictionary<string, Seat[]> Seats { get; init; } = [];", "")]
    [Arguments("public Row? Row { get; init; }", "public sealed record Row(Seat? Seat, Row? Next);")]
    [Arguments("public Row? Row { get; init; }", "public sealed class Row { public Seat? Seat; }")]
    [Arguments("public Row? Row { get; init; }", "public sealed record Row : Seat;")]
    [Arguments("public Row? Row { get; init; }", "[System.Text.Json.Serialization.JsonDerivedType(typeof(Window))] public record Row; public sealed record Window : Row { [ApiIgnore] public int Bags { get; init; } }")]
    [Arguments("public Row? Row { get; init; }", "public closed record Row; public sealed record Window : Row { [ApiIgnore] public int Bags { get; init; } }")]
    [Arguments("public Row? Row { get; init; }", "public union Row(Seat, NotFound);")]
    [Arguments("public Row? Row { get; init; }", "public sealed class Row : System.Collections.Generic.List<Seat>;")]
    [Arguments("public Row? Row { get; init; }", "public interface Row : System.Collections.Generic.IDictionary<string, Seat>;")]
    [Arguments("public Row? Row { get; init; }", "public sealed class Row { [System.Text.Json.Serialization.JsonInclude] internal Seat? Seat { get; set; } }")]
    [Arguments("public Row<int>? Row { get; init; }", "public sealed class Row<T> { public Row<Row<T>>? Next { get; set; } public Seat? Seat { get; set; } }")]
    [Arguments("public Row<Row<Seat>>? Row { get; init; }", "public sealed class Row<T> { public T? Value { get; set; } }")]
    [Arguments("public Row? Row { get; init; }", "public sealed record Row { [ApiService] public System.TimeProvider Clock { get; init; } = null!; }")]
    public async Task Should_Report_A_Member_Inside_The_Request(string member, string types)
    {
        var operation = Request($"public sealed record Send : IRequest<RocketModel> {{ {member} }}", $"public record Seat {{ [ApiIgnore] public int Bags {{ get; init; }} }} {types}");

        await FillingReader.HasOnlyOwnMembers(operation, operation.Request).Should().BeFalse();
        await Reported(operation).Should().BeEqualTo("LPAD1062");
    }

    [Test]
    // Its own members are filled, one that is filled carries nothing, and what the request answers isn't sent.
    [Arguments("[ApiIgnore] public int Bags { get; init; }")]
    [Arguments("[ApiIgnore] public Seat? Seat { get; init; }")]
    [Arguments("[ApiService] public Seat Seat { get; init; } = null!;")]
    [Arguments("public Send? Next { get; init; }", "LPAD1062")]
    [Arguments("public string Text => new Seat().ToString();")]
    [Arguments("public Row<int>? Row { get; init; }")]
    public async Task Should_Only_Look_At_What_Is_Sent(string member, string expected = "")
    {
        var operation = Request($"public sealed record Send : IRequest<RocketModel> {{ {member} [ApiIgnore] public bool IsCrew {{ get; init; }} }}", "public record Seat { [ApiIgnore] public int Bags { get; init; } } public sealed class Row<T> { public Row<Row<T>>? Next { get; set; } }");

        await FillingReader.HasOnlyOwnMembers(operation, operation.Request).Should().BeEqualTo(expected.Length == 0);
        await Reported(operation).Should().BeEqualTo(expected);
    }

    // What is sent in the place of the request has the members that are filled, and may add some that aren't.
    [Test]
    [Arguments("", "")]
    [Arguments("[ApiIgnore] public int Bags { get; init; }", "LPAD1062")]
    public async Task Should_Look_At_What_Derives_From_The_Request(string member, string expected)
    {
        var operation = Request($"[System.Text.Json.Serialization.JsonDerivedType(typeof(Special))] public record Send : IRequest<RocketModel> {{ [ApiIgnore] public bool IsCrew {{ get; init; }} }} public sealed record Special : Send {{ {member} }}");

        await FillingReader.HasOnlyOwnMembers(operation, operation.Request).Should().BeEqualTo(expected.Length == 0);
        await Reported(operation).Should().BeEqualTo(expected);
    }
}
