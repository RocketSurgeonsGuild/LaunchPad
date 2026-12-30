namespace Generators.Hosts.Tests;

/// <summary>
///     Optimistic concurrency over HTTP: a response's <c>[ETag]</c> member is sent as the <c>ETag</c> header, a request's <c>[IfMatch]</c>
///     member is read from the <c>If-Match</c> header, and a <c>PreconditionFailed</c> case answers 412.
/// </summary>
public class EntityTagGeneratorTests() : GeneratorTest()
{
    private const string Contracts = """
        #nullable enable
        using Keryx;
        using Rocket.Surgery.LaunchPad.Api;

        namespace Sample.Contracts
        {
            public sealed record RocketModel(System.Guid Id, string Name)
            {
                [ETag] public string? Version { get; init; }
            }

            public sealed record RocketNotFound(System.Guid Id);
            public sealed record PreconditionFailed;

            [System.Runtime.CompilerServices.Union]
            public readonly struct EditRocketResult : System.Runtime.CompilerServices.IUnion
            {
                public EditRocketResult(RocketModel value) => Value = value;
                public EditRocketResult(RocketNotFound value) => Value = value;
                public EditRocketResult(PreconditionFailed value) => Value = value;
                public object? Value { get; }
            }

            public static class GetRocket { public sealed record Request(System.Guid Id) : IRequest<RocketModel?>; }

            public static class CreateRocket { public sealed record Request(string Name) : IRequest<RocketModel>; }

            public static class EditRocket
            {
                public sealed record Request(System.Guid Id, string Name) : IRequest<EditRocketResult>
                {
                    [IfMatch] public string? IfMatch { get; init; }
                }
            }

            public static class DeleteRocket
            {
                public sealed record Request(System.Guid Id, [property: IfMatch] string IfMatch) : IRequest;
            }
        }
        """;

    [Test]
    [Arguments(HostCase.MinimalApi)]
    [Arguments(HostCase.Controller)]
    public async Task Should_Send_And_Read_Entity_Tags(HostCase host)
    {
        var contracts = await CompileContracts(Mediator.Keryx, Contracts);
        var builder = host == HostCase.Controller ? Controllers(Mediator.Keryx, contracts) : Server(Mediator.Keryx, contracts);
        var result = await builder.AddReferences(typeof(Microsoft.AspNetCore.OpenApi.OpenApiOperationTransformerContext).Assembly, typeof(Microsoft.OpenApi.OpenApiOperation).Assembly)
                                  .AddSources(
                                       $$"""
                                       using Rocket.Surgery.LaunchPad.Api;
                                       using Sample.Contracts;

                                       [Operation<GetRocket.Request>]
                                       [Operation<CreateRocket.Request>]
                                       [Operation<EditRocket.Request>]
                                       [Operation<DeleteRocket.Request>]
                                       {{( host == HostCase.Controller ? "public partial class RocketsController;" : "public static partial class RocketsEndpoints;" )}}
                                       """
                                   )
                                  .Build()
                                  .GenerateAsync(TestContext.CancellationToken);

        AssertCompiles(result);
        await Verify(result).UseParameters(host);
    }

