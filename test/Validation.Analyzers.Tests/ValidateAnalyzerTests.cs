using Rocket.Surgery.LaunchPad.Analyzers.Validation;

namespace Validation.Analyzers.Tests;

public class ValidateAnalyzerTests
{
    [Test]
    public async Task Should_Report_A_Rule_On_A_Type_That_Does_Not_Say_Validate_And_Offer_To_Add_It()
    {
        var result = await TestBuilder.Fix<ValidateAnalyzer, ValidateCodeFix>(
            """
            using System;
            using System.ComponentModel.DataAnnotations;
            using Rocket.Surgery.LaunchPad.Validation.Rules;

            namespace Sample;

            public sealed record Crew([NotEmpty] string Captain);

            /// <summary>A launcher.</summary>
            [Serializable]
            public sealed class Launcher
            {
                [NotEmpty]
                public string? Name { get; set; }

                [GreaterThan(0)]
                public int Engines { get; set; }
            }

            public interface IHasName
            {
                [Rocket.Surgery.LaunchPad.Validation.Rules.MaxLength(30)]
                string? Name { get; }
            }

            [Validate]
            public class Marked
            {
                [NotEmpty]
                public string? Name { get; set; }
            }

            // Derived from a type that says [Validate]: validated too.
            public sealed class Derived : Marked
            {
                [ValidateNested]
                public Marked? Other { get; set; }
            }

            // System.ComponentModel.DataAnnotations alone is what an entity has: nothing is reported.
            public sealed class Entity
            {
                [Required, StringLength(30)]
                public string? Name { get; set; }
            }
            """
        );

        await Verify(await TestBuilder.Describe(result)).DontIgnoreEmptyCollections();
    }
}
