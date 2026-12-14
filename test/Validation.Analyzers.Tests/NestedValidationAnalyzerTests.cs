using Rocket.Surgery.LaunchPad.Analyzers.Validation;

namespace Validation.Analyzers.Tests;

public class NestedValidationAnalyzerTests
{
    [Test]
    public async Task Should_Report_A_Member_Whose_Type_Has_Rules_And_Offer_Both_Decisions()
    {
        var result = await TestBuilder.Fix<NestedValidationAnalyzer, NestedValidationCodeFix>(
            """
            using System.Collections.Generic;
            using Rocket.Surgery.LaunchPad.Validation.Rules;

            namespace Sample;

            [Validate]
            public sealed record Crew([NotEmpty] string Captain);

            [Validate]
            public readonly record struct Stage([GreaterThan(0d)] double Thrust);

            [Validate]
            public sealed class Launcher
            {
                [NotEmpty]
                public string? Name { get; set; }

                /// <summary>The crew.</summary>
                public Crew? Crew { get; set; }

                [NotEmpty]
                public IReadOnlyList<Stage>? Stages { get; set; }

                public Stage? Booster;

                [ValidateNested]
                public Crew? Decided { get; set; }

                [SkipValidation]
                public Crew? Skipped { get; set; }

                public string? Plain { get; set; }
            }

            [Validate]
            public sealed record Mission([NotEmpty] string Name, Crew Crew);

            // Has no rules of its own: nothing here is validated, so nothing is reported.
            public sealed class Hangar
            {
                public Crew? Crew { get; set; }
            }
            """
        );

        await Verify(await TestBuilder.Describe(result)).DontIgnoreEmptyCollections();
    }
}