    // A version a handler keeps (a counter, a timestamp, a row version, a value type of its own) is the entity tag member itself: the HTTP
    // servers bind If-Match as text and parse it with the invariant culture (a byte[] from base 64), and write the ETag the same way.
    private const string TypedContracts = """
        #nullable enable
        using Keryx;
        using Rocket.Surgery.LaunchPad.Api;

        namespace Sample.Contracts
        {
            // What a domain primitive from a referenced assembly looks like to the generators: parsable and formattable.
            public readonly record struct Revision(int Value) : System.ISpanParsable<Revision>, System.ISpanFormattable
            {
                public static Revision Parse(string s, System.IFormatProvider? provider) => new(int.Parse(s, provider));
                public static bool TryParse(string? s, System.IFormatProvider? provider, out Revision result)
                {
                    var parsed = int.TryParse(s, System.Globalization.NumberStyles.Integer, provider, out var value);
                    result = new(value);
                    return parsed;
                }

                public static Revision Parse(System.ReadOnlySpan<char> s, System.IFormatProvider? provider) => new(int.Parse(s, provider));
                public static bool TryParse(System.ReadOnlySpan<char> s, System.IFormatProvider? provider, out Revision result)
                {
                    var parsed = int.TryParse(s, System.Globalization.NumberStyles.Integer, provider, out var value);
                    result = new(value);
                    return parsed;
                }

                public string ToString(string? format, System.IFormatProvider? formatProvider) => Value.ToString(format, formatProvider);
                public bool TryFormat(System.Span<char> destination, out int charsWritten, System.ReadOnlySpan<char> format, System.IFormatProvider? provider) =>
                    Value.TryFormat(destination, out charsWritten, format, provider);
            }

            // The same as a class, as a sealed partial record domain primitive is.
            public sealed record Edition(long Value) : System.ISpanParsable<Edition>, System.ISpanFormattable
            {
                public static Edition Parse(string s, System.IFormatProvider? provider) => new(long.Parse(s, provider));
                public static bool TryParse(string? s, System.IFormatProvider? provider, out Edition result)
                {
                    var parsed = long.TryParse(s, System.Globalization.NumberStyles.Integer, provider, out var value);
                    result = new(value);
                    return parsed;
                }

                public static Edition Parse(System.ReadOnlySpan<char> s, System.IFormatProvider? provider) => new(long.Parse(s, provider));
                public static bool TryParse(System.ReadOnlySpan<char> s, System.IFormatProvider? provider, out Edition result)
                {
                    var parsed = long.TryParse(s, System.Globalization.NumberStyles.Integer, provider, out var value);
                    result = new(value);
                    return parsed;
                }

                public string ToString(string? format, System.IFormatProvider? formatProvider) => Value.ToString(format, formatProvider);
                public bool TryFormat(System.Span<char> destination, out int charsWritten, System.ReadOnlySpan<char> format, System.IFormatProvider? provider) =>
                    Value.TryFormat(destination, out charsWritten, format, provider);
            }

            public sealed record Counted(System.Guid Id, [property: ETag] int Version);
            public sealed record Stamped(System.Guid Id, [property: ETag] long Version);
            public sealed record Keyed(System.Guid Id, [property: ETag] System.Guid? Version);
            public sealed record Dated(System.Guid Id, [property: ETag] System.DateTimeOffset Version);
            public sealed record Rowed(System.Guid Id, [property: ETag] byte[]? Version);
            public sealed record Revised(System.Guid Id, [property: ETag] Revision Version);
            public sealed record Edited(System.Guid Id, [property: ETag] Edition? Version);

            public static class EditCounted { public sealed record Request(System.Guid Id, [property: IfMatch] int? Version) : IRequest<Counted>; }
            public static class EditStamped { public sealed record Request(System.Guid Id, [property: IfMatch] long Version) : IRequest<Stamped>; }
            public static class EditKeyed { public sealed record Request(System.Guid Id, [property: IfMatch] System.Guid? Version) : IRequest<Keyed>; }
            public static class EditDated { public sealed record Request(System.Guid Id, [property: IfMatch] System.DateTimeOffset? Version) : IRequest<Dated>; }
            public static class EditRowed { public sealed record Request(System.Guid Id, [property: IfMatch] byte[]? Version) : IRequest<Rowed>; }
            public static class EditRevised { public sealed record Request(System.Guid Id, [property: IfMatch] Revision? Version) : IRequest<Revised>; }
            public static class EditEdited { public sealed record Request(System.Guid Id, [property: IfMatch] Edition Version) : IRequest<Edited>; }
        }
        """;

