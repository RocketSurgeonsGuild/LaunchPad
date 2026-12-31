using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

using Joinery.Dovetail;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Foundation.Joints;
using Rocket.Surgery.LaunchPad.Validation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

using Validation.Tests.Contracts;
using Validation.Tests.Types;

using ValidationResult = Rocket.Surgery.LaunchPad.Validation.ValidationResult;

namespace Validation.Tests;

/// <summary>An item that says how often it was looked at.</summary>
[Validate]
public sealed partial class Crate
{
    public static int Checked { get; set; }

    [Must(nameof(IsLight))]
    public int Weight { get; init; }

    [LessThan(5, Severity = ValidationSeverity.Warning)]
    public int Height { get; init; }

    internal static bool IsLight(int weight)
    {
        Checked++;
        return weight < 10;
    }
}

[Validate]
public sealed partial record Shipment
{
    [ValidateNested]
    public IReadOnlyList<Crate> Crates { get; init; } = [];

    [NotEmpty]
    public string Destination { get; init; } = "Mars";
}

public partial record CodeList(IReadOnlyList<string> Codes, string Last)
{
    private static void Validate(IValidationBuilder<CodeList> v)
    {
        v.EnsureEach(z => z.Codes).MaxLength(2);
        v.Ensure(z => z.Last).NotEmpty();
    }
}

public sealed partial record Slow(string First, string Second, string Third)
{
    // Doubles its time with each letter, and has no limit of its own.
    [GeneratedRegex("^(a+)+$", RegexOptions.CultureInvariant)]
    internal static partial Regex Backtracks();

    private static void Validate(IValidationBuilder<Slow> v)
    {
        v.Ensure(z => z.First).Matches(Backtracks());
        v.Ensure(z => z.Second).Matches(Backtracks());
        v.Ensure(z => z.Third).Matches("^[a-z]+$");
    }
}

/// <summary>Has a rule that waits before its pattern, and one that validates something else with limits of its own.</summary>
public sealed partial record Waiting(string Name)
{
    internal static ValidationLimits Inner { get; } = new() { MaxPatternTime = TimeSpan.FromSeconds(1) };

    private static void Validate(IValidationBuilder<Waiting> v, IValidator<Slow> slow)
    {
        v.Ensure(z => z.Name)
         .MustAsync(
              static async (_, cancellationToken) =>
              {
                  await Task.Delay(1, cancellationToken);
                  return true;
              }
          )
         .MustAsync(async (name, cancellationToken) => ( await Inner.ValidateAsync(slow, new Slow(name, "a", "fine"), cancellationToken) ).IsValid)
         .MustAsync(async (name, cancellationToken) => ( await Inner.ValidateAsync(slow, new Slow("a", "a", "fine"), cancellationToken) ).IsValid);
    }
}

/// <summary>What validating a request may cost, and how much an answer says.</summary>
[NotInParallel]
public partial class ValidationLimitsTests
{
    [GeneratedRegex("^(a+)+$", RegexOptions.CultureInvariant, 50)]
    private static partial Regex Brief();

    private const string TooSlow = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa!";

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    private static async Task<ValidationResult> Validate<T>(T value, ValidationLimits limits)
    {
        await using var services = new ServiceCollection()
                                  .AddSingleton<ICatalog, Catalog>()
                                  .AddSingleton<IPostCodes, PostCodes>()
                                  .AddSingleton(TimeProvider.System)
                                  .AddValidationTestsValidators()
                                  .BuildServiceProvider(true);
        await using var scope = services.CreateAsyncScope();
        return await limits.ValidateAsync(scope.ServiceProvider.GetRequiredService<IValidator<T>>(), value, Cancellation);
    }

    private static Shipment Of(params IEnumerable<Crate> crates) => new() { Crates = [.. crates] };

    private static IEnumerable<Crate> Many(int count, int weight = 1, int height = 1) => Enumerable.Range(0, count).Select(_ => new Crate { Weight = weight, Height = height });

