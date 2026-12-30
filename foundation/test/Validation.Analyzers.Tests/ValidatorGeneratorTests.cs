namespace Validation.Analyzers.Tests;

public class ValidatorGeneratorTests
{
    [Test]
    public async Task Should_Write_A_Validator_For_Rule_Attributes()
    {
        var result = await TestBuilder.Generate(
            """
            using System;
            using Rocket.Surgery.LaunchPad.Validation;
            using Rocket.Surgery.LaunchPad.Validation.Rules;

            namespace Sample;

            public enum Fuel { Kerosene, Methane }

            [Validate]
            public sealed record Launcher
            {
                [NotEmpty, MinLength(3), MaxLength(30, Message = "{Name} is too long", Code = "TooLong")]
                [Matches("^[A-Z]", Options = System.Text.RegularExpressions.RegexOptions.IgnoreCase)]
                public string? Name { get; init; }

                [IsInEnum]
                public Fuel Fuel { get; init; }

                [InclusiveBetween(1, 33), NotEqual(13, Severity = ValidationSeverity.Warning)]
                public int Engines { get; init; }

                [GreaterThanOrEqualTo(0), PrecisionScale(8, 2)]
                public decimal? Price { get; init; }

                [NotDefault, GreaterThan("2000-01-01")]
                public DateOnly Built { get; init; }

                [GreaterThanOrEqualTo(Member = nameof(Built))]
                public DateOnly? Launched { get; init; }

                [Must(nameof(IsOdd))]
                public int Fins { get; init; }

                [Must(nameof(IsShort))]
                public string? Nickname { get; init; }

                public string? NotValidated { get; init; }

                public static bool IsOdd(int value) => value % 2 == 1;
                internal bool IsShort(string? value) => value is null || value.Length < 5;
            }
            """
        );

        await result.ShouldCompileCleanly();
        await Verify(result);
    }

    [Test]
    public async Task Should_Read_The_Attributes_Of_A_Record_Parameter_And_Of_A_Base_Class()
    {
        var result = await TestBuilder.Generate(
            """
            using Rocket.Surgery.LaunchPad.Validation.Rules;

            namespace Sample;

            [Validate]
            public abstract class Named
            {
                [NotEmpty]
                public string? Name { get; set; }
            }

            [Validate]
            public sealed class Stage : Named
            {
                [GreaterThan(0d)]
                public double Thrust;
            }

            [Validate]
            public readonly record struct Position([InclusiveBetween(-90d, 90d)] double Latitude, [property: InclusiveBetween(-180d, 180d)] double Longitude);

            internal static class Outer
            {
                [Validate]
                internal sealed record Inner([MaxLength(3)] int[] Values);
            }
            """
        );

        await result.ShouldCompileCleanly();
        await Verify(result);
    }

    [Test]
    public async Task Should_Compile_The_DataAnnotations_Attributes()
    {
        var result = await TestBuilder.Generate(
            """
            using System.ComponentModel.DataAnnotations;

            [Rocket.Surgery.LaunchPad.Validation.Rules.Validate]
            public sealed class Account
            {
                [Required, StringLength(20, MinimumLength = 3, ErrorMessage = "{0} must have {1} to {2} characters")]
                public string? UserName { get; set; }

                [Required(AllowEmptyStrings = true), StringLength(100)]
                public string? Notes { get; set; }

                [Required]
                public int? Age { get; set; }

                [EmailAddress, Url]
                public string? Contact { get; set; }

                [Range(18, 120)]
                public int Years { get; set; }

                [Range(0d, 1d, MinimumIsExclusive = true)]
                public double Share { get; set; }

                [Range(0, 10, MinimumIsExclusive = true, MaximumIsExclusive = true)]
                public decimal Score { get; set; }

                [RegularExpression("[0-9]{4}")]
                public string? Pin { get; set; }

                [MinLength(1), MaxLength(3), Length(1, 3)]
                public string[]? Roles { get; set; }

                [MaxLength]
                public string? Unbounded { get; set; }

                public string? Password { get; set; }

                [Compare(nameof(Password))]
                public string? Confirmation { get; set; }
            }
            """
        );

        await result.ShouldCompileCleanly();
        await Verify(result);
    }

    [Test]
    public async Task Should_Validate_Nested_Members_With_Their_Validators()
    {
        var result = await TestBuilder.Generate(
            """
            using System.Collections.Generic;
            using Rocket.Surgery.LaunchPad.Validation;
            using Rocket.Surgery.LaunchPad.Validation.Rules;

            namespace Sample;

            [Validate]
            public sealed record Crew([NotEmpty] string Captain);

            [Validate]
            public readonly record struct Stage([GreaterThan(0d)] double Thrust);

            [Validate]
            public sealed class Launcher
            {
                [ValidateNested]
                public Crew? Crew { get; set; }

                [NotNull, ValidateNested]
                public Stage? Booster { get; set; }

                [ValidateNested]
                public Stage Core { get; set; }

                [NotEmpty, ValidateNested]
                public IReadOnlyList<Stage>? Stages { get; set; }

                [ValidateNested]
                public Crew?[] Backups { get; set; } = [];

                [ValidateWith<StrictCrew>]
                public Crew? Reserve { get; set; }

                [SkipValidation]
                public Crew? Ground { get; set; }
            }

            // Each validates the other: neither validator can be given the other's when it is made, so each asks for it when it gets there.
            [Validate]
            public sealed class Pad
            {
                [ValidateNested]
                public Tower? Tower { get; set; }
            }

            [Validate]
            public sealed class Tower
            {
                [NotEmpty]
                public string? Name { get; set; }

                [ValidateNested]
                public Pad? Pad { get; set; }
            }

            public sealed class StrictCrew : IValidator<Crew>
            {
                public System.Threading.Tasks.ValueTask<ValidationResult> ValidateAsync(Crew value, System.Threading.CancellationToken cancellationToken = default) =>
                    new(ValidationResult.Valid);
            }
            """
        );

        await result.ShouldCompileCleanly();
        await Verify(result);
    }