    private const string TypedOperations = """
        [Operation<EditCounted.Request>(Route = "counted/{id}", Verb = "PUT")]
        [Operation<EditStamped.Request>(Route = "stamped/{id}", Verb = "PUT")]
        [Operation<EditKeyed.Request>(Route = "keyed/{id}", Verb = "PUT")]
        [Operation<EditDated.Request>(Route = "dated/{id}", Verb = "PUT")]
        [Operation<EditRowed.Request>(Route = "rowed/{id}", Verb = "PUT")]
        [Operation<EditRevised.Request>(Route = "revised/{id}", Verb = "PUT")]
        [Operation<EditEdited.Request>(Route = "edited/{id}", Verb = "PUT")]
        """;

    [Test]
    [Arguments(HostCase.MinimalApi)]
    [Arguments(HostCase.Controller)]
    public async Task Should_Send_And_Read_Typed_Entity_Tags(HostCase host)
    {
        var contracts = await CompileContracts(Mediator.Keryx, TypedContracts);
        var builder = host == HostCase.Controller ? Controllers(Mediator.Keryx, contracts) : Server(Mediator.Keryx, contracts);
        var result = await builder.AddReferences(typeof(Microsoft.AspNetCore.OpenApi.OpenApiOperationTransformerContext).Assembly, typeof(Microsoft.OpenApi.OpenApiOperation).Assembly)
                                  .AddSources(
                                       $$"""
                                       using Rocket.Surgery.LaunchPad.Api;
                                       using Sample.Contracts;

                                       {{TypedOperations}}
                                       {{( host == HostCase.Controller ? "public partial class RocketsController;" : "public static partial class RocketsEndpoints;" )}}
                                       """
                                   )
                                  .Build()
                                  .GenerateAsync(TestContext.CancellationToken);

        AssertCompiles(result);
        await Verify(result).UseParameters(host);
    }

    private const string ListedContracts = """

        namespace Sample.Contracts
        {
            using System.Collections.Generic;

            public static class ChangeCounted { public sealed record Request(System.Guid Id, [property: IfMatch] IReadOnlyList<int>? Versions) : IRequest<Counted>; }
            public static class ChangeStamped { public sealed record Request(System.Guid Id, [property: IfMatch] long[] Versions) : IRequest<Counted>; }
            public static class ChangeTexts { public sealed record Request(System.Guid Id, [property: IfMatch] IEnumerable<string>? Versions) : IRequest<Counted>; }
            public static class ChangeTextArray { public sealed record Request(System.Guid Id, [property: IfMatch] string[]? Versions) : IRequest<Counted>; }
            public static class ChangeRowed { public sealed record Request(System.Guid Id, [property: IfMatch] List<byte[]> Versions) : IRequest<Counted>; }
            public static class ChangeRowArray { public sealed record Request(System.Guid Id, [property: IfMatch] byte[][]? Versions) : IRequest<Counted>; }
            public static class ChangeKeyed { public sealed record Request(System.Guid Id, [property: IfMatch] ICollection<System.Guid> Versions) : IRequest<Counted>; }
            public static class ChangeDated { public sealed record Request(System.Guid Id, [property: IfMatch] IList<System.DateTimeOffset>? Versions) : IRequest<Counted>; }
            public static class ChangeEdited { public sealed record Request(System.Guid Id, [property: IfMatch] IReadOnlyCollection<Edition> Versions) : IRequest<Counted>; }
        }
        """;

