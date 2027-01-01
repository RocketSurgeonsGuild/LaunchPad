using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Analyzers.Eventing;

/// <summary>
///     The diagnostics of event hosts, LPAD4001 and up. <see cref="EventHostAnalyzer" /> reports them, apart from those the generators report:
///     <see cref="DuplicateRoute" /> and <see cref="DuplicateTopic" />, which take every host of the project, and
///     <see cref="SettingNotReadable" />, as an analyzer can read what a generator can't.
/// </summary>
internal static class EventDiagnostics
{
    public const string Category = "LaunchPad.Events";

    public static readonly DiagnosticDescriptor HostMustBeStaticPartial = new(
        "LPAD4001",
        "Event host is not a static partial class",
        "{0} is an event host, so it must be a top-level static partial class without type parameters: the generator writes its members",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD4001")
    );

    public static readonly DiagnosticDescriptor PackageNotReferenced = new(
        "LPAD4002",
        "The package of the event host's transport is not referenced",
        "{0} {1} its events over {2}, which needs a PackageReference to {3}",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD4002")
    );

    public static readonly DiagnosticDescriptor EventListedTwice = new(
        "LPAD4003",
        "Event is listed twice on an event host",
        "{0} lists {1} twice, but {2}",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD4003")
    );

    public static readonly DiagnosticDescriptor EventNameNotValid = new(
        "LPAD4004",
        "Event name is not valid",
        "{0} lists {1}, whose name on the wire is '{2}'; a name has letters (A-Z), digits, '.', '_' and '-' only, and is not 'open' or 'error', which a browser's EventSource raises itself; name the event with [Event(Name = \"...\")] on its type",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD4004")
    );

    public static readonly DiagnosticDescriptor EventNameNotUnique = new(
        "LPAD4005",
        "Two events of an event host have the same name",
        "{0} lists {1} and {2}, which are both named '{3}' on the wire, so a client can't tell them apart; name one of them with [Event(Name = \"...\")] on its type",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD4005")
    );

    public static readonly DiagnosticDescriptor TypeNotAnEvent = new(
        "LPAD4006",
        "Type can't be an event",
        "{0} lists {1}, which can't be an event: {2}; an event is a class, record, struct, union or interface of its own that the host can name",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD4006")
    );

    public static readonly DiagnosticDescriptor VersionNotValid = new(
        "LPAD4007",
        "Event version is not valid",
        "{0} lists {1} with the version '{2}'; a version is a number like \"2\" or \"2.1\", or a date like \"2024-12-01\", with an optional status like \"2.1-beta\"",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD4007")
    );

    public static readonly DiagnosticDescriptor DuplicateRoute = new(
        "LPAD4008",
        "Two event hosts have the same route",
        "{0} and {1} are both mapped to GET {2}; give one of them another Group or RoutePrefix in its [EventHost]",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD4008")
    );

    public static readonly DiagnosticDescriptor HostSendsNothing = new(
        "LPAD4009",
        "Event declaration does nothing",
        "{0} {1}, so it does nothing; an event host has an [EventHost], and a [Sends<T>] or [Receives<T>] for each of its events",
        Category,
        DiagnosticSeverity.Warning,
        true,
        helpLinkUri: HelpLinks.Of("LPAD4009")
    );

    public static readonly DiagnosticDescriptor AnonymousWithAuthorization = new(
        "LPAD4010",
        "Event host both allows anonymous clients and asks for authorization",
        "{0} sets AllowAnonymous together with {1}; keep one of them, as AllowAnonymous turns every other authorization setting off",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD4010")
    );

    // LPAD4011 and LPAD4012: the host is not generated either, so it never lets in more clients than it says, even where the error is turned off.
    // Where a setting of one event can't be read, only that event is left out.
    public static readonly DiagnosticDescriptor HostAuthorizationIgnored = new(
        "LPAD4011",
        "Attribute has no effect on an event host",
        "[{0}] on {1} has no effect, as ASP.NET Core never sees the class of an event host; {2}",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD4011")
    );

    public static readonly DiagnosticDescriptor SettingNotReadable = new(
        "LPAD4012",
        "Setting of an event host or an event can't be read or names nothing",
        "{0} sets {1}, but {2}",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD4012")
    );

    public static readonly DiagnosticDescriptor EventMustBePartial = new(
        "LPAD4013",
        "Event is not partial",
        "{0} is an event, whose IEvent the generator writes, so {1} must be partial",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD4013")
    );

