using System.Collections.Immutable;
using System.Reflection;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using Rocket.Surgery.LaunchPad.Analyzers.Eventing;
using Rocket.Surgery.LaunchPad.Analyzers.Eventing.EntityFramework;
using Rocket.Surgery.LaunchPad.Analyzers.Hosts;
using Rocket.Surgery.LaunchPad.Analyzers.Json;
using Rocket.Surgery.LaunchPad.Analyzers.Validation;
using Rocket.Surgery.LaunchPad.Primitives.Analyzers;
using Rocket.Surgery.LaunchPad.Primitives.Analyzers.CodeFixes;

namespace Generators.Core.Tests;

/// <summary>
///     Every code fix of LaunchPad and of Primitives that offers fix all, which is the only way <c>dotnet format</c> applies one. Roslyn makes each
///     fix on the file as it was and merges the changes, so two that touch the same text can drop or repeat something; the diagnostics of a case
///     are as close together as code is written: on one member, or on members that follow each other. A fix that isn't in <see cref="Table" /> fails <see cref="Should_Cover_Every_Fix_All" />.
/// </summary>
public class FixAllTests
{
    private static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.Preview, preprocessorSymbols: ["NET7_0_OR_GREATER"]);

    /// <summary>A file with several diagnostics of one fix.</summary>
    /// <param name="Fix">The code fix.</param>
    /// <param name="Id">The diagnostic.</param>
    /// <param name="Count">How often the file has it.</param>
    /// <param name="Title">The action whose fix all is applied.</param>
    /// <param name="Source">The file.</param>
    /// <param name="Expected">The file after it.</param>
    public sealed record Case(Type Fix, string Id, int Count, string Title, string Source, string Expected)
    {
        /// <summary>Another file of the project.</summary>
        public string Other { get; init; } = "";

        /// <inheritdoc />
        public override string ToString() => $"{Fix.Name} {Id} {Title}";
    }

    private const string Requests = """
        #nullable enable
        namespace Sample
        {
            public record RocketModel(string Id);
            public record GetRocket(string Id) : Keryx.IRequest<RocketModel>;
            [Rocket.Surgery.LaunchPad.Events.Event] public partial record CountdownHeld(string Reason);
            [Rocket.Surgery.LaunchPad.Events.Event] public partial record RocketLaunched(string Rocket);
            public class LaunchContext(Microsoft.EntityFrameworkCore.DbContextOptions<LaunchContext> options) : Microsoft.EntityFrameworkCore.DbContext(options);

            [System.Text.Json.Serialization.JsonSerializable(typeof(RocketModel))]
            [System.Text.Json.Serialization.JsonSerializable(typeof(GetRocket))]
            public abstract class RocketsJsonContext() : System.Text.Json.Serialization.JsonSerializerContext(null);
        }

        namespace First { [Rocket.Surgery.LaunchPad.Events.Event] public partial record Held; }
        namespace Second { [Rocket.Surgery.LaunchPad.Events.Event(Name = "second.held")] public partial record Held; }

        // What the template of Foundation writes into an application.
        namespace Rocket.Surgery.LaunchPad.EntityFramework
        {
            internal sealed class JointDbContextOptionsBuilder<TContext>(string[] args) : Microsoft.EntityFrameworkCore.DbContextOptionsBuilder<TContext> where TContext : Microsoft.EntityFrameworkCore.DbContext
            {
                public string[] Arguments { get; } = args;
            }
        }
        """;

    /// <summary>The code fixes, each with files that need it more than once.</summary>
    public static readonly Case[] Table =
        [
            new(
                typeof(MakeHostPartialCodeFix),
                "LPAD1010",
                3,
                "Make the operation host static partial",
                """
                using Rocket.Surgery.LaunchPad.Api;
                using Sample;
                [Operation<GetRocket>(Route = "one")] class FirstEndpoints; [Operation<GetRocket>(Route = "two")] public class SecondEndpoints;
                [Operation<GetRocket>(Route = "three")] public partial class ThirdEndpoints;
                """,
                """
                using Rocket.Surgery.LaunchPad.Api;
                using Sample;
                [Operation<GetRocket>(Route = "one")] static partial class FirstEndpoints; [Operation<GetRocket>(Route = "two")] public static partial class SecondEndpoints;
                [Operation<GetRocket>(Route = "three")] public static partial class ThirdEndpoints;
                """
            ) { Other = Requests },
            new(
                typeof(MakeEventHostPartialCodeFix),
                "LPAD4001",
                2,
                "Make the event host static partial",
                """
                using Rocket.Surgery.LaunchPad.Events;
                using Sample;

                namespace Sample.Host;

                [EventHost(EventTransport.SignalR)] [Sends<CountdownHeld>] class FirstEvents; [EventHost(EventTransport.SignalR, Group = "second")] [Sends<RocketLaunched>] public class SecondEvents;
                """,
                """
                using Rocket.Surgery.LaunchPad.Events;
                using Sample;

                namespace Sample.Host;

                [EventHost(EventTransport.SignalR)] [Sends<CountdownHeld>] static partial class FirstEvents; [EventHost(EventTransport.SignalR, Group = "second")] [Sends<RocketLaunched>] public static partial class SecondEvents;
                """
            ) { Other = Requests },
            // Two events want the type around them to be partial.
            new(
                typeof(MakeEventPartialCodeFix),
                "LPAD4013",
                4,
                "Make the event partial",
                """
                using Rocket.Surgery.LaunchPad.Events;
                namespace Sample.Host;

                // Above the first.
                [Event] record First; [Event] public readonly record struct Second;
                /// <summary>Around two.</summary>
                static class Around { [Event] internal sealed record Third; [Event] public partial record Fourth; }
                """,
                """
                using Rocket.Surgery.LaunchPad.Events;
                namespace Sample.Host;

                // Above the first.
                [Event] partial record First; [Event] public readonly partial record struct Second;
                /// <summary>Around two.</summary>
                static partial class Around { [Event] internal sealed partial record Third; [Event] public partial record Fourth; }
                """
            ),
            new(
                typeof(ReceivedRequestCodeFix),
                "LPAD4036",
                2,
                "Add the request of RocketLaunched",
                """
                using Rocket.Surgery.LaunchPad.Events;
                using Sample;

                namespace Sample.Host;

                [EventHost(EventTransport.AzureServiceBus, Subscription = "crew")]
                [Receives<RocketLaunched>]
                public static partial class CrewEvents;

                [EventHost(EventTransport.AzureServiceBus, Subscription = "pad")]
                [Receives<RocketLaunched>]
                public static partial class PadEvents;
                """,
                """
                using Rocket.Surgery.LaunchPad.Events;
                using Sample;

                namespace Sample.Host;

                [EventHost(EventTransport.AzureServiceBus, Subscription = "crew")]
                [Receives<RocketLaunched>]
                public static partial class CrewEvents;

                public static partial class OnRocketLaunched
                {
                    public sealed record Message(RocketLaunched Event) : Received<RocketLaunched>(Event);
                }

                [EventHost(EventTransport.AzureServiceBus, Subscription = "pad")]
                [Receives<RocketLaunched>]
                public static partial class PadEvents;
                """
            ) { Other = Requests },
            new(
                typeof(ReceivedRequestCodeFix),
                "LPAD4036",
                4,
                "Add the request of RocketLaunched",
                """
                using Rocket.Surgery.LaunchPad.Events;
                using Sample;

                namespace Sample.Host;

                [EventHost(EventTransport.AzureServiceBus, Subscription = "crew")]
                [Receives<RocketLaunched>] [Receives<CountdownHeld>] [Receives<First.Held>] [Receives<Second.Held>]
                public static partial class CrewEvents;
                """,
                """
                using Rocket.Surgery.LaunchPad.Events;
                using Sample;

                namespace Sample.Host;

                [EventHost(EventTransport.AzureServiceBus, Subscription = "crew")]
                [Receives<RocketLaunched>] [Receives<CountdownHeld>] [Receives<First.Held>] [Receives<Second.Held>]
                public static partial class CrewEvents;

                public static partial class OnRocketLaunched
                {
                    public sealed record Message(RocketLaunched Event) : Received<RocketLaunched>(Event);
                }

                public static partial class OnCountdownHeld
                {
                    public sealed record Message(CountdownHeld Event) : Received<CountdownHeld>(Event);
                }

                public static partial class OnHeld
                {
                    public sealed record Message(First.Held Event) : Received<First.Held>(Event);
                }

                public static partial class OnHeld2
                {
                    public sealed record Message(Second.Held Event) : Received<Second.Held>(Event);
                }

                """
            ) { Other = Requests },
            new(
                typeof(ApplyJointsInFactoryCodeFix),
                "LPAD5001",
                2,
                "Apply the application's joints in the design-time factory",
                """
                using Microsoft.EntityFrameworkCore;
                using Microsoft.EntityFrameworkCore.Design;
                using Rocket.Surgery.LaunchPad.Events;

                namespace Sample;

                public class LaunchFactory : IDesignTimeDbContextFactory<LaunchContext>
                {
                    public LaunchContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<LaunchContext>().Options);
                }
                public class CrewFactory : IDesignTimeDbContextFactory<LaunchContext>
                {
                    public LaunchContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<LaunchContext>().Options);
                }

                [EventHost(EventTransport.AzureServiceBus)]
                [Sends<CountdownHeld>]
                public static partial class LaunchEvents;
                """,
                """
                using Microsoft.EntityFrameworkCore;
                using Microsoft.EntityFrameworkCore.Design;
                using Rocket.Surgery.LaunchPad.Events;
                using Rocket.Surgery.LaunchPad.EntityFramework;

                namespace Sample;

                public class LaunchFactory : IDesignTimeDbContextFactory<LaunchContext>
                {
                    public LaunchContext CreateDbContext(string[] args) => new(new JointDbContextOptionsBuilder<LaunchContext>(args).Options);
                }
                public class CrewFactory : IDesignTimeDbContextFactory<LaunchContext>
                {
                    public LaunchContext CreateDbContext(string[] args) => new(new JointDbContextOptionsBuilder<LaunchContext>(args).Options);
                }

                [EventHost(EventTransport.AzureServiceBus)]
                [Sends<CountdownHeld>]
                public static partial class LaunchEvents;
                """
            ) { Other = Requests },
            new(
                typeof(AddOutboxToModelCodeFix),
                "LPAD5001",
                2,
                "Add the outbox to the model of the DbContext",
                """
                using Microsoft.EntityFrameworkCore;
                using Microsoft.EntityFrameworkCore.Design;
                using Rocket.Surgery.LaunchPad.Events;

                namespace Sample;

                public class LaunchFactory : IDesignTimeDbContextFactory<PadContext>
                {
                    public PadContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<PadContext>().Options);
                }
                public class CrewFactory : IDesignTimeDbContextFactory<PadContext>
                {
                    public PadContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<PadContext>().Options);
                }

                public class PadContext(DbContextOptions<PadContext> options) : DbContext(options);

                [EventHost(EventTransport.AzureServiceBus)]
                [Sends<CountdownHeld>]
                public static partial class LaunchEvents;
                """,
                """
                using Microsoft.EntityFrameworkCore;
                using Microsoft.EntityFrameworkCore.Design;
                using Rocket.Surgery.LaunchPad.Events;
                using Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework;

                namespace Sample;

                public class LaunchFactory : IDesignTimeDbContextFactory<PadContext>
                {
                    public PadContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<PadContext>().Options);
                }
                public class CrewFactory : IDesignTimeDbContextFactory<PadContext>
                {
                    public PadContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<PadContext>().Options);
                }

                public class PadContext(DbContextOptions<PadContext> options) : DbContext(options)
                {
                    protected override void OnModelCreating(ModelBuilder modelBuilder)
                    {
                        base.OnModelCreating(modelBuilder);
                        modelBuilder.AddLaunchPadEvents();
                    }
                }

                [EventHost(EventTransport.AzureServiceBus)]
                [Sends<CountdownHeld>]
                public static partial class LaunchEvents;
                """
            ) { Other = "namespace Sample; [Rocket.Surgery.LaunchPad.Events.Event] public partial record CountdownHeld(string Reason);" },
            new(
                typeof(ValidateCodeFix),
                "LPAD3002",
                3,
                "Add [Validate]",
                """
                using Rocket.Surgery.LaunchPad.Validation.Rules;

                namespace Sample;

                public partial record Rocket([property: NotEmpty] string Name)
                {
                    public partial record Stage([property: NotEmpty] string Name);
                    // The pads.
                    public partial record Pad([property: NotEmpty] string Name);
                }
                """,
                """
                using Rocket.Surgery.LaunchPad.Validation.Rules;

                namespace Sample;

                [Validate]
                public partial record Rocket([property: NotEmpty] string Name)
                {
                    [Validate]
                    public partial record Stage([property: NotEmpty] string Name);
                    // The pads.
                    [Validate]
                    public partial record Pad([property: NotEmpty] string Name);
                }
                """
            ),
            new(
                typeof(NestedValidationCodeFix),
                "LPAD3001",
                4,
                "Add [ValidateNested]",
                """
                using Rocket.Surgery.LaunchPad.Validation.Rules;

                namespace Sample;

                [Validate] public partial record Pad([property: NotEmpty] string Name);
                [Validate] public partial record Rocket([property: NotEmpty] string Name, Pad From, Pad To)
                {
                    public Pad Spare { get; init; } = To;
                    public Pad Other { get; init; } = To;
                }
                """,
                """
                using Rocket.Surgery.LaunchPad.Validation.Rules;

                namespace Sample;

                [Validate] public partial record Pad([property: NotEmpty] string Name);
                [Validate] public partial record Rocket([property: NotEmpty] string Name, [ValidateNested] Pad From, [ValidateNested] Pad To)
                {
                    [ValidateNested]
                    public Pad Spare { get; init; } = To;
                    [ValidateNested]
                    public Pad Other { get; init; } = To;
                }
                """
            ),
            new(
                typeof(NestedValidationCodeFix),
                "LPAD3001",
                2,
                "Add [SkipValidation]",
                """
                using Rocket.Surgery.LaunchPad.Validation.Rules;

                namespace Sample;

                [Validate] public partial record Pad([property: NotEmpty] string Name);
                [Validate] public partial record Rocket([property: NotEmpty] string Name, Pad From, Pad To);
                """,
                """
                using Rocket.Surgery.LaunchPad.Validation.Rules;

                namespace Sample;

                [Validate] public partial record Pad([property: NotEmpty] string Name);
                [Validate] public partial record Rocket([property: NotEmpty] string Name, [SkipValidation] Pad From, [SkipValidation] Pad To);
                """
            ),
            new(
                typeof(RemoveNormalizationCodeFix),
                "LPAD2005",
                2,
                "Remove [UpperCase]",
                """
                using Rocket.Surgery.LaunchPad.Primitives;

                namespace Sample;

                [StringPrimitive, NotEmpty, LowerCase, UpperCase] public readonly partial record struct Code;
                [StringPrimitive, NotEmpty] [UpperCase] [LowerCase] public readonly partial record struct Name;
                """,
                """
                using Rocket.Surgery.LaunchPad.Primitives;

                namespace Sample;

                [StringPrimitive, NotEmpty, LowerCase] public readonly partial record struct Code;
                [StringPrimitive, NotEmpty] [LowerCase] public readonly partial record struct Name;
                """
            ),
            new(
                typeof(MakeConstructorPrivateCodeFix),
                "LPAD2012",
                2,
                "Make the constructor private",
                """
                using Rocket.Surgery.LaunchPad.Primitives;

                namespace Sample;

                [ValueObject]
                public sealed partial record Address
                {
                    private Address() => City = "";
                    public Address(string city) => City = city;
                    public Address(string city, int number) : this(city + number) { }
                    public string City { get; init; }
                }
                """,
                """
                using Rocket.Surgery.LaunchPad.Primitives;

                namespace Sample;

                [ValueObject]
                public sealed partial record Address
                {
                    private Address() => City = "";
                    private Address(string city) => City = city;
                    private Address(string city, int number) : this(city + number) { }
                    public string City { get; init; }
                }
                """
            ),
            new(
                typeof(AddNotEmptyCodeFix),
                "LPAD2009",
                2,
                "Add [NotEmpty]",
                """
                using Rocket.Surgery.LaunchPad.Primitives;

                namespace Sample;

                [StringPrimitive] public readonly partial record struct Code; [StringPrimitive]
                public readonly partial record struct Name;
                """,
                """
                using Rocket.Surgery.LaunchPad.Primitives;

                namespace Sample;

                [StringPrimitive][NotEmpty] public readonly partial record struct Code; [StringPrimitive]
                [NotEmpty]
                public readonly partial record struct Name;
                """
            ),
            new(
                typeof(UseInitCodeFix),
                "LPAD2008",
                3,
                "Use 'init' instead of 'set'",
                """
                using Rocket.Surgery.LaunchPad.Primitives;

                namespace Sample;

                [ValueObject]
                public sealed partial record Address
                {
                    public required string City { get; set; } public required string Street { get; set; }
                    public required string Country { get; set; }
                }
                """,
                """
                using Rocket.Surgery.LaunchPad.Primitives;

                namespace Sample;

                [ValueObject]
                public sealed partial record Address
                {
                    public required string City { get; init; } public required string Street { get; init; }
                    public required string Country { get; init; }
                }
                """
            ),
            new(
                typeof(AddDocumentationCodeFix),
                "LPAD2015",
                4,
                "Add XML documentation",
                """
                using Rocket.Surgery.LaunchPad.Primitives;

                namespace Sample;

                [ValueObject]
                public sealed partial record Address
                {
                    public required string City { get; init; }
                    public required string Street { get; init; }
                    public bool IsShort() => true;
                    // The country.
                    public required string Country { get; init; }
                }
                """,
                """
                using Rocket.Surgery.LaunchPad.Primitives;

                namespace Sample;

                [ValueObject]
                public sealed partial record Address
                {
                    /// <summary>
                    /// Gets the City.
                    /// </summary>
                    public required string City { get; init; }
                    /// <summary>
                    /// Gets the Street.
                    /// </summary>
                    public required string Street { get; init; }
                    /// <summary>
                    /// IsShort.
                    /// </summary>
                    public bool IsShort() => true;
                    // The country.
                    /// <summary>
                    /// Gets the Country.
                    /// </summary>
                    public required string Country { get; init; }
                }
                """
            ),
            new(
                typeof(UseValueCodeFix),
                "LPAD2010",
                3,
                "Compare with the domain primitive's Value",
                """
                using Rocket.Surgery.LaunchPad.Primitives;

                namespace Sample;

                [StringPrimitive, NotEmpty] public readonly partial record struct Code;

                public static class Codes
                {
                    public static bool Known(Code a, Code b) => a == "one" || "two" == b || ( a == "three" ) == true;
                }
                """,
                """
                using Rocket.Surgery.LaunchPad.Primitives;

                namespace Sample;

                [StringPrimitive, NotEmpty] public readonly partial record struct Code;

                public static class Codes
                {
                    public static bool Known(Code a, Code b) => a.Value == "one" || "two" == b.Value || ( a.Value == "three" ) == true;
                }
                """
            ),
            new(
                typeof(UseValueCodeFix),
                "LPAD2011",
                3,
                "Use the domain primitive's Value",
                """
                using Rocket.Surgery.LaunchPad.Primitives;

                namespace Sample;

                [StringPrimitive, NotEmpty] public readonly partial record struct Code;

                public static class Codes
                {
                    public static string Join(Code a, Code b)
                    {
                        string first = a, second = b;
                        first = b;
                        return first + second;
                    }
                }
                """,
                """
                using Rocket.Surgery.LaunchPad.Primitives;

                namespace Sample;

                [StringPrimitive, NotEmpty] public readonly partial record struct Code;

                public static class Codes
                {
                    public static string Join(Code a, Code b)
                    {
                        string first = a.Value, second = b.Value;
                        first = b.Value;
                        return first + second;
                    }
                }
                """
            ),
            new(
                typeof(DeclarationCodeFix),
                "LPAD2001",
                2,
                "Make the domain primitive partial",
                """
                using Rocket.Surgery.LaunchPad.Primitives;

                namespace Sample;

                public static partial class Codes
                {
                    [StringPrimitive, NotEmpty] public readonly record struct First; [StringPrimitive, NotEmpty] public sealed record Second;
                }
                """,
                """
                using Rocket.Surgery.LaunchPad.Primitives;

                namespace Sample;

                public static partial class Codes
                {
                    [StringPrimitive, NotEmpty] public readonly partial record struct First; [StringPrimitive, NotEmpty] public sealed partial record Second;
                }
                """
            ),
            new(
                typeof(DeclarationCodeFix),
                "LPAD2001",
                2,
                "Make the containing type partial",
                """
                using Rocket.Surgery.LaunchPad.Primitives;

                namespace Sample;

                public static class Codes
                {
                    public static class Inner
                    {
                        [StringPrimitive, NotEmpty] public readonly partial record struct First;
                    }
                }
                """,
                """
                using Rocket.Surgery.LaunchPad.Primitives;

                namespace Sample;

                public static partial class Codes
                {
                    public static partial class Inner
                    {
                        [StringPrimitive, NotEmpty] public readonly partial record struct First;
                    }
                }
                """
            ),
            new(
                typeof(DeclarationCodeFix),
                "LPAD2002",
                2,
                "Make the domain primitive readonly",
                """
                using Rocket.Surgery.LaunchPad.Primitives;

                namespace Sample;

                [StringPrimitive, NotEmpty] public partial record struct First; [StringPrimitive, NotEmpty] partial record struct Second;
                """,
                """
                using Rocket.Surgery.LaunchPad.Primitives;

                namespace Sample;

                [StringPrimitive, NotEmpty] public readonly partial record struct First; [StringPrimitive, NotEmpty] readonly partial record struct Second;
                """
            ),
            new(
                typeof(DeclarationCodeFix),
                "LPAD2003",
                2,
                "Convert to a readonly partial record struct",
                """
                using Rocket.Surgery.LaunchPad.Primitives;

                namespace Sample;

                [StringPrimitive, NotEmpty] public struct First; [StringPrimitive, NotEmpty] public partial class Second;
                partial class Second;
                """,
                """
                using Rocket.Surgery.LaunchPad.Primitives;

                namespace Sample;

                [StringPrimitive, NotEmpty] public readonly partial record struct First; [StringPrimitive, NotEmpty] public readonly partial record struct Second;
                partial record struct Second;
                """
            ),
            new(
                typeof(DeclarationCodeFix),
                "LPAD2019",
                2,
                "Make the domain primitive sealed",
                """
                using Rocket.Surgery.LaunchPad.Primitives;

                namespace Sample;

                [StringPrimitive, NotEmpty] public partial record First; [StringPrimitive, NotEmpty] public partial record Second;
                abstract partial record Second;
                """,
                """
                using Rocket.Surgery.LaunchPad.Primitives;

                namespace Sample;

                [StringPrimitive, NotEmpty] public sealed partial record First; [StringPrimitive, NotEmpty] public sealed partial record Second;
                partial record Second;
                """
            ),
            new(
                typeof(DeclarationCodeFix),
                "LPAD2019",
                2,
                "Make the smart enum closed",
                """
                using Rocket.Surgery.LaunchPad.Primitives;

                namespace Sample;

                [SmartEnum<int>]
                public partial class Level { public static readonly Level Low = new(1); public static readonly Level High = new(2); }
                [SmartEnum<int>]
                public sealed partial class Size { public static readonly Size Small = new Size(1); }
                partial class Size { public static readonly Size Large = new(2); }
                """,
                """
                using Rocket.Surgery.LaunchPad.Primitives;

                namespace Sample;

                [SmartEnum<int>]
                public closed partial class Level { public static readonly Level Low = new Low_(1); public static readonly Level High = new High_(2); }
                [SmartEnum<int>]
                public closed partial class Size { public static readonly Size Small = new Small_(1); }
                partial class Size { public static readonly Size Large = new Large_(2); }
                """
            ),
            new(
                typeof(AddJsonSerializableCodeFix),
                "LPAD1030",
                2,
                "Add [JsonSerializable(typeof(Sample.RocketModel))] to RocketsJsonContext",
                """
                using Microsoft.AspNetCore.Builder;
                using System.Text.Json.Serialization;

                namespace Sample;

                public record RocketModel(string Id);
                public record PadModel(string Id);

                public static class Endpoints
                {
                    public static void Map(WebApplication app)
                    {
                        app.MapGet("/rocket", () => new RocketModel("1")); app.MapGet("/pad", () => new PadModel("1"));
                    }
                }

                [JsonSerializable(typeof(string))]
                public abstract partial class RocketsJsonContext() : JsonSerializerContext(null);
                """,
                """
                using Microsoft.AspNetCore.Builder;
                using System.Text.Json.Serialization;

                namespace Sample;

                public record RocketModel(string Id);
                public record PadModel(string Id);

                public static class Endpoints
                {
                    public static void Map(WebApplication app)
                    {
                        app.MapGet("/rocket", () => new RocketModel("1")); app.MapGet("/pad", () => new PadModel("1"));
                    }
                }

                [JsonSerializable(typeof(string))]
                [JsonSerializable(typeof(RocketModel), TypeInfoPropertyName = "RocketModel")]
                [JsonSerializable(typeof(PadModel), TypeInfoPropertyName = "PadModel")]
                public abstract partial class RocketsJsonContext() : JsonSerializerContext(null);
                """
            ),
        ];

    public static IEnumerable<Func<Case>> Cases() => Table.Select(z => (Func<Case>)( () => z ));

    [Test]
    public async Task Should_Cover_Every_Fix_All()
    {
        var fixes = Exported<ExportCodeFixProviderAttribute>().Where(z => ( (CodeFixProvider)Activator.CreateInstance(z)! ).GetFixAllProvider() is { });

        await fixes.Select(z => z.Name).Should().BeEquivalentTo(Table.Select(z => z.Fix.Name).Distinct());
    }

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Should_Fix_All(Case test)
    {
        var cancellationToken = TestContext.Current!.Execution.CancellationToken;
        var fix = (CodeFixProvider)Activator.CreateInstance(test.Fix)!;
        var project = Project(test);
        var reported = await Report(project, cancellationToken);
        var fixable = reported.Where(z => z.Id == test.Id && z.Location.SourceTree?.FilePath == Input).ToImmutableArray();
        await fixable.Length.Should().BeEqualTo(test.Count);

        // As dotnet format does, for the whole solution.
        var document = project.Documents.Single(z => z.Name == Input);
        var context = new FixAllContext(document, fix, FixAllScope.Solution, await Key(fix, document, fixable, test.Title, cancellationToken), [test.Id], new Reported(fixable), cancellationToken);
        var action = await fix.GetFixAllProvider()!.GetFixAsync(context);
        var operations = await action!.GetOperationsAsync(cancellationToken);
        var changed = operations.OfType<ApplyChangesOperation>().Single().ChangedSolution.GetProject(project.Id)!;

        await ( await changed.GetDocument(document.Id)!.GetTextAsync(cancellationToken) ).ToString().Should().BeEqualTo(test.Expected);
        // Nothing is left to fix, and what the generators write for the fixed code compiles with it.
        var compilation = ( await changed.GetCompilationAsync(cancellationToken) )!;
        var generated = new List<SyntaxTree>();
        foreach (var written in await changed.GetSourceGeneratedDocumentsAsync(cancellationToken)) generated.Add(( await written.GetSyntaxTreeAsync(cancellationToken) )!);
        CompilerDiagnostics.AssertCompiles(compilation.RemoveSyntaxTrees(generated), compilation, [], cancellationToken);
        var left = await Report(changed, cancellationToken);
        await left.Where(z => z.Id == test.Id && z.Location.SourceTree?.FilePath == Input).Should().BeEmpty();
    }

    // For a solution, the request of a referenced project is enough: a second one of the event is LPAD4037.
    [Test]
    [Arguments(FixAllScope.Document, "\n")]
    [Arguments(FixAllScope.Project, "\n")]
    [Arguments(FixAllScope.Solution, "\n")]
    [Arguments(FixAllScope.Solution, "\r\n")]
    public async Task Should_Write_One_Request_For_Projects_That_Reference_Each_Other(FixAllScope scope, string endOfLine)
    {
        var cancellationToken = TestContext.Current!.Execution.CancellationToken;
        var library = Add(new AdhocWorkspace().CurrentSolution, "Library", ("Library.cs", Host("Library")), ("Requests.cs", Requests));
        // Before the library's file by its name: the order of the projects counts, not that of the files.
        var application = Add(library.Solution, "Application", ("Application.cs", Host("Application")));
        application = application.Solution.AddProjectReference(application.Id, new(library.Id)).GetProject(application.Id)!;
        var solution = application.Solution;
        var reported = ( await Report(solution.GetProject(library.Id)!, cancellationToken) ).AddRange(await Report(application, cancellationToken)).Where(z => z.Id == "LPAD4036").ToImmutableArray();
        await reported.Length.Should().BeEqualTo(2);

        var fix = new ReceivedRequestCodeFix();
        var document = application.Documents.Single();
        var context = scope == FixAllScope.Document
            ? new FixAllContext(document, fix, scope, nameof(ReceivedRequestCodeFix), ["LPAD4036"], new Reported(reported), cancellationToken)
            : new FixAllContext(application, fix, scope, nameof(ReceivedRequestCodeFix), ["LPAD4036"], new Reported(reported), cancellationToken);
        var operations = await ( await fix.GetFixAllProvider().GetFixAsync(context) )!.GetOperationsAsync(cancellationToken);
        var changed = operations.OfType<ApplyChangesOperation>().Single().ChangedSolution;

        await ( await Text(library.Id, "Library.cs") ).Should().BeEqualTo(Host("Library") + ( scope == FixAllScope.Solution ? Request() : "" ));
        await ( await Text(application.Id, "Application.cs") ).Should().BeEqualTo(Host("Application") + ( scope == FixAllScope.Solution ? "" : Request() ));

        async Task<string> Text(ProjectId project, string name) => ( await changed.GetProject(project)!.Documents.Single(z => z.Name == name).GetTextAsync(cancellationToken) ).ToString();

        string Host(string name) => Lines(
            $$"""
              using Rocket.Surgery.LaunchPad.Events;

              namespace Sample;

              [EventHost(EventTransport.AzureServiceBus, Subscription = "{{name}}")]
              [Receives<RocketLaunched>]
              public static partial class {{name}}Events;

              """
        );

        string Request() => Lines(
            """

            public static partial class OnRocketLaunched
            {
                public sealed record Message(RocketLaunched Event) : Received<RocketLaunched>(Event);
            }

            """
        );

        string Lines(string text) => text.ReplaceLineEndings(endOfLine);
    }

    private const string Input = "Input.cs";

    private static Project Project(Case test) => Add(new AdhocWorkspace().CurrentSolution, "Sample", (Input, test.Source), ("Other.cs", test.Other));

    private static Project Add(Solution solution, string name, params ReadOnlySpan<(string Name, string Text)> files)
    {
        var id = ProjectId.CreateNewId();
        solution = solution
                  .AddProject(id, name, name, LanguageNames.CSharp)
                  .WithProjectCompilationOptions(id, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary))
                  .WithProjectParseOptions(id, ParseOptions)
                  .AddMetadataReferences(id, GeneratorCachingTests.Libraries)
                  .AddAnalyzerReference(id, new Generators());
        foreach (var (Name, Text) in files) solution = solution.AddDocument(DocumentId.CreateNewId(id), Name, SourceText.From(Text, Encoding.UTF8), filePath: Name);
        return solution.GetProject(id)!;
    }

    private static async Task<ImmutableArray<Diagnostic>> Report(Project project, CancellationToken cancellationToken)
    {
        var compilation = ( await project.GetCompilationAsync(cancellationToken) )!;
        var analyzers = Exported<DiagnosticAnalyzerAttribute>().Select(z => (DiagnosticAnalyzer)Activator.CreateInstance(z)!).ToImmutableArray();
        return await compilation.WithAnalyzers(analyzers).GetAnalyzerDiagnosticsAsync(cancellationToken);
    }

    private static async Task<string?> Key(CodeFixProvider fix, Document document, ImmutableArray<Diagnostic> diagnostics, string title, CancellationToken cancellationToken)
    {
        var offered = new List<CodeAction>();
        await fix.RegisterCodeFixesAsync(new CodeFixContext(document, diagnostics[0], (action, _) => offered.Add(action), cancellationToken));
        await offered.Select(z => z.Title).Should().Contain(title);
        return offered.Single(z => z.Title == title).EquivalenceKey;
    }

    private static IEnumerable<Type> Exported<TAttribute>() where TAttribute : Attribute =>
        new[] { typeof(AttributesGenerator).Assembly, typeof(DomainPrimitiveGenerator).Assembly }.SelectMany(z => z.GetTypes()).Where(z => z.GetCustomAttribute<TAttribute>() is { });

    /// <summary>The generators of both packages, which a project of the workspace runs as an application's does.</summary>
    private sealed class Generators : AnalyzerReference
    {
        public override string? FullPath => null;

        public override object Id => this;

        public override ImmutableArray<DiagnosticAnalyzer> GetAnalyzers(string language) => [];

        public override ImmutableArray<DiagnosticAnalyzer> GetAnalyzersForAllLanguages() => [];

        public override ImmutableArray<ISourceGenerator> GetGenerators(string language) => GetGeneratorsForAllLanguages();

        public override ImmutableArray<ISourceGenerator> GetGeneratorsForAllLanguages() => _generators;

        // The workspace finds a generator by its instance.
        private readonly ImmutableArray<ISourceGenerator> _generators =
            [.. Exported<GeneratorAttribute>().Select(z => ( (IIncrementalGenerator)Activator.CreateInstance(z)! ).AsSourceGenerator())];
    }

    private sealed class Reported(ImmutableArray<Diagnostic> diagnostics) : FixAllContext.DiagnosticProvider
    {
        public override Task<IEnumerable<Diagnostic>> GetDocumentDiagnosticsAsync(Document document, CancellationToken cancellationToken) =>
            Task.FromResult(diagnostics.Where(z => z.Location.SourceTree?.FilePath == document.FilePath));

        public override Task<IEnumerable<Diagnostic>> GetProjectDiagnosticsAsync(Project project, CancellationToken cancellationToken) => Task.FromResult<IEnumerable<Diagnostic>>([]);

        public override Task<IEnumerable<Diagnostic>> GetAllDiagnosticsAsync(Project project, CancellationToken cancellationToken) =>
            Task.FromResult(diagnostics.Where(z => project.Documents.Any(document => document.FilePath == z.Location.SourceTree?.FilePath)));
    }
}