    // An [IfMatch] member that is a list has every entity tag of the header, whichever kind of list it is.
    [Test]
    [Arguments(HostCase.MinimalApi)]
    [Arguments(HostCase.Controller)]
    public async Task Should_Read_A_List_Of_Entity_Tags(HostCase host)
    {
        var contracts = await CompileContracts(Mediator.Keryx, TypedContracts + ListedContracts);
        var builder = host == HostCase.Controller ? Controllers(Mediator.Keryx, contracts) : Server(Mediator.Keryx, contracts);
        var result = await builder.AddReferences(typeof(Microsoft.AspNetCore.OpenApi.OpenApiOperationTransformerContext).Assembly, typeof(Microsoft.OpenApi.OpenApiOperation).Assembly)
                                  .AddSources(
                                       $$"""
                                       using Rocket.Surgery.LaunchPad.Api;
                                       using Sample.Contracts;

                                       [Operation<ChangeCounted.Request>(Route = "counted/{id}", Verb = "PUT")]
                                       [Operation<ChangeStamped.Request>(Route = "stamped/{id}", Verb = "PUT")]
                                       [Operation<ChangeTexts.Request>(Route = "texts/{id}", Verb = "PUT")]
                                       [Operation<ChangeTextArray.Request>(Route = "textarray/{id}", Verb = "PUT")]
                                       [Operation<ChangeRowed.Request>(Route = "rowed/{id}", Verb = "PUT")]
                                       [Operation<ChangeRowArray.Request>(Route = "rowarray/{id}", Verb = "PUT")]
                                       [Operation<ChangeKeyed.Request>(Route = "keyed/{id}", Verb = "PUT")]
                                       [Operation<ChangeDated.Request>(Route = "dated/{id}", Verb = "PUT")]
                                       [Operation<ChangeEdited.Request>(Route = "edited/{id}", Verb = "DELETE")]
                                       {{( host == HostCase.Controller ? "public partial class RocketsController;" : "public static partial class RocketsEndpoints;" )}}
                                       """
                                   )
                                  .Build()
                                  .GenerateAsync(TestContext.CancellationToken);

        AssertCompiles(result);
        await Verify(result).UseParameters(host);
    }

