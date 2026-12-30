namespace Validation.Analyzers.Tests;

public class FunctionValidatorGeneratorTests
{
    [Test]
    public async Task Should_Write_The_Rules_Of_A_Function_Into_Its_Type()
    {
        var result = await TestBuilder.Generate(
            """
            using System;
            using System.Collections.Generic;
            using System.Text.RegularExpressions;
            using Rocket.Surgery.LaunchPad.Validation;
            using Rocket.Surgery.LaunchPad.Validation.Rules;

            namespace Sample.Operations
            {
                using Sample.Services;

                public enum Kind { Cargo, Crewed }

                public sealed record Engine(string Name, double Thrust);

                public static partial class BuildLauncher
                {
                    [Validate]
                    public sealed record Request
                    {
                        [NotEmpty]
                        public string Name { get; init; } = "";
                        public string? Serial { get; init; }
                        public Kind Kind { get; init; }
                        public int? Seats { get; init; }
                        public DateOnly Built { get; init; }
                        public DateOnly? Launched { get; init; }
                        public IReadOnlyList<Engine> Engines { get; init; } = [];
                        public string[] Tags { get; init; } = [];
                        public int Budget { get; init; }
                        public int Spent { get; init; }
                    }

                    private static readonly Regex SerialPattern = new("^[A-Z]{2}-[0-9]+$");

                    private static bool IsRound(int value) => value % 10 == 0;

                    private static void Validate(IValidationBuilder<Request> v, ICatalog catalog, TimeProvider time)
                    {
                        v.Ensure(x => x.Name).MaxLength(10).WithMessage("{Name} is over {Max}").WithCode("TooLong").Matches("^[A-Z]", RegexOptions.IgnoreCase).StopOnFailure();
                        v.Ensure(x => x.Serial).NotNull().Matches(SerialPattern).WithSeverity(ValidationSeverity.Warning);
                        v.Ensure(x => x.Seats).NotNull().InclusiveBetween(1, 7).When(x => x.Kind == Kind.Crewed);
                        v.Ensure(x => x.Seats).Null().Unless(x => x.Kind == Kind.Crewed).WithName("Seat count");
                        v.Ensure(x => x.Built).LessThanOrEqualTo(_ => DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime));
                        v.Ensure(x => x.Launched).GreaterThanOrEqualTo(x => x.Built);
                        v.Ensure(x => x.Budget).Must(IsRound).Must((request, budget) => budget >= request.Spent).WithCode("Overspent");
                        v.EnsureEach(x => x.Tags).NotEmpty().MaxLength(5);
                        v.EnsureEach(
                            x => x.Engines,
                            engine =>
                            {
                                engine.Ensure(x => x.Thrust).GreaterThan(0);
                                engine.Ensure(x => x.Name).Must(name =>
                                {
                                    return catalog.IsKnown(name);
                                });
                            }
                        );
                        v.When(
                            x => x.Kind == Kind.Cargo,
                            cargo =>
                            {
                                cargo.Ensure(x => x.Engines).MinLength(1);
                                cargo.Ensure(x => x).Must(x => x.Spent <= x.Budget * 2).WithCode("WayOverspent");
                            }
                        );
                    }
                }
            }

            namespace Sample.Services
            {
                public interface ICatalog
                {
                    bool IsKnown(string name);
                }
            }
            """,
            true
        );

        await result.ShouldCompileCleanly();
        await Verify(result);
    }

