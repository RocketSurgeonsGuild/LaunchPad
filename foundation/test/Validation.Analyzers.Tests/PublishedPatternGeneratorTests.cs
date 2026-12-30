using System.Globalization;

using Rocket.Surgery.LaunchPad.Analyzers.Validation;

namespace Validation.Analyzers.Tests;

/// <summary>
///     The patterns of rules, which a schema states as ECMA-262 expressions: each is checked the way it is published, and LPAD3113 reports the
///     ones ECMA-262 can't express. <c>PublishedPatternTests</c> (Primitives.Tests) covers what each says; this covers where it is read.
/// </summary>
public class PublishedPatternGeneratorTests
{
    private const string Usings = """
                                  using System.Text.RegularExpressions;
                                  using Rocket.Surgery.LaunchPad.Validation;
                                  using Rocket.Surgery.LaunchPad.Validation.Rules;

                                  namespace Sample;


                                  """;

    [Test]
    public async Task Should_Report_A_Pattern_No_Schema_Can_State()
    {
        var reported = await Reported(
            """
            [Validate]
            public sealed partial class Launcher
            {
                [Matches("(?i)^abc$")]
                public string? Inline { get; set; }

                [Matches("^[a-z]+$", Options = RegexOptions.IgnoreCase)]
                public string? Options { get; set; }

                [System.ComponentModel.DataAnnotations.RegularExpression(@"\p{IsGreek}+")]
                public string? Annotated { get; set; }

                public string? Built { get; set; }

                private static void Validate(IValidationBuilder<Launcher> v) => v.Ensure(x => x.Built).Matches("^(?>a+)$");
            }
            """
        );

        await reported.Should().BeEquivalentTo(
            [
                """The pattern '(?i)^abc$' of 'Inline' is left out of the OpenAPI and AsyncAPI documents: ECMA-262 has no options in a pattern ('(?i)')""",
                """The pattern '^[a-z]+$' of 'Options' is left out of the OpenAPI and AsyncAPI documents: a published pattern carries no options, and IgnoreCase changes what 'a-z' matches""",
                """The pattern '\p{IsGreek}+' of 'Annotated' is left out of the OpenAPI and AsyncAPI documents: ECMA-262 has no Unicode blocks ('\p{IsGreek}'): write the range of characters""",
                """The pattern '^(?>a+)$' of 'Built' is left out of the OpenAPI and AsyncAPI documents: ECMA-262 has no atomic groups ('(?>')""",
            ]
        );
    }

    [Test]
    public async Task Should_Report_A_Reference_To_A_Group_No_Schema_Can_State()
    {
        var reported = await Reported(
            """
            [Validate]
            public sealed partial class Launcher
            {
                [Matches(@"^(\w)\1{2}$")]
                public string? Published { get; set; }

                [Matches(@"^(?:(a)|b)*\1$")]
                public string? Repeated { get; set; }

                [Matches(@"^(?:(a)|b\1)$")]
                public string? OtherAlternative { get; set; }

                [Matches(@"(?<=(a)\1)b")]
                public string? Lookbehind { get; set; }
            }
            """
        );

        await reported.Should().BeEquivalentTo(
            [
                """The pattern '^(?:(a)|b)*\1$' of 'Repeated' is left out of the OpenAPI and AsyncAPI documents: '\1' refers to a group that ECMA-262 and .NET don't capture in the same way""",
                """The pattern '^(?:(a)|b\1)$' of 'OtherAlternative' is left out of the OpenAPI and AsyncAPI documents: '\1' refers to a group that ECMA-262 and .NET don't capture in the same way""",
                """The pattern '(?<=(a)\1)b' of 'Lookbehind' is left out of the OpenAPI and AsyncAPI documents: '\1' refers to a group that ECMA-262 and .NET don't capture in the same way""",
            ]
        );
    }

    // What agrees, what is checked the way it is published, and what no schema states anyway.
    [Test]
    public async Task Should_Not_Report_A_Pattern_A_Schema_States_Or_Never_Does()
    {
        var reported = await Reported(
            """
            [Validate]
            public sealed partial class Launcher
            {
                [Matches(@"^\d+$")]
                [Matches("^[a-z]+$")]
                [Matches(@"\A[A-Z]{2}-[0-9]+\z", Options = RegexOptions.CultureInvariant)]
                [Matches("^[0-9]+$", Options = RegexOptions.IgnoreCase)]
                [Matches(@"^[\w-.]+\@\w+$")]
                [System.ComponentModel.DataAnnotations.RegularExpression("[0-9]{4}")]
                public string? Stated { get; set; }

                [Matches("(?i)^abc$", Severity = ValidationSeverity.Warning)]
                public string? Warned { get; set; }

                public string? Built { get; set; }

                [GeneratedRegex("(?i)^abc$")]
                private static partial Regex Pattern { get; }

                private static void Validate(IValidationBuilder<Launcher> v)
                {
                    v.Ensure(x => x.Built).Matches(@"^\w+$");
                    v.Ensure(x => x.Built).Matches(Pattern);
                    v.Ensure(x => x.Built).Matches("(?i)^abc$").WithSeverity(ValidationSeverity.Info);
                    v.Ensure(x => x.Built).Matches("(?i)^abc$").When(x => x.Stated != null);
                }
            }
            """,
            // the generator that implements [GeneratedRegex] doesn't run here
            "CS9248"
        );

        await reported.Should().BeEmpty();
    }

    private static async Task<IReadOnlyList<string>> Reported(string source, params string[] expected)
    {
        var result = await TestBuilder
                          .Create()
                          .WithGenerator<ValidatorGenerator>()
                          .AddSources("#nullable enable\n" + Usings + source)
                          .CompileAsync(TestContext.Current!.Execution.CancellationToken, expected);
        return
        [
            .. result.Results.Values
                     .SelectMany(static z => z.Diagnostics)
                     .Where(static z => z.Id.StartsWith("LPAD", StringComparison.Ordinal))
                     .Select(static z => z.GetMessage(CultureInfo.InvariantCulture)),
        ];
    }
}
