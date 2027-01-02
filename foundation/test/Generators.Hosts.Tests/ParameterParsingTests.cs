namespace Generators.Hosts.Tests;

/// <summary>
///     The types of route, query and header parameters: the generated servers compile whichever way a type can be parsed, an explicit
///     implementation of <c>IParsable&lt;T&gt;</c> included, whose <c>TryParse</c> can't be called on the type itself.
/// </summary>
public class ParameterParsingTests() : GeneratorTest()
{
    public static IEnumerable<string> Types() =>
    [
        "bool", "bool?", "bool[]", "bool?[]",
        "char", "char?", "char[]", "char?[]",
        "Explicit", "Explicit?", "Explicit[]", "Explicit?[]",
        "ExplicitClass", "ExplicitClass?", "ExplicitClass[]",
        "ExplicitWithPrivate", "ExplicitWithShort",
        "Implicit", "Implicit?", "Implicit[]", "Implicit?[]",
        "int", "int?", "int[]", "int?[]", "System.Guid", "System.Version", "System.Version?", "System.Uri", "System.Uri?",
        "Tried", "Tried?", "Tried[]", "TriedStruct", "TriedStruct?", "TriedStruct[]", "TriedStruct?[]",
        "TriedWithProvider", "TriedWithProvider?", "TriedWithProvider[]", "TriedStructWithProvider", "TriedStructWithProvider?", "TriedStructWithProvider[]",
        "Unannotated", "Unannotated[]",
    ];

    [Test]
    [MethodDataSource(nameof(Types))]
    public async Task Should_Compile_A_Minimal_Api_Parameter(string type)
    {
        var contracts = await CompileContracts(Source(type));
        var result = await Server(contracts).AddSources(Host(type, "public static partial class FindEndpoints;")).Build().GenerateAsync(TestContext.CancellationToken);

        await result.Results.Values.SelectMany(r => r.Diagnostics).Should().BeEmpty();
    }

    [Test]
    [MethodDataSource(nameof(Types))]
    public async Task Should_Compile_A_Controller_Parameter(string type)
    {
        var contracts = await CompileContracts(Source(type));
        var result = await Controllers(contracts).AddSources(Host(type, "public partial class FindController;")).Build().GenerateAsync(TestContext.CancellationToken);

        await result.Results.Values.SelectMany(r => r.Diagnostics).Should().BeEmpty();
    }

    [Test]
    public async Task Should_Parse_An_Explicit_Implementation_Through_The_Interface()
    {
        var contracts = await CompileContracts(Source("bool"));
        var result = await Server(contracts).AddSources(Host("bool", "public static partial class FindEndpoints;")).Build().GenerateAsync(TestContext.CancellationToken);

        await Verify(result);
    }

    // The domain primitive generator completes a domain primitive of the project itself, and no generator sees what another writes: all the
    // server's generator has is the attribute. The type is parsed as the IParsable<T> it will be, which this compilation doesn't have.
    [Test]
    [Arguments("public static partial class FindEndpoints;")]
    [Arguments("public partial class FindController;")]
    public async Task Should_Parse_A_Domain_Primitive_Of_The_Same_Project(string host)
    {
        var contracts = await CompileContracts(Source("bool"));
        var controller = host.Contains("Controller", StringComparison.Ordinal);
        var server = controller ? Controllers(contracts) : Server(contracts);
        var result = await server
                          .AddSources(
                               $$"""
                                 #nullable enable
                                 using System;
                                 using Keryx;
                                 using Rocket.Surgery.LaunchPad.Api;
                                 using Rocket.Surgery.LaunchPad.Primitives;
                                 using Sample.Contracts;

                                 namespace Rocket.Surgery.LaunchPad.Primitives
                                 {
                                     internal abstract class PrimitiveAttribute : Attribute;
                                     internal sealed class StrongIdAttribute<T> : PrimitiveAttribute;
                                     internal sealed class ValueObjectAttribute : PrimitiveAttribute;
                                 }

                                 [StrongId<Guid>]
                                 public readonly partial record struct RocketId;

                                 public static class FindById { public sealed record Request(RocketId Id, RocketId? Other) : IRequest<RocketModel>; }

                                 [Operation<FindById.Request>(Route = "rockets/{id}", Verb = "GET")]
                                 {{host}}
                                 """
                           )
                           // The endpoint calls the TryParse only the other generator writes; MVC binds an action's parameters itself.
                          .ExpectCompilerDiagnosticsInGeneratedFiles(controller ? [] : ["CS0117"])
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await result.Results.Values.SelectMany(r => r.Diagnostics).Should().BeEmpty();
    }