    // A list has to be one the server can make, of a type an entity tag can have and that is never null. A response has one entity tag.
    [Test]
    [Arguments("[property: IfMatch] int?[] Versions", "[property: ETag] int Version", "Request.Versions")]
    [Arguments("[property: IfMatch] System.Collections.Generic.IReadOnlyList<object> Versions", "[property: ETag] int Version", "Request.Versions")]
    [Arguments("[property: IfMatch] System.Collections.Generic.IReadOnlyList<int[]> Versions", "[property: ETag] int Version", "Request.Versions")]
    [Arguments("[property: IfMatch] System.Collections.Generic.List<string?>? Versions", "[property: ETag] int Version", "Request.Versions")]
    [Arguments("[property: IfMatch] System.Collections.Generic.IReadOnlyList<byte> Versions", "[property: ETag] int Version", "Request.Versions")]
    [Arguments("[property: IfMatch] System.Collections.Generic.HashSet<int> Versions", "[property: ETag] int Version", "Request.Versions")]
    [Arguments("[property: IfMatch] int[] Versions", "[property: ETag] int[] Version", "RocketModel.Version")]
    public async Task Should_Report_A_List_That_Cannot_Be_Entity_Tags(string ifMatch, string etag, string member)
    {
        var contracts = await CompileContracts(
            Mediator.Keryx,
            $$"""
            #nullable enable
            using Keryx;
            using Rocket.Surgery.LaunchPad.Api;

            namespace Sample.Contracts
            {
                public sealed record RocketModel(System.Guid Id, {{etag}});
                public static class EditRocket { public sealed record Request(System.Guid Id, {{ifMatch}}) : IRequest<RocketModel>; }
            }
            """
        );
        var result = await Server(Mediator.Keryx, contracts)
                          .AddSources("using Rocket.Surgery.LaunchPad.Api; using Sample.Contracts; [Operation<EditRocket.Request>] public static partial class RocketsEndpoints;")
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        var reported = result.FinalDiagnostics.Where(d => d.Id == "LPAD1046").Select(d => d.GetMessage(System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        await reported.Should().HaveCount(1);
        await reported[0].Should().StartWith(member);
    }

    // gRPC and GraphQL read no header: a typed entity tag member is an ordinary member of its type there.
    [Test]
    [Arguments(HostCase.GrpcService)]
    [Arguments(HostCase.GraphQLMutation)]
    public async Task Should_Carry_Typed_Entity_Tags_As_Ordinary_Members(HostCase host)
    {
        var contracts = await CompileContracts(
            Mediator.Keryx,
            TypedContracts.Replace(
                "public static class EditCounted ",
                "public static class EditListed { public sealed record Request(System.Guid Id, [property: IfMatch] System.Collections.Generic.IReadOnlyList<int>? Versions) : IRequest<Counted>; }\n    public static class EditCounted "
            )
        );
        var builder = host == HostCase.GrpcService ? GrpcServer(Mediator.Keryx, contracts) : GraphQLServer(Mediator.Keryx, contracts);
        var result = await builder.AddSources(
                                       $$"""
                                       using Rocket.Surgery.LaunchPad.Api;
                                       using Sample.Contracts;

                                       [Operation<EditCounted.Request>]
                                       [Operation<EditRevised.Request>]
                                       [Operation<EditEdited.Request>]
                                       [Operation<EditListed.Request>]
                                       public partial class {{( host == HostCase.GrpcService ? "RocketsService" : "RocketsMutations" )}};
                                       """
                                   )
                                  .Build()
                                  .GenerateAsync(TestContext.CancellationToken);

        AssertCompiles(result);
        await result.FinalDiagnostics.Where(d => d.Id == "LPAD1046").Should().BeEmpty();
    }

    // Without nullable annotations a reference type says nothing about null, so its entity tag is optional, as it was before entity tags
    // could be required: a missing If-Match isn't answered 428.
    [Test]
    [Arguments(HostCase.MinimalApi)]
    [Arguments(HostCase.Controller)]
    public async Task Should_Not_Require_An_Entity_Tag_Whose_Nullability_Is_Unknown(HostCase host)
    {
        var contracts = await CompileContracts(
            Mediator.Keryx,
            """
            #nullable disable
            using Keryx;
            using Rocket.Surgery.LaunchPad.Api;

            namespace Sample.Contracts
            {
                public static class DeleteRocket
                {
                    public sealed record Request(System.Guid Id, [property: IfMatch] string IfMatch) : IRequest;
                }
            }
            """
        );
        var builder = host == HostCase.Controller ? Controllers(Mediator.Keryx, contracts) : Server(Mediator.Keryx, contracts);
        var result = await builder.AddReferences(typeof(Microsoft.AspNetCore.OpenApi.OpenApiOperationTransformerContext).Assembly, typeof(Microsoft.OpenApi.OpenApiOperation).Assembly)
                                  .AddSources(
                                       $$"""
                                       using Rocket.Surgery.LaunchPad.Api;
                                       using Sample.Contracts;

                                       [Operation<DeleteRocket.Request>]
                                       {{( host == HostCase.Controller ? "public partial class RocketsController;" : "public static partial class RocketsEndpoints;" )}}
                                       """
                                   )
                                  .Build()
                                  .GenerateAsync(TestContext.CancellationToken);

        AssertCompiles(result);
        await result.FinalCompilation.SyntaxTrees.Any(t => t.ToString().Contains("Precondition required", StringComparison.Ordinal)).Should().BeFalse();
    }

    // An entity tag is a string, a byte[] or a type that is parsable and formattable: anything else is LPAD1046, on the request and on the
    // response.
    [Test]
    public async Task Should_Report_An_Entity_Tag_Of_A_Type_That_Is_Not_Supported()
    {
        var contracts = await CompileContracts(
            Mediator.Keryx,
            """
            #nullable enable
            using Keryx;
            using Rocket.Surgery.LaunchPad.Api;

            namespace Sample.Contracts
            {
                public sealed record Stamp(int Value);
                public sealed record RocketModel(System.Guid Id, [property: ETag] object Version);

                public static class GetRocket { public sealed record Request(System.Guid Id) : IRequest<RocketModel>; }

                public static class DeleteRocket
                {
                    public sealed record Request(System.Guid Id, [property: IfMatch] Stamp Version) : IRequest;
                }
            }
            """
        );
        var result = await Server(Mediator.Keryx, contracts)
                          .AddSources(
                               """
                               using Rocket.Surgery.LaunchPad.Api;
                               using Sample.Contracts;

                               [Operation<GetRocket.Request>]
                               [Operation<DeleteRocket.Request>]
                               public static partial class RocketsEndpoints;
                               """
                           )
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await Verify(result);
    }
}
