using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Analyzers.Authorization;

/// <summary>
///     What <see cref="AuthorizationAnalyzer" /> reports. The block LPAD6xxx is authorization's. What a host finds in its libraries has a
///     descriptor of its own, as it comes at the end of the compilation, which an editor treats differently.
/// </summary>
internal static class AuthorizationDiagnostics
{
    private const string Category = "LaunchPad.Authorization";

    /// <summary>What LPAD6014 says about an attribute on a request or its handler.</summary>
    public const string ForeignOnRequest = "request is sent; put what it asks for in a policy and name it with [RequirePolicy] on the request";

    /// <summary>What LPAD6014 says about an attribute on a notification or its handler.</summary>
    public const string ForeignOnNotification = "notification is published; whoever sends the request whose handler publishes it is asked, so put what it asks for in a policy and name it with [RequirePolicy] on that request";

    public static readonly DiagnosticDescriptor RuleMissing = new(
        "LPAD6001",
        "Request says nothing about who may send it",
        "{0} has no access rule, so nobody can send it; {1}",
        Category,
        DiagnosticSeverity.Error,
        true,
        "A request states who may send it with [RequireScope], [RequireAnyScope], [RequirePolicy] or [RequireSignedIn], itself or on a base class, or says [AllowAnonymousRequest] itself. One that says nothing is refused when it is sent, whoever the caller is.",
        helpLinkUri: HelpLinks.Of("LPAD6001")
    );

    public static readonly DiagnosticDescriptor LibraryRuleMissing = new(
        "LPAD6001",
        "Request says nothing about who may send it",
        "{0} has no access rule, so nobody can send it; {1}",
        Category,
        DiagnosticSeverity.Error,
        true,
        "A request states who may send it with [RequireScope], [RequireAnyScope], [RequirePolicy] or [RequireSignedIn], itself or on a base class, or says [AllowAnonymousRequest] itself. One that says nothing is refused when it is sent, whoever the caller is.",
        helpLinkUri: HelpLinks.Of("LPAD6001"),
        customTags: WellKnownDiagnosticTags.CompilationEnd
    );

    public static readonly DiagnosticDescriptor RefusalWithoutCase = new(
        "LPAD6002",
        "Response can't say that a caller is refused",
        "{0} has an access rule, but its response {1} can't carry a refusal; {2}",
        Category,
        DiagnosticSeverity.Error,
        true,
        "A caller who isn't signed in or may not send a request is answered with the Unauthorized or the Forbidden case of its response, or with a Problem case. A response that has none makes the refusal an exception.",
        helpLinkUri: HelpLinks.Of("LPAD6002")
    );

    public static readonly DiagnosticDescriptor NameNotValid = new(
        "LPAD6003",
        "Name of a scope, policy or service can't exist",
        "[{0}] on {1} {2}",
        Category,
        DiagnosticSeverity.Error,
        true,
        "A rule names at least one scope, none of which is blank or has white space in it, or a policy whose name isn't blank, and a service identity has a name. White space separates the scopes of a token, and ASP.NET Core reads a blank policy name as its default policy.",
        helpLinkUri: HelpLinks.Of("LPAD6003")
    );

    public static readonly DiagnosticDescriptor RuleNotAsked = new(
        "LPAD6004",
        "Access rule where LaunchPad doesn't ask it",
        "The mediator doesn't ask [{0}] on {1}: {2}",
        Category,
        DiagnosticSeverity.Error,
        true,
        "LaunchPad asks the access rules of a request, which are on its type or on a base class. An access rule on anything else looks like protection and is none.",
        helpLinkUri: HelpLinks.Of("LPAD6004")
    );

    public static readonly DiagnosticDescriptor LibraryRuleNotAsked = new(
        "LPAD6004",
        "Access rule where LaunchPad doesn't ask it",
        "The mediator doesn't ask [{0}] on {1}: {2}",
        Category,
        DiagnosticSeverity.Error,
        true,
        "LaunchPad asks the access rules of a request, which are on its type or on a base class. An access rule on anything else looks like protection and is none.",
        helpLinkUri: HelpLinks.Of("LPAD6004"),
        customTags: WellKnownDiagnosticTags.CompilationEnd
    );