    [Test]
    public async Task Should_Stop_At_The_Limit_And_Say_So()
    {
        Crate.Checked = 0;

        var result = await Validate(Of(Many(1000, weight: 20)), new() { MaxFailures = 5 });

        await result.IsInvalid.Should().BeTrue();
        await result.Failures.Select(static z => z.Path)
                    .Should()
                    .BeEquivalentTo(["Crates[0].Weight", "Crates[1].Weight", "Crates[2].Weight", "Crates[3].Weight", "Crates[4].Weight", ""], CollectionOrdering.Matching);
        await result.Failures[^1].Should().BeEqualTo(new ValidationFailure("", "MoreFailures", "There are more failures than are listed here"));
        // The one that doesn't fit is the last.
        await Crate.Checked.Should().BeEqualTo(6);
    }

    [Test]
    public async Task Should_Not_Say_So_With_As_Many_Failures_As_There_May_Be()
    {
        var result = await Validate(Of(Many(5, weight: 20)), new() { MaxFailures = 5 });

        await result.Failures.Length.Should().BeEqualTo(5);
        await result.Failures.Any(static z => z.Code == ValidationLimits.MoreFailures).Should().BeFalse();
    }

    [Test]
    public async Task Should_Have_A_Limit_Of_100_By_Default()
    {
        var result = await Validate(Of(Many(1000, weight: 20)), new());

        await result.Failures.Length.Should().BeEqualTo(101);
    }

