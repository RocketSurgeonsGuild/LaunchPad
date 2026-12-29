using Rocket.Surgery.Extensions.Testing.SourceGenerators;
using Rocket.Surgery.LaunchPad.Analyzers.Events;
using Rocket.Surgery.LaunchPad.AspNetCore;
using Rocket.Surgery.LaunchPad.AspNetCore.ServerSentEvents;
using Rocket.Surgery.LaunchPad.AspNetCore.SignalR;
using Rocket.Surgery.LaunchPad.Events;

namespace Api.Generators.Tests;

/// <summary>Compiles an application's event hosts against the events of its contracts assembly.</summary>
public abstract class EventHostTest() : GeneratorTest()
{
    /// <summary>The events: plain types, one with a name of its own, one nested, one obsolete, a union, a closed generic and one nothing marks.</summary>
    protected const string Events = """
        #nullable enable
        using Rocket.Surgery.LaunchPad.Events;

        namespace Sample.Contracts
        {
            [Event] public record RocketLaunched(System.Guid Id, string Pad);
            [Event(Name = "countdown.held")] public record CountdownHeld(string Reason);
            public static class Rockets { [Event] public record Retired(System.Guid Id); }
            [Event, System.Obsolete("Use RocketLaunched")] public record Liftoff(System.Guid Id);
            [Event] public union Outcome(Landed, Lost);
            public record Landed(string Site);
            public record Lost(string LastContact);
            public record Changed<T>(T Value);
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

    protected async Task<GeneratorTestContextBuilder> EventServer(bool withPackages = true, string events = Events) =>
        Server(Mediator.Keryx, await CompileContracts(Mediator.Keryx, events), withMinimalApi: false)
           .WithLanguageVersion(Microsoft.CodeAnalysis.CSharp.LanguageVersion.Preview)
           .WithGenerator<ServerSentEventsGenerator>()
           .WithGenerator<SignalRGenerator>()
           .WithGenerator<EventHostsGenerator>()
           .WithAnalyzer<EventHostAnalyzer>()
           .AddReferences(typeof(Rocket.Surgery.LaunchPad.Foundation.Problem).Assembly, typeof(IEventPublisher).Assembly)
           .AddReferences(withPackages ? [typeof(ServerSentEventsClients).Assembly, typeof(SignalREventHost).Assembly, typeof(EventHostAuthorization).Assembly] : []);
}