    public static readonly DiagnosticDescriptor SentTypeNotMarked = new(
        "LPAD4014",
        "Sent type has no [Event]",
        "{0} sends {1}, which has no [Event], so it isn't an IEvent of its own and can't be published; put [Event] on the type",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD4014")
    );

    public static readonly DiagnosticDescriptor EventNameDiffersOnlyInCase = new(
        "LPAD4020",
        "Two events of a SignalR event host have names that differ only in case",
        "{0} lists {1} and {2}, which are named '{3}' and '{4}' on the wire, but SignalR's clients ignore case, so they can't tell them apart; name one of them with [Event(Name = \"...\")] on its type",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD4020")
    );

    // LPAD4030 and up: the event hosts over a broker.
    public static readonly DiagnosticDescriptor DbContextNotFound = new(
        "LPAD4030",
        "Event host has no single DbContext to keep its events in",
        "{0} keeps its events in the outbox of a DbContext until they are sent, but {1}; name the one the application saves its changes with: [EventHost(..., DbContext = typeof(...))]",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD4030")
    );

    public static readonly DiagnosticDescriptor NotADbContext = new(
        "LPAD4031",
        "Event host names a type that can't keep its events",
        "{0} names {1} as its DbContext, which is not a DbContext the application can have: a class derived from Microsoft.EntityFrameworkCore.DbContext that isn't abstract and that the host can name",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD4031")
    );

    public static readonly DiagnosticDescriptor TopicNameNotValid = new(
        "LPAD4032",
        "Event name is not valid as the name of a topic",
        "{0} lists {1}, whose name '{2}' can't be the name of its topic: a topic's name starts and ends with a letter or a digit and has 260 characters at most; name the event with [Event(Name = \"...\")] on its type",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD4032")
    );

    public static readonly DiagnosticDescriptor DuplicateTopic = new(
        "LPAD4033",
        "Two events have the same topic",
        "{0} on {1} and {2} on {3} are both {4} the topic '{5}', whose name ignores case, but every event has a topic of its own; list an event on one host, and name different events differently with [Event(Name = \"...\")] on their types",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD4033")
    );

    public static readonly DiagnosticDescriptor SettingNotUsed = new(
        "LPAD4034",
        "Event host has a setting its transport doesn't use",
        "{0} sets {1}, which does nothing {2}; remove it",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD4034")
    );

    // LPAD4036 and up: the events a host receives.
    public static readonly DiagnosticDescriptor ReceivedRequestNotFound = new(
        "LPAD4036",
        "Received event has no request",
        "{0} receives {1}, but {2}; derive the one request its handler takes: public sealed record Message({1} Event) : Received<{1}>(Event)",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD4036")
    );

    public static readonly DiagnosticDescriptor ReceivedRequestNotUnique = new(
        "LPAD4037",
        "Received event has more than one request",
        "{0} receives {1}, but several requests are derived from Received<{1}>: {2}; keep one, as an event is handed to one handler",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD4037")
    );

    public static readonly DiagnosticDescriptor SubscriptionNotValid = new(
        "LPAD4038",
        "Event host that receives events has no valid subscription",
        "{0} receives events, but {1}; name the application's own with [EventHost(..., Subscription = \"...\")], which starts and ends with a letter or a digit, has letters (A-Z), digits, '.', '_' and '-' only and 50 characters at most",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD4038")
    );

    public static readonly DiagnosticDescriptor TransportReceivesNothing = new(
        "LPAD4039",
        "Event host can't receive events over its transport",
        "{0} lists {1} with [Receives<T>], but its transport only sends events to clients; list it on an event host over a broker: [EventHost(EventTransport.AzureServiceBus, Subscription = \"...\")]",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD4039")
    );

    // LPAD4040 and up: the inbox of a host that receives events.
    public static readonly DiagnosticDescriptor InboxDbContextNotFound = new(
        "LPAD4040",
        "Event host has no single DbContext to record its events in",
        "{0} records each event it receives in the inbox of a DbContext, so that it is handled once, but {1}; name the one its handlers save their changes with: [EventHost(..., DbContext = typeof(...))], or turn the inbox off with Inbox = false if every handler is safe to run twice for one event",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD4040")
    );

    public static readonly DiagnosticDescriptor InboxPackageNotReferenced = new(
        "LPAD4041",
        "The package of an event host's inbox is not referenced",
        "{0} records each event it receives in the inbox of a DbContext, so that it is handled once, which needs a PackageReference to {1}; turn the inbox off with Inbox = false if every handler is safe to run twice for one event",
        Category,
        DiagnosticSeverity.Error,
        true,
        helpLinkUri: HelpLinks.Of("LPAD4041")
    );
}
