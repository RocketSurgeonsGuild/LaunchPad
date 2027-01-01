using System.Reflection;

using Rocket.Surgery.LaunchPad.Analyzers.Eventing;
using Rocket.Surgery.LaunchPad.Events;

namespace Generators.Eventing.Tests;

/// <summary>
///     What a type gets from <c>[Event]</c>: the <c>IEvent</c> with which it can be published, whose name is the one its event hosts list it with.
/// </summary>
public class EventGeneratorTests() : EventHostTest()
{
    private const string Declared = """
        #nullable enable
        using Rocket.Surgery.LaunchPad.Events;

        [Event] public partial class Anywhere { public string EventName { get; init; } = ""; }

        namespace Sample.Host
        {
            [Event] public partial record Launched(string Pad);
            [Event(Name = "launch.\"held\"")] public sealed partial record Held(string Reason);
            [Event] public partial struct Counted { public int Count { get; set; } }
            [Event] public readonly partial record struct Fueled(double Litres);
            [Event] public partial union Outcome(Launched, Held);
            [Event] public partial interface IHappened { string What { get; } }
            [Event, System.Obsolete("Use Launched")] public partial record @event(string Pad);
            [Event] public partial record Changed<T>(T Value) where T : notnull;
            [Event(Name = "replaced")] public partial record Replaced<T>(T Value);

            public static partial class Rockets
            {
                [Event] internal partial record Retired(System.Guid Id);
                public partial record struct Stage<T> { [Event] public partial record Separated<TWhat>(T Value, TWhat What); }
            }

            // Each says its name itself.
            [Event] public partial record Own : IEvent { public static string EventName => "Own"; }
            [Event(Name = "explicit")] public partial record Explicit : IEvent { static string IEvent.EventName => "explicit"; }
            public interface INamed : IEvent { string Pad { get; } }
            [Event] public partial record Through(string Pad) : INamed { public static string EventName => "Through"; }

            // An interface of its own says that it is an event, and a base class is another event.
            [Event] public partial record Missing(string Pad) : INamed;
            [Event] public partial record Derived(string Pad, string By) : Launched(Pad);

            // Nothing to write: it says so itself.
            [Event(Name = Later.Name)] public partial record Unreadable;
        }
        """;

    [Test]
    public async Task Should_Implement_IEvent()
    {
        var result = await ( await EventServer() ).WithGenerator<EventGenerator>().AddSources(Declared).ExpectCompilerDiagnostics("CS0103").Build().GenerateAsync(TestContext.CancellationToken);

        await Verify(result);
    }

    // What an application publishes is found by the name its host has for it, which is made from the symbol, and this one from the type.
    [Test]
    public async Task Should_Give_An_Event_The_Name_Its_Event_Host_Has_For_It()
    {
        var result = await ( await EventServer() )
                          .WithGenerator<EventGenerator>()
                          .AddSources(
                               Declared.Replace("[Event(Name = Later.Name)] public partial record Unreadable;", "", StringComparison.Ordinal),
                               """
                               using Rocket.Surgery.LaunchPad.Events;
                               namespace Sample.Host;

                               [EventHost(EventTransport.ServerSentEvents)]
                               [Sends<Anywhere>]
                               [Sends<Launched>]
                               [Sends<Counted>]
                               [Sends<Fueled>]
                               [Sends<Outcome>]
                               [Sends<Changed<Launched>>]
                               [Sends<Changed<int>>]
                               [Sends<Changed<Launched[]>>]
                               [Sends<Changed<int[][]>>]
                               [Sends<Changed<System.Collections.Generic.Dictionary<string, Rockets.Retired>>>]
                               [Sends<Replaced<Launched>>]
                               [Sends<Rockets.Retired>]
                               [Sends<Rockets.Stage<Launched>.Separated<Counted>>]
                               [Sends<Own>]
                               [Sends<Explicit>]
                               [Sends<Through>]
                               [Sends<Missing>]
                               [Sends<Derived>]
                               internal static partial class LaunchEvents;
                               """
                           )
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);
        using var assemblies = new CompiledAssemblies();
        var host = (EventHostMetadata)assemblies.Load(result.FinalCompilation)
                                                .GetType("Sample.Host.LaunchEvents")!
                                                .GetField("__Metadata", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)!
                                                .GetValue(null)!;
        var sends = typeof(EventHostMetadata).GetMethod(nameof(EventHostMetadata.Sends))!;

        await host.FullName.Should().BeEqualTo("Sample.Host.LaunchEvents");
        await host.Events.Count.Should().BeEqualTo(18);
        // It throws for another name.
        foreach (var listing in host.Events) await ( (bool)sends.MakeGenericMethod(listing.EventType).Invoke(host, null)! ).Should().BeTrue();
    }
}
