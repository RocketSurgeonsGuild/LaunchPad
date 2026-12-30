using System.Text.RegularExpressions;

using Rocket.Surgery.LaunchPad.Primitives;

namespace Primitives.Behavior.Tests;

// The patterns .NET and ECMA-262 read differently: PublishedSchemaTests sends the same values through each and through its published schema.

[StringPrimitive, Regex(@"^\d+$")]
public readonly partial record struct DigitsOnly;

[StringPrimitive, Regex("^[a-z]+$")]
public sealed partial record LettersOnly;

[StringPrimitive, Regex("^.$")]
public readonly partial record struct OneCharacter;

[StringPrimitive, Regex(@"^\w+$"), Regex(@"^[^\d]")]
public sealed partial record Identifier;

[StringPrimitive]
public readonly partial record struct GeneratedDigits
{
    [GeneratedRegex(@"^[0-9]+\z", RegexOptions.CultureInvariant, 1000)]
    private static partial Regex Format { get; }
}

// ECMA-262 can't express these two: LaunchPad checks them, and the document says nothing of them.
#pragma warning disable LPAD2025
[StringPrimitive, Regex("(?i)^abc$")]
public readonly partial record struct AbcInAnyCase;

[StringPrimitive, Regex(@"^\p{IsGreek}+$")]
public sealed partial record GreekLetters;
#pragma warning restore LPAD2025

// The kinds the other tests have no type of.

[Weight]
public readonly partial record struct BodyWeight;

[Height]
public readonly partial record struct BodyHeight;

[Distance]
public readonly partial record struct TripDistance;

[Score]
public readonly partial record struct ExamScore;

[TaxRate]
public readonly partial record struct SalesTaxRate;

[Discount]
public readonly partial record struct SeasonalDiscount;