    public static readonly DiagnosticDescriptor PatchWithoutRules = new(
        "LPAD6005",
        "Patch request has fewer rules than the request it patches",
        "{0} changes {1} and doesn't have its {2}, so a caller who may not send {1} could learn from the patch whether the thing exists",
        Category,
        DiagnosticSeverity.Error,
        true,
        "A patch request loads what it changes before the full request is sent. Unless it has every rule of the full request, a caller who is refused in the end gets another answer for something that exists than for something that doesn't.",
        helpLinkUri: HelpLinks.Of("LPAD6005")
    );

    public static readonly DiagnosticDescriptor CheckExcluded = new(
        "LPAD6006",
        "The authorization check is excluded",
        "[assembly: ExcludeBehavior(typeof(AuthorizationCheck))] takes the check of the access rules out of every pipeline of this application, so nothing asks them; remove it",
        Category,
        DiagnosticSeverity.Error,
        true,
        "AuthorizationCheck is the behavior that asks the access rules of a request. A host without it doesn't start, and code that sends requests without starting a host isn't checked at all.",
        helpLinkUri: HelpLinks.Of("LPAD6006")
    );

    public static readonly DiagnosticDescriptor BehaviorBeforeCheck = new(
        "LPAD6007",
        "Behavior is ordered before the authorization check",
        "{0} can run before the authorization check, so it sees requests that are refused and can answer them itself; order it after AuthorizationCheck, with a phase of Outermost or later and an order above int.MinValue",
        Category,
        DiagnosticSeverity.Warning,
        true,
        "The check has the lowest order of the outermost phase, so a behavior gets in front of it only on purpose. What such a behavior answers without calling the rest of the pipeline is answered to anyone.",
        helpLinkUri: HelpLinks.Of("LPAD6007")
    );

    public static readonly DiagnosticDescriptor LibraryBehaviorBeforeCheck = new(
        "LPAD6007",
        "Behavior is ordered before the authorization check",
        "{0} can run before the authorization check, so it sees requests that are refused and can answer them itself; order it after AuthorizationCheck, with a phase of Outermost or later and an order above int.MinValue",
        Category,
        DiagnosticSeverity.Warning,
        true,
        "The check has the lowest order of the outermost phase, so a behavior gets in front of it only on purpose. What such a behavior answers without calling the rest of the pipeline is answered to anyone.",
        helpLinkUri: HelpLinks.Of("LPAD6007"),
        customTags: WellKnownDiagnosticTags.CompilationEnd
    );

    public static readonly DiagnosticDescriptor PackageMissing = new(
        "LPAD6008",
        "Nothing asks the access rules of a library's requests",
        "{0} states who may send its requests ({1}), but this application can't see Rocket.Surgery.LaunchPad.Authorization, so nothing asks these rules and everyone may send them; add a PackageReference to it",
        Category,
        DiagnosticSeverity.Error,
        true,
        "The access rules of a request are asked by a behavior of Rocket.Surgery.LaunchPad.Authorization. Keryx puts it into the pipelines of an application that references the package, itself or through a library. A library that references it with PrivateAssets hides it.",
        helpLinkUri: HelpLinks.Of("LPAD6008"),
        customTags: WellKnownDiagnosticTags.CompilationEnd
    );

    public static readonly DiagnosticDescriptor AnonymousWithRule = new(
        "LPAD6009",
        "Request is open and has an access rule",
        "{0} says [AllowAnonymousRequest] and has the access rule [{1}]{2}; keep one of them, as the rule is asked and [AllowAnonymousRequest] is ignored",
        Category,
        DiagnosticSeverity.Error,
        true,
        "Someone who reads [AllowAnonymousRequest] would think that anyone may send the request. Beside an access rule, on the request or on a base class, it does nothing.",
        helpLinkUri: HelpLinks.Of("LPAD6009")
    );