    [Test]
    public async Task Should_Write_An_Asynchronous_Validator_For_A_Class_With_A_Rule_That_Waits()
    {
        var result = await TestBuilder.Generate(
            """
            using System.Threading;
            using System.Threading.Tasks;
            using Rocket.Surgery.LaunchPad.Validation;
            using Rocket.Surgery.LaunchPad.Validation.Rules;

            namespace Sample;

            internal interface ICatalog
            {
                ValueTask<bool> IsFree(string serial, CancellationToken cancellationToken);
            }

            public sealed record Booking(string Serial, string? Pad);

            internal sealed partial class BookingValidator(ICatalog catalog) : IValidatorDefinition<Booking>
            {
                public void Validate(IValidationBuilder<Booking> v)
                {
                    v.Ensure(x => x.Serial).NotEmpty().MustAsync(catalog.IsFree).WithCode("Taken").StopOnFailure();
                    v.Ensure(x => x.Serial).MustAsync(async (serial, ct) => await catalog.IsFree(serial, ct)).When(x => x.Pad is not null);
                    v.Ensure(x => x.Pad).NotEmpty();
                }
            }

            // Validated by attributes, and asynchronous because a member of it is.
            [Validate]
            public sealed record Manifest([NotEmpty] string Name, [ValidateNested] Booking Booking, [ValidateNested] Booking[] Others);

            public sealed class Schedule
            {
                public Manifest? Manifest { get; set; }
            }

            public static partial class Scheduling
            {
                // Two functions for one type merge; this one takes the cancellation token.
                private static void Validate(IValidationBuilder<Schedule> v) => v.Ensure(x => x.Manifest).NotNull().ValidateNested();

                private static void Validate(IValidationBuilder<Schedule> v, CancellationToken cancellationToken) =>
                    v.Ensure(x => x).Must(_ => !cancellationToken.IsCancellationRequested);
            }
            """,
            true
        );

        await result.ShouldCompileCleanly();
        await Verify(result);
    }

    // Whose validator is LaunchPad's own, and runs the event's.
    [Test]
    public async Task Should_Report_Rules_For_The_Request_Of_A_Received_Event()
    {
        var result = await TestBuilder.Generate(
            """
            using Rocket.Surgery.LaunchPad.Validation;
            using Rocket.Surgery.LaunchPad.Validation.Rules;

            namespace Rocket.Surgery.LaunchPad.Events
            {
                public interface IReceivedEvent { string Id { get; } }
            }

            public static partial class OnLaunched
            {
                public sealed record Message(string Id, string Pad) : Rocket.Surgery.LaunchPad.Events.IReceivedEvent;

                private static void Validate(IValidationBuilder<Message> v) => v.Ensure(x => x.Pad).NotEmpty();
            }
            """
        );

        await result.FinalDiagnostics.Where(static z => z.Id.StartsWith("LPAD", StringComparison.Ordinal)).Select(static z => $"{z.Id}: {z.GetMessage()}")
                    .Should().BeEquivalentTo(["LPAD3110: Validate declares rules for 'Message', which is the request of a received event; declare them for the event itself"]);
    }

    [Test]
    public async Task Should_Report_What_It_Cannot_Read()
    {
        var result = await TestBuilder.Generate(
            """
            using System.Collections.Generic;
            using Rocket.Surgery.LaunchPad.Validation;
            using Rocket.Surgery.LaunchPad.Validation.Rules;

            public interface INamed { string Name { get; } }

            public sealed record Engine(string Name);

            public sealed record Launcher(string Name, Engine Engine, int Count) : INamed;

            public static class NotPartial
            {
                private static void Validate(IValidationBuilder<Launcher> v) => v.Ensure(x => x.Name).NotEmpty();
            }

            public partial class Instance
            {
                private void Validate(IValidationBuilder<Launcher> v) => v.Ensure(x => x.Name).NotEmpty();
            }

            public static partial class Targets
            {
                private static void Validate(IValidationBuilder<INamed> v) => v.Ensure(x => x.Name).NotEmpty();
                private static void Validate(IValidationBuilder<List<int>> v) => v.Ensure(x => x.Count).GreaterThan(0);
            }

            public static partial class Bodies
            {
                private static void Validate(IValidationBuilder<Launcher> v, string prefix)
                {
                    var limit = 3;
                    if (limit > 2) v.Ensure(x => x.Name).NotEmpty();
                    System.Console.WriteLine("never runs");
                    v.Ensure(x => x.Engine.Name).NotEmpty();
                    v.Ensure(x => x.Name).WithMessage("no rule before it");
                    v.Ensure(x => x.Name).NotEmpty().WithMessage(prefix + " is required");
                    v.Ensure(x => x.Name).Matches(prefix);
                    v.Ensure(x => x.Name).Trimmed();
                    v.Ensure(x => x.Engine).ValidateNested().When(x => x.Count > 0);
                    v.Include<Engine>();
                    v.Ensure(x => x.Count).GreaterThan(0);
                }

                private static IMemberRules<T, string> Trimmed<T>(this IMemberRules<T, string> rules) => rules;
            }
            """
        );

        await Verify(result);
    }
}
