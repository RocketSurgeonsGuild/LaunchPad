using Rocket.Surgery.LaunchPad.Validation;
using ValidationResult = Rocket.Surgery.LaunchPad.Validation.ValidationResult;

namespace Validation.Tests;

public class ValidationFailedExceptionTests
{
    [Test]
    public async Task Should_Say_What_Failed()
    {
        ValidationResult result = new(
            [new("Name", "NotEmpty", "Name is required"), new("", "OneOf", "Give a pad or a site"), new("Notes", "MaxLength", "Notes are long", ValidationSeverity.Warning)]
        );

        var exception = new ValidationFailedException(result);

        await exception.Message.Should().BeEqualTo("Validation failed: Name: Name is required; Give a pad or a site");
        await exception.Result.Should().BeEqualTo(result);
    }

    [Test]
    public async Task Should_Have_A_Valid_Result_Without_One()
    {
        var cause = new InvalidOperationException("cause");
        ValidationFailedException[] exceptions = [new(), new("message"), new("message", cause)];

        await exceptions.Select(static it => it.Message).Should().BeEquivalentTo(["Validation failed.", "message", "message"], CollectionOrdering.Matching);
        await exceptions[2].InnerException.Should().BeEqualTo(cause);
        foreach (var exception in exceptions)
        {
            await exception.Result.IsValid.Should().BeTrue();
            await exception.Result.Failures.IsEmpty.Should().BeTrue();
        }
    }
}