    public static readonly DiagnosticDescriptor EventHostNotGuarded = new(
        "LPAD6010",
        "Nothing asks the access rules of an event host",
        "{0} has the access rule [{1}], but its project doesn't reference Rocket.Surgery.LaunchPad.Authorization.AspNetCore, so nothing would ask it and there is no Map{0}(); add a PackageReference to it",
        Category,
        DiagnosticSeverity.Error,
        true,
        "The endpoint is all that guards an event host over server-sent events or SignalR, and that package has its endpoint ask the rules when a client connects. The code that maps the endpoint is written where the host is, so a library needs the package itself.",
        helpLinkUri: HelpLinks.Of("LPAD6010")
    );

    public static readonly DiagnosticDescriptor AspNetCorePackageMissing = new(
        "LPAD6011",
        "Nobody is signed in to a web application",
        "This web application has Rocket.Surgery.LaunchPad.Authorization and not Rocket.Surgery.LaunchPad.Authorization.AspNetCore, so no user is signed in and a request with an access rule is refused unless a service sends it; add a PackageReference to Rocket.Surgery.LaunchPad.Authorization.AspNetCore",
        Category,
        DiagnosticSeverity.Warning,
        true,
        "The package for ASP.NET Core says that the user of an HTTP request, a Blazor session or a hub call is the caller of the requests they send. The LaunchPad SDK adds it only where the application references Rocket.Surgery.LaunchPad.Authorization itself. An application that has an ICallerProvider of its own, or a library with one, hears nothing, as only the running application knows whether it is registered.",
        helpLinkUri: HelpLinks.Of("LPAD6011"),
        customTags: WellKnownDiagnosticTags.CompilationEnd
    );

    public static readonly DiagnosticDescriptor EventHostRuleMissing = new(
        "LPAD6012",
        "Event host says nothing about who may connect",
        "{0} doesn't say who may connect to it, so every signed-in client that the default policy lets in may; add an access rule such as [RequireScope], or set Policy, Roles, AuthenticationSchemes or AllowAnonymous = true in its [EventHost]",
        Category,
        DiagnosticSeverity.Error,
        true,
        "In a project with Rocket.Surgery.LaunchPad.Authorization every request states who may send it, and an event host over server-sent events or SignalR states who may connect. [RequireSignedIn] says that a sign-in is enough.",
        helpLinkUri: HelpLinks.Of("LPAD6012")
    );

    public static readonly DiagnosticDescriptor TooManyAlternatives = new(
        "LPAD6013",
        "Access rules make too many sets of scopes",
        "The access rules of {0} make more than {1} sets of scopes of which a caller needs one; a document that describes it has the first {1}, so join its [RequireAnyScope] rules or use fewer scopes",
        Category,
        DiagnosticSeverity.Warning,
        true,
        "Each [RequireAnyScope] multiplies the sets the OpenAPI and AsyncAPI documents and the GraphQL schema list. Each set they have is enough, but a client that has only one they leave out doesn't learn that it may call. All of the rules are checked.",
        helpLinkUri: HelpLinks.Of("LPAD6013")
    );

    public static readonly DiagnosticDescriptor ForeignAttribute = new(
        "LPAD6014",
        "Authorization attribute that no access rule of LaunchPad reads",
        "Nothing checks [{0}] on {1} when a {2}",
        Category,
        DiagnosticSeverity.Error,
        true,
        "ASP.NET Core checks [Authorize] and other attributes like it at an endpoint, and a request isn't one: it also arrives from other handlers, workers and pages. The mediator checks LaunchPad's access rules only.",
        helpLinkUri: HelpLinks.Of("LPAD6014")
    );

    public static readonly DiagnosticDescriptor LibraryForeignAttribute = new(
        "LPAD6014",
        "Authorization attribute that no access rule of LaunchPad reads",
        "Nothing checks [{0}] on {1} when a {2}",
        Category,
        DiagnosticSeverity.Error,
        true,
        "ASP.NET Core checks [Authorize] and other attributes like it at an endpoint, and a request isn't one: it also arrives from other handlers, workers and pages. The mediator checks LaunchPad's access rules only.",
        helpLinkUri: HelpLinks.Of("LPAD6014"),
        customTags: WellKnownDiagnosticTags.CompilationEnd
    );
}