    [Test]
    public async Task Should_Register_The_Validators_And_Validate_Options()
    {
        var result = await TestBuilder.Generate(
            """
            using Rocket.Surgery.LaunchPad.Validation.Rules;

            namespace Sample
            {
                [Validate]
                public sealed class RetryOptions
                {
                    [InclusiveBetween(1, 10)]
                    public int Attempts { get; set; }
                }

                [Validate]
                internal readonly record struct Delay([GreaterThan(0)] int Milliseconds);
            }
            """,
            true
        );

        await result.ShouldCompileCleanly();
        await Verify(result);
    }

    [Test]
    public async Task Should_Write_Nothing_For_A_Type_With_No_Rules()
    {
        var result = await TestBuilder.Generate(
            """
            using System.Text.Json.Serialization;

            [Rocket.Surgery.LaunchPad.Validation.Rules.Validate]
            public sealed class Plain
            {
                [JsonPropertyName("name")]
                public string? Name { get; set; }
            }
            """,
            true
        );

        await result.ShouldCompileCleanly();
        await Verify(result);
    }

    [Test]
    public async Task Should_Leave_Out_A_Type_That_Does_Not_Say_Validate()
    {
        var result = await TestBuilder.Generate(
            """
            namespace Sample;

            // It doesn't say [Validate]: its attributes are for something else (the columns of an entity), and it gets no validator.
            public class Entity
            {
                [System.ComponentModel.DataAnnotations.StringLength(30)]
                public string? Name { get; set; }

                public Entity? Parent { get; set; }
            }

            // It has no rules, so a member of its type needs no decision (no LPAD3001), and the type that has it is validated as usual.
            [Rocket.Surgery.LaunchPad.Validation.Rules.Validate]
            public class Holder
            {
                [Rocket.Surgery.LaunchPad.Validation.Rules.NotEmpty]
                public string? Label { get; set; }

                public Entity? Entity { get; set; }
            }

            // A class derived from one that says [Validate] is validated too.
            public sealed class Crate : Holder
            {
                [System.ComponentModel.DataAnnotations.Range(1, 9)]
                public int Size { get; set; }
            }
            """,
            true
        );

        await result.ShouldCompileCleanly();
        await Verify(result);
    }

    [Test]
    public async Task Should_Report_What_It_Cannot_Write()
    {
        var result = await TestBuilder.Generate(
            """
            using System;
            using System.ComponentModel.DataAnnotations;
            using Rules = Rocket.Surgery.LaunchPad.Validation.Rules;

            [Rocket.Surgery.LaunchPad.Validation.Rules.Validate]
            public sealed class Generic<T>
            {
                [Rules.NotEmpty]
                public string? Name { get; set; }
            }

            public static class Outer
            {
                [Rocket.Surgery.LaunchPad.Validation.Rules.Validate]
                private sealed class Hidden
                {
                    [Rules.NotEmpty]
                    public string? Name { get; set; }
                }
            }

            [Rocket.Surgery.LaunchPad.Validation.Rules.Validate]
            public sealed class Mistakes
            {
                [Rules.NotEmpty]
                private string? Secret { get; set; }

                [Rules.EmailAddress]
                public int NotAString { get; set; }

                [Rules.GreaterThan("soon")]
                public Uri? NotParsable { get; set; }

                [Rules.GreaterThan]
                public int NoValue { get; set; }

                [Rules.LessThan(Member = "Missing")]
                public int NoSuchMember { get; set; }

                [Rules.Must("Missing")]
                public int NoSuchMethod { get; set; }

                [Rules.Must(nameof(IsFree))]
                public string? Asynchronous { get; set; }

                [Rules.Must(nameof(IsPrivate))]
                public string? PrivateMethod { get; set; }

                [Rules.ValidateNested]
                public int NotNested { get; set; }

                [Phone, CreditCard]
                public string? Phone { get; set; }

                [Range(typeof(DateTime), "2000-01-01", "2100-01-01")]
                public DateTime Reflected { get; set; }

                [Rules.NotEmpty]
                public string? Fine { get; set; }

                public System.Threading.Tasks.ValueTask<bool> IsFree(string? value) => new(true);
                private bool IsPrivate(string? value) => true;
            }
            """
        );

        await Verify(result);
    }
}