    // An array is read from the query string only.
    private static string Host(string type, string host) =>
        $$"""
          using Rocket.Surgery.LaunchPad.Api;
          using Sample.Contracts;

          [Operation<FindByQuery.Request>(Route = "query", Verb = "GET")]
          {{( type.Contains('[', StringComparison.Ordinal) ? "" : """
          [Operation<FindByRoute.Request>(Route = "route/{value}", Verb = "GET")]
          [Operation<FindByHeader.Request>(Route = "header", Verb = "GET")]
          """ )}}
          {{host}}
          """;

    private static string Source(string type) =>
        $$"""
          #nullable enable
          using System;
          using System.Diagnostics.CodeAnalysis;
          using Keryx;
          using Rocket.Surgery.LaunchPad.Api;

          namespace Sample.Contracts
          {
              public sealed record RocketModel(Guid Id, string Name);
              public static class FindByQuery { public sealed record Request({{type}} Value) : IRequest<RocketModel>; }
              public static class FindByRoute { public sealed record Request({{type}} Value) : IRequest<RocketModel>; }
              public static class FindByHeader { public sealed record Request([property: ApiHeader(Name = "X-Value")] {{type}} Value) : IRequest<RocketModel>; }

              public readonly record struct Explicit(int Number) : IParsable<Explicit>
              {
                  static Explicit IParsable<Explicit>.Parse(string s, IFormatProvider? provider) => new(int.Parse(s, provider));
                  static bool IParsable<Explicit>.TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Explicit result)
                  {
                      var parsed = int.TryParse(s, provider, out var number);
                      result = new(number);
                      return parsed;
                  }
              }

              public sealed record ExplicitClass(string Text) : IParsable<ExplicitClass>
              {
                  static ExplicitClass IParsable<ExplicitClass>.Parse(string s, IFormatProvider? provider) => new(s);
                  static bool IParsable<ExplicitClass>.TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, [MaybeNullWhen(false)] out ExplicitClass result)
                  {
                      result = s is null ? null : new(s);
                      return result is not null;
                  }
              }

              // What its explicit implementation calls is its own.
              public readonly record struct ExplicitWithPrivate(int Number) : IParsable<ExplicitWithPrivate>
              {
                  static ExplicitWithPrivate IParsable<ExplicitWithPrivate>.Parse(string s, IFormatProvider? provider) => new(int.Parse(s, provider));
                  static bool IParsable<ExplicitWithPrivate>.TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out ExplicitWithPrivate result) => TryParse(s, provider, out result);
                  private static bool TryParse(string? s, IFormatProvider? provider, out ExplicitWithPrivate result)
                  {
                      var parsed = int.TryParse(s, provider, out var number);
                      result = new(number);
                      return parsed;
                  }
              }

              // As bool: the interface is explicit and the public method takes no format provider.
              public readonly record struct ExplicitWithShort(int Number) : IParsable<ExplicitWithShort>
              {
                  static ExplicitWithShort IParsable<ExplicitWithShort>.Parse(string s, IFormatProvider? provider) => new(int.Parse(s, provider));
                  static bool IParsable<ExplicitWithShort>.TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out ExplicitWithShort result) => TryParse(s, out result);
                  public static bool TryParse(string? s, out ExplicitWithShort result)
                  {
                      var parsed = int.TryParse(s, out var number);
                      result = new(number);
                      return parsed;
                  }
              }

              // A TryParse of its own, without IParsable: its result may be null, whatever it returns.
              public sealed record Tried(string Text)
              {
                  public static bool TryParse(string? value, out Tried? result) => ( result = value is null ? null : new(value) ) is not null;
              }

              public readonly record struct TriedStruct(int Number)
              {
                  public static bool TryParse(string? value, out TriedStruct result) { var parsed = int.TryParse(value, out var number); result = new(number); return parsed; }
              }

              public sealed record TriedWithProvider(string Text)
              {
                  public static bool TryParse(string? value, IFormatProvider? provider, out TriedWithProvider? result) => ( result = value is null ? null : new(value) ) is not null;
              }

              public readonly record struct TriedStructWithProvider(int Number)
              {
                  public static bool TryParse(string? value, IFormatProvider? provider, out TriedStructWithProvider result) { var parsed = int.TryParse(value, provider, out var number); result = new(number); return parsed; }
              }

          #nullable disable
              public sealed class Unannotated
              {
                  public static bool TryParse(string value, IFormatProvider provider, out Unannotated result) { result = new(); return value is not null; }
              }
          #nullable enable

              public readonly record struct Implicit(int Number) : IParsable<Implicit>
              {
                  public static Implicit Parse(string s, IFormatProvider? provider) => new(int.Parse(s, provider));
                  public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Implicit result)
                  {
                      var parsed = int.TryParse(s, provider, out var number);
                      result = new(number);
                      return parsed;
                  }
              }
          }
          """;
}
