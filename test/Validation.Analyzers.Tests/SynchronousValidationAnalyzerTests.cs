using Rocket.Surgery.LaunchPad.Validation.Analyzers;

namespace Validation.Analyzers.Tests;

public class SynchronousValidationAnalyzerTests
{
    [Test]
    public async Task Should_Report_The_Synchronous_Validator_Of_An_Asynchronous_Type_And_Make_Its_Use_Asynchronous()
    {
        var result = await TestBuilder.GenerateAndFix<SynchronousValidationAnalyzer, SynchronousValidationCodeFix>(
            """
            using System;
            using System.Threading;
            using System.Threading.Tasks;
            using Rocket.Surgery.LaunchPad.Validation;
            using Rocket.Surgery.LaunchPad.Validation.Rules;

            namespace Sample;

            public sealed record Booking(string Serial);

            public sealed record Pad([NotEmpty] string Name);

            public static partial class Rules
            {
                private static void Validate(IValidationBuilder<Booking> v) => v.Ensure(x => x.Serial).MustAsync((_, _) => new ValueTask<bool>(true));
            }

            public sealed class Handler(IValidate<Booking> validator, IValidate<Pad> pads)
            {
                public bool Check(Booking booking, CancellationToken cancellationToken)
                {
                    // Pad has no asynchronous rule: this stays as it is.
                    if (!pads.Validate(new("LC-39A")).IsValid) return false;
                    return validator.Validate(booking).IsValid;
                }

                public void Report(Booking booking)
                {
                    var result = validator.Validate(booking);
                    Console.WriteLine(result.IsValid);
                }

                public Task<ValidationResult> Already(Booking booking) => Task.FromResult(validator.Validate(booking));

                public Func<Booking, bool> Later() => booking => validator.Validate(booking).IsValid;
            }
            """
        );

        await Verify(await TestBuilder.Describe(result)).DontIgnoreEmptyCollections();
    }
}