    // The limit is reached long before the error, which is the last thing there is to find.
    [Test]
    public async Task Should_Reject_An_Error_After_More_Warnings_Than_The_Limit()
    {
        var crates = Of([.. Many(200, height: 9), new Crate { Weight = 20 }]);

        var result = await Validate(crates, new() { MaxFailures = 10 });

        await result.IsInvalid.Should().BeTrue();
        await result.Failures.Length.Should().BeEqualTo(11);
        await result.Errors.Select(static z => z.Path + ":" + z.Code).Should().BeEquivalentTo(["Crates[200].Weight:Must", ":MoreFailures"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Accept_More_Warnings_Than_The_Limit()
    {
        var result = await Validate(Of(Many(200, height: 9)), new() { MaxFailures = 10 });

        await result.IsValid.Should().BeTrue();
        await result.Failures.Length.Should().BeEqualTo(11);
        await result.Failures[^1].Severity.Should().BeEqualTo(ValidationSeverity.Warning);
    }

    [Test]
    public async Task Should_Stop_In_The_Items_Of_A_Function()
    {
        var result = await Validate(new CodeList([.. Enumerable.Repeat("long", 100)], ""), new() { MaxFailures = 3 });

        await result.Failures.Select(static z => z.Path).Should().BeEquivalentTo(["Codes[0]", "Codes[1]", "Codes[2]", ""], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Report_A_Pattern_That_Takes_Too_Long_And_Share_The_Time()
    {
        var started = Stopwatch.GetTimestamp();

        var result = await Validate(new Slow(TooSlow, TooSlow, "fine"), new() { MaxPatternTime = TimeSpan.FromMilliseconds(200) });

        // The first pattern takes the time of all: the others fail without a look at the value.
        await result.Failures.Select(static z => z.Path + ":" + z.Code).Should().BeEquivalentTo(["First:Matches", "Second:Matches", "Third:Matches"], CollectionOrdering.Matching);
        await Stopwatch.GetElapsedTime(started).Should().BeLessThan(TimeSpan.FromSeconds(30));
    }

    [Test]
    public async Task Should_Not_Take_The_Time_Of_Another_Request()
    {
        var limits = new ValidationLimits { MaxPatternTime = TimeSpan.FromMilliseconds(200) };

        await Validate(new Slow(TooSlow, "a", "fine"), limits);
        var result = await Validate(new Slow("aaa", "a", "fine"), limits);

        await result.Failures.Length.Should().BeEqualTo(0);
    }

    // A subscription started by a request goes on when the request is over.
    [Test]
    public async Task Should_Begin_Again_In_Work_That_Outlives_The_Request()
    {
        var limits = new ValidationLimits { MaxPatternTime = TimeSpan.FromMilliseconds(200) };
        var over = new TaskCompletionSource();
        Task<ValidationResult> later;
        using (limits.Begin())
        {
            await Validate(new Slow(TooSlow, "a", "fine"), limits);
            later = Later();
        }

        over.SetResult();
        await ( await later ).Failures.Length.Should().BeEqualTo(0);

        async Task<ValidationResult> Later()
        {
            await over.Task;
            return await Validate(new Slow("aaa", "a", "fine"), limits);
        }
    }

    // The time of the outer limits is used up by the second rule, so the third has none left: with the limits of its own it would pass.
    [Test]
    public async Task Should_Apply_To_The_Rules_That_Come_After_One_That_Waits()
    {
        var result = await Validate(new Waiting(TooSlow), new() { MaxPatternTime = TimeSpan.FromMilliseconds(100) });

        await result.Failures.Select(static z => z.Code).Should().BeEquivalentTo(["Must", "Must"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Not_Use_Up_The_Time_Of_Work_That_Outlives_The_Request()
    {
        var limits = new ValidationLimits { MaxPatternTime = TimeSpan.FromMilliseconds(100) };
        var over = new TaskCompletionSource();
        Task<bool[]> later;
        using (limits.Begin())
        {
            later = Later();
        }

        over.SetResult();
        await ( await later ).Should().BeEquivalentTo([false, true], CollectionOrdering.Matching);

        // Without limits of its own: each pattern has its time.
        async Task<bool[]> Later()
        {
            await over.Task;
            return [Rule.MatchesInTime(TooSlow, Slow.Backtracks()), Rule.MatchesInTime("aaa", Slow.Backtracks())];
        }
    }

    // Each of them is done long before the time is up: together they take all of it.
    [Test]
    public async Task Should_Count_The_Time_Of_The_Patterns_That_Are_Done_In_Time()
    {
        var value = new string('a', 100_000);
        using var scope = new ValidationLimits { MaxPatternTime = TimeSpan.FromMilliseconds(200) }.Begin();

        await Rule.MatchesInTime(value, Slow.Backtracks()).Should().BeTrue();
        var started = Stopwatch.GetTimestamp();
        var isInTime = true;
        while (isInTime && Stopwatch.GetElapsedTime(started) < TimeSpan.FromSeconds(30)) isInTime = Rule.MatchesInTime(value, Slow.Backtracks());

        await isInTime.Should().BeFalse();
    }

    // With the time of all it would use that up, and leave none for the other.
    [Test]
    public async Task Should_Leave_A_Pattern_A_Shorter_Time_Of_Its_Own()
    {
        using var scope = new ValidationLimits { MaxPatternTime = TimeSpan.FromSeconds(5) }.Begin();

        await Rule.MatchesInTime(TooSlow, Brief()).Should().BeFalse();
        await Rule.MatchesInTime("aaa", Slow.Backtracks()).Should().BeTrue();
    }

    // Something that must not match would be let through, were the answer that it doesn't.
    [Test]
    public async Task Should_Throw_In_Code_Of_The_Application_Where_A_Pattern_Takes_Too_Long()
    {
        using var scope = new ValidationLimits { MaxPatternTime = TimeSpan.FromMilliseconds(100) }.Begin();

        await Assert.That(static () => Rule.Matches(TooSlow, Slow.Backtracks())).Throws<RegexMatchTimeoutException>();
        await Assert.That(static () => Rule.Matches("aaa", Slow.Backtracks())).Throws<RegexMatchTimeoutException>();
    }

    // In Turkish "I" is the capital of another letter than "i".
    [Test]
    public async Task Should_Leave_A_Pattern_The_Letters_Of_Its_Culture()
    {
        await Turkish.Options().IsMatch("file").Should().BeFalse();
        await Rule.Matches("file", Turkish.Options()).Should().BeFalse();
        await Rule.Matches("FILE", Turkish.Options()).Should().BeTrue();
        await Rule.Matches("file", Turkish.Inline()).Should().BeFalse();
        await Rule.Matches("FILE", Turkish.Inline()).Should().BeTrue();
        await Rule.MatchesInTime(TooSlow, Turkish.Backtracks()).Should().BeFalse();
    }

    [Test]
    public async Task Should_Not_Format_The_Warnings_That_Do_Not_Fit()
    {
        var messages = new CountingMessages();
        var validator = new ShipmentGeneratedValidator(new CrateGeneratedValidator(messages), messages);

        var result = await new ValidationLimits { MaxFailures = 3 }.ValidateAsync(validator, Of(Many(100, height: 9)), Cancellation);
        await result.Failures.Length.Should().BeEqualTo(4);
        messages.Count = 0;
        await Add();
        await messages.Count.Should().BeEqualTo(2);

        Task Add()
        {
            using var scope = new ValidationLimits { MaxFailures = 1 }.Begin();
            var sink = new ValidationSink(messages);
            for (var i = 0; i < 100; i++) sink.Add("Height", "LessThan", "{Name}", ValidationSeverity.Warning);
            return Task.CompletedTask;
        }
    }

    [Test]
    [Arguments(256)]
    [Arguments(700)]
    [Arguments(1024)]
    public async Task Should_Cut_The_Notices_To_Their_Size(int size)
    {
        var limits = new ValidationLimits { MaxNoticesSize = size };
        var warnings = Enumerable.Range(0, 100).Select(static z => new ValidationFailure($"Crew[{z}]", "Größe", "zu groß", ValidationSeverity.Warning)).ToArray();

        var header = ValidationJson.ToText(warnings, limits);
        var trailer = ValidationJson.ToUtf8Bytes(warnings, limits);

        await header.Length.Should().BeLessThanOrEqualTo(size);
        await header.All(static z => z is >= ' ' and <= '~').Should().BeTrue();
        await Convert.ToBase64String(trailer).Length.Should().BeLessThanOrEqualTo(size);
        foreach (var json in new[] { header, Encoding.UTF8.GetString(trailer) })
        {
            using var list = JsonDocument.Parse(json);
            await list.RootElement.EnumerateArray().Last().GetProperty("code").GetString().Should().BeEqualTo(ValidationLimits.MoreFailures);
            await list.RootElement.EnumerateArray().SkipLast(1).Select(static z => z.GetProperty("path").GetString()).Should().BeEquivalentTo(warnings.Take(list.RootElement.GetArrayLength() - 1).Select(static z => z.Path), CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Should_Leave_Notices_That_Fit_Alone()
    {
        ValidationFailure[] warnings = [new("Crew", "Many", "", ValidationSeverity.Warning), new("Name", "Long", "", ValidationSeverity.Warning)];
        var size = ValidationJson.ToText(warnings).Length;

        await ValidationJson.ToText(warnings, new() { MaxNoticesSize = size }).Should().BeEqualTo(ValidationJson.ToText(warnings));
        await ValidationJson.ToText(warnings, new() { MaxNoticesSize = size - 1 }).Should().Contain(ValidationLimits.MoreFailures);
    }

    // Each line takes 100 bytes, the one that says that there are more 44, a line end 3 and the detail 10.
    [Test]
    [Arguments(null, 306, 3)]
    [Arguments(null, 305, 2)]
    [Arguments(null, 250, 2)]
    [Arguments(null, 249, 1)]
    [Arguments(null, 147, 1)]
    [Arguments(null, 146, 0)]
    [Arguments("Not valid.", 319, 3)]
    [Arguments("Not valid.", 318, 2)]
    [Arguments("Not valid.", 263, 2)]
    [Arguments("Not valid.", 262, 1)]
    public async Task Should_Have_Each_Line_That_Fits(string? detail, int size, int lines)
    {
        ValidationNotices.Begin(new() { MaxDetailSize = size });
        ValidationError[] errors = [new("A", new('a', 100)), new("B", new('b', 100)), new("C", new('c', 100))];

        var expected = errors.Take(lines).Select(static z => z.Message);
        if (detail is not null) expected = expected.Prepend(detail);
        if (lines < errors.Length) expected = expected.Append("There are more failures than are listed here");
        await ValidationErrors.Describe(detail, new Dictionary<string, ValidationError[]> { [""] = errors }).Should().BeEqualTo(string.Join('\n', expected));
    }

    [Test]
    public async Task Should_Cut_The_Failures_And_The_Detail_Of_Grpc_To_Their_Size()
    {
        ValidationNotices.Begin(new() { MaxFailuresSize = 600, MaxDetailSize = 300 });
        var errors = Enumerable.Range(0, 50).ToDictionary(static z => $"Stages[{z}]", static ValidationError[] (_) => [new("Größe", "zu groß")]);

        var failures = ValidationErrors.ToUtf8Json(errors)!;
        var detail = ValidationErrors.Describe("Not valid.", errors)!;

        await Convert.ToBase64String(failures).Length.Should().BeBetween(300, 600);
        using var list = JsonDocument.Parse(failures);
        await list.RootElement.EnumerateArray().Last().GetProperty("code").GetString().Should().BeEqualTo(ValidationLimits.MoreFailures);
        await Encoded(detail).Should().BeBetween(150, 300);
        await detail.Should().StartWith("Not valid.\nStages[0]: zu groß\n");
        await detail.Should().EndWith("\nThere are more failures than are listed here");
    }

    [Test]
    public async Task Should_Shorten_A_Long_Detail_And_Keep_Room_For_The_Errors()
    {
        ValidationNotices.Begin(new() { MaxDetailSize = 1024 });
        var detail = ValidationErrors.Describe(new string('\u0436', 200), new Dictionary<string, ValidationError[]> { ["Name"] = [new("NotEmpty", "Name must not be empty")] })!;

        await detail.Should().StartWith("\u0436\u0436");
        await detail.Should().EndWith("...\nName: Name must not be empty");
        await Encoded(detail).Should().BeBetween(480, 1024);
    }

    // The detail has 300 bytes, and each of the two lines 100 and three for the end of the line before it.
    [Test]
    [Arguments(506, 300, "")]
    [Arguments(505, 249, "...")]
    public async Task Should_Shorten_A_Long_Detail_Only_Where_The_Errors_Do_Not_Fit_Beside_It(int size, int length, string end)
    {
        ValidationNotices.Begin(new() { MaxDetailSize = size });
        ValidationError[] errors = [new("A", new('a', 100)), new("B", new('b', 100))];

        await ValidationErrors.Describe(new('x', 300), new Dictionary<string, ValidationError[]> { [""] = errors })
                              .Should().BeEqualTo($"{new string('x', length)}{end}\n{errors[0].Message}\n{errors[1].Message}");
    }

    // The application may have words of its own for it.
    [Test]
    [Arguments(60, true)]
    [Arguments(59, false)]
    public async Task Should_Say_That_There_Are_More_Failures_In_The_Words_Of_The_Application_Where_They_Fit(int size, bool fits)
    {
        ValidationNotices.Begin(new() { MaxDetailSize = size });
        var own = new string('z', 60);

        await ValidationErrors.Describe(null, new Dictionary<string, ValidationError[]> { [""] = [new(ValidationLimits.MoreFailures, own)] })
                              .Should().BeEqualTo(fits ? own : "There are more failures than are listed here");
    }

    [Test]
    public async Task Should_Shorten_A_Long_Detail_Without_Errors()
    {
        ValidationNotices.Begin(new() { MaxDetailSize = 300 });

        await ValidationErrors.Describe(new string('x', 100_000), null).Should().BeEqualTo(new string('x', 297) + "...");
        await ValidationErrors.Describe(new string('x', 300), null).Should().BeEqualTo(new string('x', 300));
        // Half of a letter is none: this one takes four bytes, twelve as they are sent.
        await ValidationErrors.Describe(string.Concat(Enumerable.Repeat("\U0001F680", 100)), null).Should().BeEqualTo(string.Concat(Enumerable.Repeat("\U0001F680", 24)) + "...");
    }

    [Test]
    public async Task Should_Leave_Out_An_Entry_That_Is_Too_Long_And_Not_Those_After_It()
    {
        ValidationNotices.Begin(new() { MaxFailuresSize = 1024 });
        var errors = new Dictionary<string, ValidationError[]> { ["Name"] = [new("Long", new string('x', 5000)), new("Short", "short")] };

        using var list = JsonDocument.Parse(ValidationErrors.ToUtf8Json(errors)!);

        await list.RootElement.EnumerateArray().Select(static z => z.GetProperty("code").GetString()).Should().BeEquivalentTo(["Short", "MoreFailures"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Say_That_The_Notices_Of_A_Rejected_Request_Were_Cut()
    {
        var result = await Validate(Of([.. Many(5, height: 9), new Crate { Weight = 20 }]), new() { MaxFailures = 3 });
        var notices = ValidationNotices.Begin();
        notices.Add(result);

        await result.IsInvalid.Should().BeTrue();
        await notices.ToList().Select(static z => z.Code + ":" + z.Severity).Should().BeEquivalentTo(["LessThan:Warning", "LessThan:Warning", "MoreFailures:Warning"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Have_No_Notices_Where_Only_Errors_Were_Cut()
    {
        var notices = ValidationNotices.Begin();
        notices.Add(await Validate(Of(Many(10, weight: 20)), new() { MaxFailures = 3 }));

        await notices.IsEmpty.Should().BeTrue();
        await notices.ToList().Count.Should().BeEqualTo(0);
    }

    [Test]
    public async Task Should_Have_No_More_Notices_Than_The_Limit()
    {
        var notices = ValidationNotices.Begin(new() { MaxFailures = 3 });
        foreach (var _ in new[] { 1, 2 })
        {
            notices.Add(new ValidationResult([new("Crew", "Many", "", ValidationSeverity.Warning), new("Name", "Long", "", ValidationSeverity.Warning)]));
        }

        await notices.ToList().Select(static z => z.Code).Should().BeEquivalentTo(["Many", "Long", "Many", "MoreFailures"], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(1)]
    [Arguments(int.MaxValue)]
    public async Task Should_Count_A_Sequence_Against_The_Largest_Limit(int min)
    {
        // Neither says how many items it has.
        var iterator = Enumerable.Range(0, 3).Where(static z => z >= 0);
        var set = new HashSet<int> { 1, 2, 3 };

        await Rule.Length(iterator, 1, int.MaxValue).Should().BeTrue();
        await Rule.Length(set, 1, int.MaxValue).Should().BeTrue();
        await Rule.MaxLength(iterator, int.MaxValue).Should().BeTrue();
        await Rule.MaxLength(set, int.MaxValue).Should().BeTrue();
        await Rule.Length(iterator, min, int.MaxValue).Should().BeEqualTo(min == 1);
        await Rule.Length(iterator, 1, 2).Should().BeFalse();
    }

    [Test]
    public async Task Should_Be_Equal_With_Equal_Failures_And_Arguments()
    {
        static ValidationResult Result(object max) => new([new("Name", "MaxLength", "too long", ValidationSeverity.Error, [new("Max", max), new("Name", "Name")])]);

        await Result(30).Should().BeEqualTo(Result(30));
        await Result(30).GetHashCode().Should().BeEqualTo(Result(30).GetHashCode());
        await ( Result(30) == Result(31) ).Should().BeFalse();
    }

    [Test]
    public async Task Should_Tell_Failures_Apart_That_Differ_In_One_Member()
    {
        var failure = new ValidationFailure("Name", "MaxLength", "too long", ValidationSeverity.Error, [new("Max", 30)]);
        ValidationFailure[] others =
        [
            failure with { Path = "Title" },
            failure with { Code = "Length" },
            failure with { Message = "too short" },
            failure with { Severity = ValidationSeverity.Warning },
            failure with { Arguments = [new("Min", 30)] },
            failure with { Arguments = [new("Max", 31)] },
            failure with { Arguments = [new("Max", null)] },
            failure with { Arguments = [new("Max", 30), new("Name", "Name")] },
            failure with { Arguments = [] },
        ];

        await failure.Equals(null).Should().BeFalse();
        foreach (var other in others)
        {
            await failure.Equals(other).Should().BeFalse();
            await failure.GetHashCode().Should().NotBeEqualTo(other.GetHashCode());
            await new ValidationResult([failure]).Equals(new([other])).Should().BeFalse();
            await new ValidationResult([failure]).GetHashCode().Should().NotBeEqualTo(new ValidationResult([other]).GetHashCode());
        }

        await ( failure with { Arguments = [] } ).Should().BeEqualTo(failure with { Arguments = default });
        await new ValidationResult([failure]).Equals(ValidationResult.Valid).Should().BeFalse();
        await new ValidationResult([failure]).GetHashCode().Should().NotBeEqualTo(ValidationResult.Valid.GetHashCode());
    }

    [Test]
    [Arguments("MaxFailures", 0)]
    [Arguments("MaxFailures", -1)]
    [Arguments("MaxPatternTime", 0)]
    [Arguments("MaxPatternTime", int.MaxValue)]
    [Arguments("MaxNoticesSize", 255)]
    [Arguments("MaxNoticesSize", 65537)]
    [Arguments("MaxFailuresSize", 0)]
    [Arguments("MaxDetailSize", 0)]
    public async Task Should_Refuse_A_Value_That_Makes_No_Sense_At_Startup(string option, int value)
    {
        await using var services = await Application(
            limits =>
            {
                switch (option)
                {
                    case "MaxFailures": limits.MaxFailures = value; break;
                    case "MaxPatternTime": limits.MaxPatternTime = TimeSpan.FromMilliseconds(value); break;
                    case "MaxNoticesSize": limits.MaxNoticesSize = value; break;
                    case "MaxFailuresSize": limits.MaxFailuresSize = value; break;
                    default: limits.MaxDetailSize = value; break;
                }
            }
        );

        // What a host calls when it starts.
        var refused = await Assert.That(async () => await services.GetRequiredService<IAsyncStartupValidator>().ValidateAsync(Cancellation)).Throws<OptionsValidationException>();
        await refused!.Message.Should().Contain("ValidationLimits." + option);
    }

    [Test]
    public async Task Should_Start_With_The_Defaults()
    {
        await using var services = await Application(static _ => { });

        await services.GetRequiredService<IAsyncStartupValidator>().ValidateAsync(Cancellation);
        await services.GetRequiredService<IOptions<ValidationLimits>>().Value.MaxFailures.Should().BeEqualTo(100);
    }

    // As gRPC sends a text.
    private static int Encoded(string text) => Encoding.UTF8.GetBytes(text).Sum(static z => z is >= 0x20 and <= 0x7E and not (byte)'%' ? 1 : 3);

    private static async Task<ServiceProvider> Application(Action<ValidationLimits> configure)
    {
        var services = new ServiceCollection().Configure(configure);
        new ValidationLimitsJoint().Register(await DovetailContext.FromAsync(DovetailContextBuilder.Create([], new Dictionary<object, object>(), [])), services);
        return services.BuildServiceProvider(true);
    }
}

internal static partial class Turkish
{
    [GeneratedRegex("^FILE$", RegexOptions.IgnoreCase, "tr-TR")]
    internal static partial Regex Options();

    [GeneratedRegex("^(?m-i:)(?mi)FILE$", RegexOptions.None, "tr-TR")]
    internal static partial Regex Inline();

    [GeneratedRegex("^(a+)+$", RegexOptions.IgnoreCase, "tr-TR")]
    internal static partial Regex Backtracks();
}

internal sealed class CountingMessages : IValidationMessageProvider
{
    public int Count { get; set; }

    public string? GetTemplate(string code, string defaultTemplate)
    {
        Count++;
        return null;
    }
}
