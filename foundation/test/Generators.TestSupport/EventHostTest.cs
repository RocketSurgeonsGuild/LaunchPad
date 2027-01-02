using Rocket.Surgery.LaunchPad.Analyzers.Eventing;
using Rocket.Surgery.LaunchPad.AspNetCore;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents;
using Rocket.Surgery.LaunchPad.Events.Producers.SignalR;

namespace Generators.TestSupport;

/// <summary>Compiles an application's event hosts against the events of its contracts assembly.</summary>
public abstract class EventHostTest() : GeneratorTest()
{
    /// <summary>The events: one with a name of its own, one nested, one obsolete, a union and a generic one. <c>Unmarked</c> is none.</summary>
    protected const string Events = """
        #nullable enable
        using Rocket.Surgery.LaunchPad.Events;

        namespace Sample.Contracts
        {
            [Event] public partial record RocketLaunched(System.Guid Id, string Pad);
            [Event(Name = "countdown.held")] public partial record CountdownHeld(string Reason);
            public static partial class Rockets { [Event] public partial record Retired(System.Guid Id); }
            [Event, System.Obsolete("Use RocketLaunched")] public partial record Liftoff(System.Guid Id);
            [Event] public partial union Outcome(Landed, Lost);
            public record Landed(string Site);
            public record Lost(string LastContact);
            [Event] public partial record Changed<T>(T Value);
            public record Unmarked(string Value);
        }
        """;

    /// <summary>What an application's host files start with. The events have an <c>Outcome</c> of their own, as LaunchPad does.</summary>
    protected const string Usings = """
        #nullable enable
        using Rocket.Surgery.LaunchPad.Api;
        using Rocket.Surgery.LaunchPad.Events;
        using Sample.Contracts; using Outcome = Sample.Contracts.Outcome;

        """;

    /// <summary>What Foundation's template declares: the generator writes AddLaunchPadEventHosts where it is.</summary>
    protected const string Joint = """
        namespace Rocket.Surgery.LaunchPad.Foundation.Generated
        {
            internal sealed class LaunchPadEventHostsJoint
            {
                public static void Register(Microsoft.Extensions.DependencyInjection.IServiceCollection services) => services.AddLaunchPadEventHosts();
            }
        }
        """;

    protected async Task<TestProjectBuilder> EventServer(bool withPackages = true, string events = Events) =>
        Server(await CompileContracts(events), withMinimalApi: false)
           .WithLanguageVersion(Microsoft.CodeAnalysis.CSharp.LanguageVersion.Preview)
           .WithGenerator<ServerSentEventsGenerator>()
           .WithGenerator<SignalRGenerator>()
           .WithGenerator<EventHostsGenerator>()
           .WithAnalyzer<EventHostAnalyzer>()
           .AddReferences(typeof(Rocket.Surgery.LaunchPad.Foundation.IProblemDetailsData).Assembly, typeof(EventHostMetadata).Assembly, typeof(IEventPublisher).Assembly)
           .AddReferences(withPackages ? [typeof(ServerSentEventsClients).Assembly, typeof(SignalREventHost).Assembly, typeof(EventHostAuthorization).Assembly] : []);
}
