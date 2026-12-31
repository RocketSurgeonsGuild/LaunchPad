using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using Rocket.Surgery.LaunchPad.Analyzers.Authorization;
using Rocket.Surgery.LaunchPad.Analyzers.Eventing;
using Rocket.Surgery.LaunchPad.Analyzers.Hosts;
using Rocket.Surgery.LaunchPad.Analyzers.Hosts.Controllers;
using Rocket.Surgery.LaunchPad.Analyzers.Hosts.MinimalApi;
using Rocket.Surgery.LaunchPad.Analyzers.HotChocolate;

namespace Analyzers.Tests;

/// <summary>
///     LPAD6001 and up: a request nobody guards, and what looks like a guard and is none. Each source is compiled against everything the test
///     project has, with the authorization package or without it.
/// </summary>
public class AuthorizationAnalyzerTests
{
    private const string Package = "Rocket.Surgery.LaunchPad.Authorization";

    private const string Usings = """
        #nullable enable
        using System;
        using System.Collections.Generic;
        using System.Threading;
        using System.Threading.Tasks;
        using Keryx;
        using Microsoft.AspNetCore.Authorization;
        using Rocket.Surgery.LaunchPad.Api;
        using Rocket.Surgery.LaunchPad.Authorization;
        using Rocket.Surgery.LaunchPad.Events;
        using Rocket.Surgery.LaunchPad.Foundation;

        """;

    private const string Shared = """

        public sealed record Launch(string Rocket);
        public union Result(Launch, Unauthorized, Forbidden);
        public sealed class TenantAttribute : Attribute, IAuthorizationRequirementData { public IEnumerable<IAuthorizationRequirement> GetRequirements() => []; }
        """;

    // The whole of what is reported, each as its ID and the source it is on.
    [Test]
    // LPAD6001: every kind of request, and every way to have a rule.
    [Arguments("static class A { public sealed record Request : IRequest<Result>; }", "LPAD6001 Request")]
    [Arguments("static class A { public sealed record Request : IRequest; }", "LPAD6001 Request")]
    [Arguments("static class A { public sealed record Request : IStreamRequest<Launch>; }", "LPAD6001 Request")]
    [Arguments("static class A { public readonly record struct Request : IRequest<Result>; }", "LPAD6001 Request")]
    [Arguments("static class A { internal abstract record Base : IRequest<Result>; private sealed record Request : Base; }", "LPAD6001 Request")]
    [Arguments("interface IQuery<T> : IRequest<T>; static class A { public sealed record Request : IQuery<Result>; }", "LPAD6001 Request")]
    [Arguments("""static class A { [RequireScope("a")] public sealed record Request : IRequest<Result>; }""", "")]
    [Arguments("""static class A { [RequireAnyScope("a", "b"), RequirePolicy("Crew")] public sealed record Request : IRequest<Result>; }""", "")]
    [Arguments("static class A { [RequireSignedIn] public sealed record Request : IRequest; [RequireSignedIn] public sealed record Watch : IStreamRequest<Launch>; }", "")]
    [Arguments("static class A { [AllowAnonymousRequest] public sealed record Request : IRequest<Launch>; }", "")]
    [Arguments("""[RequireScope("a")] abstract record Base; static class A { public sealed record Request : Base, IRequest<Result>; }""", "")]
    [Arguments("""[RequireScope("a")] record Base; static class A { public sealed record Request : Base, IRequest<Result>; }""", "")]
    [Arguments("""[RequireScope("a")] abstract record Base : IRequest<Result>; static class A { public sealed record Request : Base; }""", "")]
    [Arguments("public abstract record Base : IRequest<Result>;", "")]
    [Arguments("static class A { public sealed record Message : IRequest<string>, IDeliveredRequest; }", "")]
    // LPAD6002: what a refusal can't be said with.
    [Arguments("static class A { [RequireSignedIn] public sealed record Request : IRequest<Launch>; }", "LPAD6002 Request")]
    [Arguments("union Half(Launch, Unauthorized); static class A { [RequireSignedIn] public sealed record Request : IRequest<Half>; }", "LPAD6002 Request")]
    [Arguments("union Any(Launch, Problem); static class A { [RequireSignedIn] public sealed record Request : IRequest<Any?>; }", "")]
    [Arguments("[RequireSignedIn] abstract record Base; static class A { public sealed record Request : Base, IRequest<int?>; }", "LPAD6002 Request")]
    [Arguments("[System.Runtime.CompilerServices.Union] sealed class Hand : System.Runtime.CompilerServices.IUnion { public Hand(Unauthorized value) => Value = value; public Hand(Forbidden value) => Value = value; public object? Value { get; } public required string Name { get; init; } } static class A { [RequireSignedIn] public sealed record Request : IRequest<Hand>; }", "LPAD6002 Request")]
    [Arguments("[System.Runtime.CompilerServices.Union] sealed class Hand : System.Runtime.CompilerServices.IUnion { [System.Diagnostics.CodeAnalysis.SetsRequiredMembers] public Hand(Unauthorized value) => Value = value; [System.Diagnostics.CodeAnalysis.SetsRequiredMembers] public Hand(Forbidden value) => Value = value; public object? Value { get; } public required string Name { get; init; } } static class A { [RequireSignedIn] public sealed record Request : IRequest<Hand>; }", "")]
    // LPAD6003: names that can't exist, wherever the rule is.
    [Arguments("""static class A { [RequireScope("")] public sealed record Request : IRequest<Result>; }""", """LPAD6003 RequireScope("")""")]
    [Arguments("""static class A { [RequireScope] public sealed record Request : IRequest<Result>; }""", "LPAD6003 RequireScope")]
    [Arguments("""static class A { [RequireScope(null!)] public sealed record Request : IRequest<Result>; }""", "LPAD6003 RequireScope(null!)")]
    [Arguments("""static class A { [RequireAnyScope("a", "b c")] public sealed record Request : IRequest<Result>; }""", """LPAD6003 RequireAnyScope("a", "b c")""")]
    [Arguments("""static class A { [RequirePolicy(" ")] public sealed record Request : IRequest<Result>; }""", """LPAD6003 RequirePolicy(" ")""")]
    [Arguments("""[RequirePolicy("")] public abstract record Base;""", """LPAD6003 RequirePolicy("")""")]
    // LPAD6004: a rule nothing asks.
    [Arguments("[RequireSignedIn] static class A { public sealed record Request : IRequest<Result>; }", "LPAD6004 RequireSignedIn")]
    [Arguments("[RequireSignedIn] static class A { static class B { [RequireSignedIn] public sealed record Request : IRequest<Result>; } }", "LPAD6004 RequireSignedIn")]
    [Arguments("[AllowAnonymousRequest] static class A { public sealed record Request : IRequest<Result>; }", "LPAD6004 AllowAnonymousRequest")]
    [Arguments("[RequireSignedIn] abstract record Base { public sealed record Request : Base, IRequest<Result>; }", "LPAD6004 RequireSignedIn")]
    [Arguments("[RequireSignedIn] sealed record Launched : INotification;", "LPAD6004 RequireSignedIn")]
    [Arguments("[RequireSignedIn] abstract record Base; sealed record Launched : Base, INotification;", "LPAD6004 Launched")]
    [Arguments("static class A { [RequireSignedIn] public sealed record Message : IRequest<string>, IDeliveredRequest; }", "LPAD6004 RequireSignedIn")]
    [Arguments("[RequireSignedIn] abstract record Base; static class A { public sealed record Message : Base, IRequest<string>, IDeliveredRequest; }", "LPAD6004 Message")]
    [Arguments("[RequireSignedIn] sealed class Settings;", "LPAD6004 RequireSignedIn")]
    [Arguments("[RequireSignedIn] sealed class LaunchController : Microsoft.AspNetCore.Mvc.ControllerBase;", "LPAD6004 RequireSignedIn")]
    [Arguments("[AllowAnonymousRequest] abstract record Base; static class A { public sealed record Request : Base, IRequest<Result>; }", "LPAD6004 AllowAnonymousRequest; LPAD6001 Request")]
    [Arguments("[AllowAnonymousRequest] abstract record Base : IRequest<Result>;", "LPAD6004 AllowAnonymousRequest")]
    [Arguments("static class A { [RequireSignedIn] public sealed record Request : IRequest<Result>; } [RequireSignedIn] static class Handler { static Result Handle(A.Request request) => new Launch(\"\"); }", "LPAD6004 RequireSignedIn")]
    [Arguments("static class A { [RequireSignedIn] public sealed record Request : IRequest<Result>; } [RequireSignedIn] abstract class Base; sealed class Handler : Base { Result Handle(A.Request request) => new Launch(\"\"); }", "LPAD6004 RequireSignedIn")]
    [Arguments("static class A { [RequireSignedIn] public sealed record Request : IRequest<Result>; } [RequireSignedIn] abstract class Around { static class Handler { static Result Handle(A.Request request) => new Launch(\"\"); } }", "LPAD6004 RequireSignedIn")]
    [Arguments("static class A { [RequireSignedIn] public sealed record Request : IRequest<Result>; } [RequireSignedIn] abstract class Base; class Around : Base { static class Handler { static Result Handle(A.Request request) => new Launch(\"\"); } }", "LPAD6004 RequireSignedIn")]
    [Arguments("static class A { [RequireSignedIn] public sealed record Request : IRequest<Result>; } [RequireSignedIn] abstract class Base; sealed class Other : Base, IRequest; class Handler : Base { static Result Handle(A.Request request) => new Launch(\"\"); }", "LPAD6004 RequireSignedIn")]
    // The requests of this base class can be in another project.
    [Arguments("[RequireSignedIn] public abstract record Base; public sealed record Draft : Base;", "")]
    [Arguments("[RequireSignedIn] public abstract record Base;", "")]
    // LPAD6005: a patch that tells more than its full request.
    [Arguments("""static class A { [RequireScope("a", "b"), RequirePolicy("Crew")] public sealed record Full : IRequest<Result>; [RequireScope("a")] public sealed record Patch : IRequest<Result>, IPropertyTracking<Full> { public Full ApplyChanges(Full state) => state; public void ResetChanges() { } } }""", "LPAD6005 Patch")]
    [Arguments("""static class A { [RequireScope("a"), RequireSignedIn, RequireAnyScope("b", "c")] public sealed record Full : IRequest<Result>; [RequireScope("b", "a")] public sealed record Patch : IRequest<Result>, IPropertyTracking<Full> { public Full ApplyChanges(Full state) => state; public void ResetChanges() { } } }""", "")]
    [Arguments("static class A { [RequireSignedIn] public sealed record Full : IRequest<Result>; [AllowAnonymousRequest] public sealed record Patch : IRequest<Result>, IPropertyTracking<Full> { public Full ApplyChanges(Full state) => state; public void ResetChanges() { } } }", "LPAD6005 Patch")]
    [Arguments("""static class A { [RequireScope("a")] public sealed record Full : IRequest<Result>; [RequireAnyScope("a")] public sealed record Patch : IRequest<Result>, IPropertyTracking<Full> { public Full ApplyChanges(Full state) => state; public void ResetChanges() { } } }""", "")]
    [Arguments("""static class A { [RequireScope("a")] public sealed record Full : IRequest<Result>; [RequireAnyScope("a", "b")] public sealed record Patch : IRequest<Result>, IPropertyTracking<Full> { public Full ApplyChanges(Full state) => state; public void ResetChanges() { } } }""", "LPAD6005 Patch")]
    // LPAD6006
    [Arguments("[assembly: ExcludeBehavior(typeof(AuthorizationCheck))]", "LPAD6006 ExcludeBehavior(typeof(AuthorizationCheck))")]
    // LPAD6009
    [Arguments("static class A { [AllowAnonymousRequest, RequireSignedIn] public sealed record Request : IRequest<Result>; }", "LPAD6009 AllowAnonymousRequest")]
    [Arguments("[RequireSignedIn] abstract record Base; static class A { [AllowAnonymousRequest] public sealed record Request : Base, IRequest<Result>; }", "LPAD6009 AllowAnonymousRequest")]
    // LPAD6013
    [Arguments("""static class A { [RequireAnyScope("a1", "a2", "a3", "a4", "a5"), RequireAnyScope("b1", "b2", "b3", "b4")] public sealed record Request : IRequest<Result>; }""", "LPAD6013 Request")]
    [Arguments("""static class A { [RequireAnyScope("a1", "a2", "a3", "a4"), RequireAnyScope("b1", "b2", "b3", "b4")] public sealed record Request : IRequest<Result>; }""", "")]
    [Arguments("""[RequireAnyScope("a1", "a2", "a3", "a4", "a5")] abstract record Base; static class A { [RequireAnyScope("b1", "b2", "b3", "b4")] public sealed record Request : Base, IRequest<Result>; }""", "LPAD6013 Request")]
    // The last one leaves four sets, in any order.
    [Arguments("""static class A { [RequireAnyScope("a1", "a2", "a3", "a4", "a5"), RequireAnyScope("b1", "b2", "b3", "b4"), RequireAnyScope("a5")] public sealed record Request : IRequest<Result>; }""", "")]
    [Arguments("""static class A { [RequireAnyScope("a1", "a2", "a3", "a4", "a5"), RequireAnyScope("b1", "b2", "b3", "b4"), RequireAnyScope("a5", "b1")] public sealed record Request : IRequest<Result>; }""", "")]
    // LPAD6014: once for each attribute, and nothing else about that request.
    [Arguments("static class A { [Authorize] public sealed record Request : IRequest<Result>; }", "LPAD6014 Authorize")]
    [Arguments("static class A { [Tenant, RequireSignedIn] public sealed record Request : IRequest<Result>; }", "LPAD6014 Tenant")]
    [Arguments("[AllowAnonymous] static class A { static class B { [RequireSignedIn] public sealed record Request : IRequest<Result>; } [RequireSignedIn] public sealed record Other : IRequest<Result>; }", "LPAD6014 AllowAnonymous")]
    [Arguments("[Authorize] abstract record Base; static class A { public sealed record Request : Base, IRequest<Result>; public sealed record Other : Base, IRequest<Result>; }", "LPAD6014 Authorize")]
    [Arguments("static class A { [RequireSignedIn] public sealed record Request : IRequest<Result>; [Authorize] static Result Handle(Request request) => new Launch(\"\"); }", "LPAD6014 Authorize")]
    [Arguments("static class A { [RequireSignedIn] public sealed record Request : IRequest<Result>; } [Authorize] abstract class Base; sealed class Handler : Base { Result Handle(A.Request request) => new Launch(\"\"); }", "LPAD6014 Authorize")]
    [Arguments("static class A { [RequireSignedIn] public sealed record Request : IRequest<Result>; } [Authorize] static class Around { static class Handler { static Result Handle(A.Request request) => new Launch(\"\"); } }", "LPAD6014 Authorize")]
    [Arguments("static class A { [HotChocolate.Authorization.Authorize, RequireSignedIn] public sealed record Request : IRequest<Result>; }", "LPAD6014 HotChocolate.Authorization.Authorize")]
    [Arguments("[Authorize] abstract class Base : Microsoft.AspNetCore.Mvc.ControllerBase; sealed class LaunchController : Base { [RequireSignedIn] public sealed record Request : IRequest<Result>; static class Handler { static Result Handle(Request request) => new Launch(\"\"); } }", "")]
    // On a notification, which has no caller, and on its handler, but not on a page or a controller around them.
    [Arguments("[Authorize] sealed record Launched : INotification;", "LPAD6014 Authorize")]
    [Arguments("[Authorize] abstract record Base : INotification; sealed record Launched : Base; sealed record Landed : Base;", "LPAD6014 Authorize")]
    [Arguments("sealed record Launched : INotification; [Authorize] sealed class Handler { ValueTask Handle(Launched launched) => default; }", "LPAD6014 Authorize")]
    [Arguments("sealed record Launched : INotification; [Authorize] abstract class Base; sealed class Handler : Base { ValueTask Handle(Launched launched) => default; }", "LPAD6014 Authorize")]
    [Arguments("sealed record Launched : INotification; sealed class Handler { [Authorize] ValueTask Handle(Launched launched) => default; }", "LPAD6014 Authorize")]
    [Arguments("[Authorize] sealed class LaunchController : Microsoft.AspNetCore.Mvc.ControllerBase { public sealed record Launched : INotification; sealed class Handler { ValueTask Handle(Launched launched) => default; } }", "")]
    [Arguments("[Authorize] sealed class LaunchController : Microsoft.AspNetCore.Mvc.ControllerBase;", "")]
    // LPAD6003 and LPAD6004: the identity of a received event's handler.
    [Arguments("""static class A { [RunAsServiceIdentity("pad", "a")] public sealed record Message : IRequest<string>, IDeliveredRequest; [RunAsServiceIdentity("pad")] public sealed record Other : IRequest<string>, IDeliveredRequest; }""", "")]
    [Arguments("""static class A { [RunAsServiceIdentity(" ")] public sealed record Message : IRequest<string>, IDeliveredRequest; }""", """LPAD6003 RunAsServiceIdentity(" ")""")]
    [Arguments("""static class A { [RunAsServiceIdentity("pad", "a b")] public sealed record Message : IRequest<string>, IDeliveredRequest; }""", """LPAD6003 RunAsServiceIdentity("pad", "a b")""")]
    [Arguments("""static class A { [RunAsServiceIdentity("pad", null!)] public sealed record Message : IRequest<string>, IDeliveredRequest; }""", """LPAD6003 RunAsServiceIdentity("pad", null!)""")]
    [Arguments("""static class A { [RunAsServiceIdentity("pad"), RequireSignedIn] public sealed record Request : IRequest<Result>; }""", """LPAD6004 RunAsServiceIdentity("pad")""")]
    [Arguments("""[RunAsServiceIdentity("pad")] abstract record Base : IRequest<string>, IDeliveredRequest; static class A { public sealed record Message : Base; }""", """LPAD6004 RunAsServiceIdentity("pad")""")]
    // LPAD6012: every way to say who may connect, and none.
    [Arguments("[EventHost(EventTransport.ServerSentEvents), Sends<Launch>] static partial class LaunchEvents;", "LPAD6012 LaunchEvents")]
    [Arguments("[EventHost(EventTransport.SignalR, AllowAnonymous = false), Sends<Launch>] static partial class LaunchEvents;", "LPAD6012 LaunchEvents")]
    [Arguments("[EventHost(EventTransport.AzureServiceBus), Sends<Launch>] static partial class LaunchEvents;", "")]
    [Arguments("""[EventHost(EventTransport.ServerSentEvents), Sends<Launch>, RequireScope("a")] static partial class LaunchEvents;""", "")]
    [Arguments("[EventHost(EventTransport.SignalR), Sends<Launch>, RequireSignedIn] static partial class LaunchEvents;", "")]
    [Arguments("""[EventHost(EventTransport.ServerSentEvents, Policy = ["Crew"]), Sends<Launch>] static partial class LaunchEvents;""", "")]
    [Arguments("""[EventHost(EventTransport.ServerSentEvents, Roles = ["Crew"]), Sends<Launch>] static partial class LaunchEvents;""", "")]
    [Arguments("""[EventHost(EventTransport.SignalR, AuthenticationSchemes = ["Badge"]), Sends<Launch>] static partial class LaunchEvents;""", "")]
    [Arguments("[EventHost(EventTransport.SignalR, AllowAnonymous = true), Sends<Launch>] static partial class LaunchEvents;", "")]
    // What is wrong with the rules of a host is what is wrong with those of a request.
    [Arguments("""[EventHost(EventTransport.ServerSentEvents), Sends<Launch>, RequireScope("")] static partial class LaunchEvents;""", """LPAD6003 RequireScope("")""")]
    [Arguments("""[EventHost(EventTransport.SignalR), Sends<Launch>, RequireAnyScope("a1", "a2", "a3", "a4", "a5"), RequireAnyScope("b1", "b2", "b3", "b4")] static partial class LaunchEvents;""", "LPAD6013 LaunchEvents")]
    // The check refuses a request with a rule around it, whoever that rule is for.
    [Arguments("[EventHost(EventTransport.SignalR), Sends<Launch>, RequireSignedIn] static partial class LaunchEvents { [RequireSignedIn] public sealed record Request : IRequest<Result>; }", "LPAD6004 RequireSignedIn")]
    // Reported on the host already (LPAD4011).
    [Arguments("[EventHost(EventTransport.ServerSentEvents), Sends<Launch>, AllowAnonymousRequest] static partial class LaunchEvents;", "")]
    [Arguments("""[EventHost(EventTransport.AzureServiceBus), Sends<Launch>, RequireScope("a")] static partial class LaunchEvents;""", "")]
    public async Task Should_Report(string source, string expected) =>
        await string.Join("; ", ( await Report(source + Shared) ).Select(On)).Should().BeEqualTo(expected);

    // One mistake is one report, whoever makes it: the generators and analyzers of the hosts (LPAD1058, LPAD4011) or that of the rules. Each host is
    // the class around a handler too.
    [Test]
    [Arguments("""[RequireSignedIn] public sealed record Launching : IRequest<Result>; [Authorize, Operation<Launching>] static partial class RocketsApi { static Result Handle(Launching request) => new Launch(""); }""", "LPAD1058 Authorize")]
    [Arguments("""[RequireSignedIn] public sealed record Launching : IRequest<Result>; [Authorize, Operation<Launching>] partial class RocketsMutations { static Result Handle(Launching request) => new Launch(""); }""", "LPAD1058 Authorize")]
    [Arguments("""[RequireSignedIn] public sealed record Launching : IRequest<Result>; [Authorize, EventHost(EventTransport.ServerSentEvents), Sends<Launch>] static partial class RocketEvents { static Result Handle(Launching request) => new Launch(""); }""", "LPAD4011 Authorize")]
    [Arguments("""[RequireSignedIn] public sealed record Launching : IRequest<Result>; [AllowAnonymous, Operation<Launching>] static partial class RocketsApi { static Result Handle(Launching request) => new Launch(""); }""", "LPAD1058 AllowAnonymous")]
    [Arguments("""[RequireSignedIn] public sealed record Launching : IRequest<Result>; [AllowAnonymous, Operation<Launching>] partial class RocketsMutations { static Result Handle(Launching request) => new Launch(""); }""", "LPAD1058 AllowAnonymous")]
    [Arguments("""[RequireSignedIn] public sealed record Launching : IRequest<Result>; [AllowAnonymous, EventHost(EventTransport.ServerSentEvents), Sends<Launch>] static partial class RocketEvents { static Result Handle(Launching request) => new Launch(""); }""", "LPAD4011 AllowAnonymous")]
    [Arguments("""[RequireSignedIn] public sealed record Launching : IRequest<Result>; [RequireSignedIn, Operation<Launching>] static partial class RocketsApi { static Result Handle(Launching request) => new Launch(""); }""", "LPAD1058 RequireSignedIn")]
    [Arguments("""[RequireSignedIn] public sealed record Launching : IRequest<Result>; [RequireSignedIn, Operation<Launching>] partial class RocketsMutations { static Result Handle(Launching request) => new Launch(""); }""", "LPAD1058 RequireSignedIn")]
    [Arguments("""[RequireSignedIn] public sealed record Launching : IRequest<Result>; [RequireSignedIn, EventHost(EventTransport.ServerSentEvents), Sends<Launch>] static partial class RocketEvents { static Result Handle(Launching request) => new Launch(""); }""", "")]
    [Arguments("""[AllowAnonymousRequest, EventHost(EventTransport.ServerSentEvents), Sends<Launch>] static partial class RocketEvents;""", "LPAD4011 AllowAnonymousRequest")]
    [Arguments("""[RequireSignedIn, EventHost(EventTransport.AzureServiceBus), Sends<Launch>] static partial class RocketEvents;""", "LPAD4011 RequireSignedIn")]
    [Arguments("""[RequireSignedIn] public sealed record Launching : IRequest<Result>; [Authorize] abstract class Base; [Operation<Launching>] partial class RocketsMutations : Base { static Result Handle(Launching request) => new Launch(""); }""", "LPAD1058 Authorize")]
    [Arguments("""[RequireSignedIn] public sealed record Launching : IRequest<Result>; [RequireSignedIn] abstract class Base; [Operation<Launching>] partial class RocketsMutations : Base { static Result Handle(Launching request) => new Launch(""); }""", "LPAD1058 RequireSignedIn")]
    [Arguments("""[RequireSignedIn] public sealed record Launching : IRequest<Result>; [HotChocolate.Authorization.Authorize] abstract class Base : Microsoft.AspNetCore.Mvc.ControllerBase; [Operation<Launching>] partial class RocketsController : Base { static Result Handle(Launching request) => new Launch(""); }""", "LPAD1058 HotChocolate.Authorization.Authorize")]
    [Arguments("""[RequireSignedIn] public sealed record Launching : IRequest<Result>; [Microsoft.AspNetCore.Cors.EnableCors("Pad"), Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("Pad"), Operation<Launching>] static partial class RocketsApi { static Result Handle(Launching request) => new Launch(""); }""", "LPAD1058 Microsoft.AspNetCore.Cors.EnableCors(\"Pad\"); LPAD1058 Microsoft.AspNetCore.RateLimiting.EnableRateLimiting(\"Pad\")")]
    [Arguments("""[RequireSignedIn] public sealed record Launching : IRequest<Result>; [RequireSignedIn] abstract class Base; [Operation<Launching>] partial class RocketsMutations : Base { static class Handler { static Result Handle(Launching request) => new Launch(""); } }""", "LPAD1058 RequireSignedIn")]
    public async Task Should_Report_A_Mistake_On_A_Host_Once(string source, string expected)
    {
        var cancellationToken = TestContext.Current!.Execution.CancellationToken;
        var compilation = Create("Application", source + Shared, true, "Program.cs");
        var generators = CSharpGeneratorDriver.Create(
            [new MinimalApiGenerator().AsSourceGenerator(), new ControllerGenerator().AsSourceGenerator(), new GraphQLMutationGenerator().AsSourceGenerator(), new ServerSentEventsGenerator().AsSourceGenerator(), new EventHostsGenerator().AsSourceGenerator()],
            parseOptions: Parse
        );
        var generated = generators.RunGenerators(compilation, cancellationToken).GetRunResult().Diagnostics;
        var analyzed = await compilation.WithAnalyzers([new AuthorizationAnalyzer(), new OperationHostAnalyzer(), new EventHostAnalyzer()]).GetAnalyzerDiagnosticsAsync(cancellationToken);
        var reported = generated.Concat(analyzed).Where(it => it.Id is "LPAD1058" or "LPAD4011" || it.Id.StartsWith("LPAD6", StringComparison.Ordinal));
        await string.Join("; ", reported.OrderBy(it => it.Location.SourceSpan.Start).Select(it => $"{it.Id} {compilation.SyntaxTrees[0].GetText(cancellationToken).ToString(it.Location.SourceSpan)}")).Should().BeEqualTo(expected);
    }

    [Test]
    // LPAD6007: a phase before Keryx's first one, the check's own order, a method's order, one that says it comes after, and a notification's.
    [Arguments("[BehaviorOrder((Phase)(-1))]", "", "LPAD6007 Log")]
    [Arguments("[BehaviorOrder(Phase.Outermost, Order = int.MinValue)]", "", "LPAD6007 Log")]
    [Arguments("", "[BehaviorOrder((Phase)(-1))]", "LPAD6007 Log")]
    [Arguments("[BehaviorOrder((Phase)(-1))]", "[BehaviorOrder(Phase.Outermost)]", "")]
    [Arguments("[BehaviorOrder(Phase.Outermost, Order = int.MinValue), RunsAfter(typeof(AuthorizationCheck))]", "", "")]
    [Arguments("[BehaviorOrder(Phase.Outermost, Order = int.MinValue), RunsAfter(typeof(AuthorizationCheck))]", "[RunsAfter(typeof(object))]", "LPAD6007 Log")]
    [Arguments("[BehaviorOrder(Phase.Outermost)]", "", "")]
    [Arguments("", "", "")]
    public async Task Should_Report_A_Behavior_In_Front_Of_The_Check(string onClass, string onMethod, string expected)
    {
        var result = await Report(Behavior(onClass, onMethod) + Shared);

        await string.Join("; ", result.Select(On)).Should().BeEqualTo(expected);
        await result.All(diagnostic => diagnostic.Severity == DiagnosticSeverity.Warning).Should().BeTrue();
        // Wherever it is attached: to a handler of this project here, whose behavior is a library's.
        var library = Compile("Library", Behavior(onClass, onMethod).Replace("[GlobalBehavior]", "", StringComparison.Ordinal));
        var attached = await Report(
            $$"""static class A { [RequireSignedIn] public sealed record Request : IRequest<Result>; [Behavior(typeof(Log))] static Result Handle(Request request) => new Launch(""); }{{Shared}}""",
            libraries: library
        );
        await string.Join("; ", attached.Select(On)).Should().BeEqualTo(expected.Length == 0 ? "" : "LPAD6007 Behavior(typeof(Log))");
    }

    [Test]
    public async Task Should_Not_Report_A_Notification_Behavior()
    {
        const string source = """
            [NotificationBehavior, BehaviorOrder((Phase)(-1))]
            public static class Log
            {
                public static ValueTask Handle<TNotification, TNext>(TNotification notification, TNext next, CancellationToken cancellationToken) where TNotification : INotification where TNext : struct, INext => default;
            }
            """;

        await ( await Report(source) ).Should().BeEmpty();
        // One class for both, which is early for the notifications only.
        const string both = """
            public interface ILaunched : INotification;
            [RequestBehavior, NotificationBehavior]
            public static class Log
            {
                public static ValueTask<TResponse> Handle<TRequest, TResponse, TNext>(TRequest request, TNext next, CancellationToken cancellationToken) where TRequest : IRequest<TResponse> where TNext : struct, INext<TResponse> => next.InvokeAsync(cancellationToken);
                [BehaviorOrder((Phase)(-1))] public static ValueTask Handle<TNotification, TNext>(TNotification notification, TNext next, CancellationToken cancellationToken) where TNotification : ILaunched where TNext : struct, INext => default;
            }
            """;
        await ( await Report(both) ).Should().BeEmpty();
    }

    [Test]
    public async Task Should_Not_Report_A_Behavior_The_Application_Takes_Out() =>
        await ( await Report("[assembly: ExcludeBehavior(typeof(Log))]" + Behavior("[BehaviorOrder((Phase)(-1))]", "")) ).Should().BeEmpty();

    [Test]
    public async Task Should_Report_What_Lets_A_Request_Of_A_Library_Run()
    {
        // Built without its analyzers. Keryx attaches the behavior to every handler of the library.
        var library = Compile(
            "Library",
            $$"""
              [assembly: Behavior(typeof(Log))]
              public sealed record Launch;
              [AllowAnonymousRequest] public sealed record Request : IRequest<Launch>;
              public sealed record Launched : INotification;
              [Authorize] public static class Page { [Keryx.Internal.KeryxHandler(typeof(Launched), Keryx.Internal.HandlerKind.Notification)] public static class Handler; }
              [RequireSignedIn] public class Base;
              [Authorize] public static class Around { [RequireScope("a"), Keryx.Internal.KeryxHandler(typeof(Request), Keryx.Internal.HandlerKind.Request)] public static class Handler; }
              {{Behavior("[BehaviorOrder((Phase)(-1))]", "").Replace("[GlobalBehavior]", "", StringComparison.Ordinal).Replace(", GlobalBehavior", "", StringComparison.Ordinal)}}
              """
        );

        await Verify(( await Report("", true, libraries: library) ).Select(diagnostic => diagnostic.ToString()));
        await ( await Report("", libraries: library) ).Should().BeEmpty();
        // The library's class says nothing wrong until a handler derives from it.
        await ( await Report("static class A { [AllowAnonymousRequest] public sealed record Mine : IRequest<string>; } sealed class Handler : Base { string Handle(A.Mine request) => \"\"; }", libraries: library) ).Select(On)
           .Should()
           .BeEquivalentTo(["LPAD6004 Handler"]);
    }

    [Test]
    public async Task Should_Report_The_Missing_Package_For_A_Rule_Of_Another_Library()
    {
        // The library with the requests names nothing of the package.
        var contracts = Compile("Contracts", "[RequireSignedIn] public abstract record Base;");
        var library = Compile("Library", "public static class A { public sealed record Request : Base, IRequest; }", true, contracts);

        await ( await Report("", true, false, library, more: contracts) ).Select(On).Should().BeEquivalentTo(["LPAD6008"]);
    }

    [Test]
    public async Task Should_Report_What_A_Library_Leaves_To_Its_Host()
    {
        // The library was built without its analyzers.
        var library = Compile(
            "Library",
            $$"""
              public static class Forgotten { internal sealed record Request : IRequest<Launch>; }
              public static class Guarded { [RequireSignedIn] public sealed record Request : IRequest<Launch>; }
              public static class Open { [AllowAnonymousRequest] public sealed record Request : IRequest<Launch>; }
              public static class Received { public sealed record Message : IRequest<string>, IDeliveredRequest; }
              public abstract record Base : IRequest<Launch>;
              {{Behavior("[BehaviorOrder((Phase)(-1))]", "")}}
              public sealed record Launch;
              """
        );

        await Verify(( await Report("", true, libraries: library) ).Select(diagnostic => diagnostic.ToString()));
        await ( await Report("", libraries: library) ).Should().BeEmpty();
    }

    [Test]
    public async Task Should_Report_A_Behavior_A_Library_Attaches_To_Its_Handler()
    {
        // What Keryx writes into the library.
        var library = Compile(
            "Library",
            $$"""
              public sealed record Launch;
              [RequireSignedIn] public sealed record Request : IRequest<Launch>;
              [Keryx.Internal.KeryxHandler(typeof(Request), Keryx.Internal.HandlerKind.Request, Behaviors = new[] { typeof(Log) })] public static class Handler;
              {{Behavior("[BehaviorOrder((Phase)(-1))]", "").Replace("[GlobalBehavior]", "", StringComparison.Ordinal)}}
              """
        );

        await ( await Report("", true, libraries: library) ).Select(On).Should().BeEquivalentTo(["LPAD6007"]);
        await ( await Report("[assembly: ExcludeBehavior(typeof(Log))]", true, libraries: library) ).Should().BeEmpty();
    }

    [Test]
    public async Task Should_Report_The_Missing_Package_Only_In_A_Host_With_Guarded_Requests()
    {
        const string plain = "public sealed record Launch; public static class A { public sealed record Request : IRequest<Launch>; }";
        var guarded = Compile("Library", "public sealed record Launch; [RequireSignedIn] public abstract record Base; public static class A { public sealed record Request : Base, IRequest<Launch>; [AllowAnonymousRequest] public sealed record Open : IRequest<Launch>; }");

        await Verify(( await Report(plain, true, false, guarded) ).Select(diagnostic => diagnostic.ToString()));
        await ( await Report(plain, false, false, guarded) ).Should().BeEmpty();
        await ( await Report("", true, false, Compile("Library", plain, false)) ).Should().BeEmpty();
        // Every mistake there is without the package's own attributes.
        await ( await Report("[Authorize] public static class A { [Authorize] public sealed record Request : IRequest<string>; }" + Behavior("[BehaviorOrder((Phase)(-1))]", ""), true, false) ).Should().BeEmpty();
    }

    [Test]
    public async Task Should_Report_A_Web_Application_In_Which_Nobody_Is_Signed_In()
    {
        const string provider = "public sealed class Callers : ICallerProvider { public ValueTask<System.Security.Claims.ClaimsPrincipal?> GetCallerAsync(CancellationToken cancellationToken) => default; }";
        var guarded = Compile("Library", "public static class A { [RequireSignedIn] public sealed record Request : IRequest<string>; }");

        await Verify(( await Report("", true, libraries: guarded, web: true) ).Select(diagnostic => diagnostic.ToString()));
        // A worker, a library, and applications that say themselves who the caller is.
        await ( await Report("", true, libraries: guarded) ).Should().BeEmpty();
        await ( await Report("", libraries: guarded, web: true) ).Should().BeEmpty();
        await ( await Report(provider, true, libraries: guarded, web: true) ).Should().BeEmpty();
        await ( await Report("", true, libraries: Compile("Callers", provider), web: true) ).Should().BeEmpty();
        // With the package for ASP.NET Core.
        await ( await Report("namespace Rocket.Surgery.LaunchPad.Authorization.AspNetCore { public sealed class RequireAccessOfAttribute<T> : Attribute; }", true, libraries: guarded, web: true) ).Should().BeEmpty();
    }

    [Test]
    public async Task Should_Say_What_To_Do()
    {
        var result = await Report(
            """
            [assembly: ExcludeBehavior(typeof(AuthorizationCheck))]
            [RequireScope("a")] public abstract record Guarded;
            static class Forgotten { public sealed record Request : IRequest<Result>; }
            static class NoUnion { [RequireSignedIn] public sealed record Request : IRequest<Launch>; }
            static class HalfUnion { [RequireSignedIn] public sealed record Request : IRequest<Half>; }
            union Half(Launch, Forbidden);
            static class Blank { [RequireScope("a b"), RequireAnyScope, RequirePolicy("")] public sealed record Request : IRequest<Result>; }
            [RequireSignedIn] static class Around { [RequireSignedIn] public sealed record Request : IRequest<Result>; }
            [RequireSignedIn] sealed record Launched : INotification;
            [RequireSignedIn] sealed class Settings;
            [AllowAnonymousRequest] abstract record Open;
            static class OnGuarded { [AllowAnonymousRequest] public sealed record Request : Guarded, IRequest<Result>; }
            static class Foreign { [Authorize("Crew")] public sealed record Request : IRequest<Result>; }
            static class Wide { [RequireAnyScope("a1", "a2", "a3", "a4", "a5"), RequireAnyScope("b1", "b2", "b3", "b4")] public sealed record Request : IRequest<Result>; }
            static class Edit
            {
                [RequireScope("a", "b"), RequirePolicy("Crew")] public sealed record Full : IRequest<Result>;
                [RequireSignedIn] public sealed record Patch : IRequest<Result>, IPropertyTracking<Full> { public Full ApplyChanges(Full state) => state; public void ResetChanges() { } }
            }
            """
          + Behavior("[BehaviorOrder((Phase)(-1))]", "")
          + Shared
        );

        await Verify(result.Select(diagnostic => $"{On(diagnostic)}\n  {diagnostic.GetMessage(CultureInfo.InvariantCulture)}"));
    }

    [Test]
    // As the Razor compiler writes a component: with a header that says it is generated.
    public async Task Should_Report_Requests_In_Generated_Code()
    {
        var result = await Report("// <auto-generated/>\npublic class Page { private sealed record Request : IRequest<Launch>; [Authorize] private sealed record Other : IRequest<Launch>; }" + Shared, path: "Page_razor.g.cs");

        await result.Select(On).Should().BeEquivalentTo(["LPAD6001 Request", "LPAD6014 Authorize"], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(
        "LPAD6001",
        """
        static class A
        {
            /// <summary>Launches.</summary>
            public sealed record Request : IRequest<Result>;
        }
        """,
        """
        static class A
        {
            /// <summary>Launches.</summary>
            [RequireScope("")]
            public sealed record Request : IRequest<Result>;
        }
        """
    )]
    [Arguments(
        "LPAD6004",
        """
        /// <summary>A launch.</summary>
        [RequireScope("a", "b")]
        static class A
        {
            [Obsolete]
            public sealed record Request : IRequest<Result>;
        }
        """,
        """
        /// <summary>A launch.</summary>
        static class A
        {
            [Obsolete]
            [RequireScope("a", "b")]
            public sealed record Request : IRequest<Result>;
        }
        """
    )]
    [Arguments(
        "LPAD6005",
        """
        static class A
        {
            [RequireScope("a", "b\"")]
            [RequirePolicy("Crew")]
            public sealed record Full : IRequest<Result>;

            [RequireAnyScope("c")]
            public sealed record Patch : IRequest<Result>, IPropertyTracking<Full> { public Full ApplyChanges(Full state) => state; public void ResetChanges() { } }
        }
        """,
        """
        static class A
        {
            [RequireScope("a", "b\"")]
            [RequirePolicy("Crew")]
            public sealed record Full : IRequest<Result>;

            [RequireAnyScope("c")]
            [RequireScope("a", "b\"")]
            [RequirePolicy("Crew")]
            public sealed record Patch : IRequest<Result>, IPropertyTracking<Full> { public Full ApplyChanges(Full state) => state; public void ResetChanges() { } }
        }
        """
    )]
    [Arguments("LPAD6006", "[assembly: ExcludeBehavior(typeof(AuthorizationCheck))]\n[assembly: CLSCompliant(false)]\n", "[assembly: CLSCompliant(false)]\n")]
    [Arguments(
        "LPAD6002",
        "union Half(Launch, Forbidden);\nstatic class A { [RequireSignedIn] public sealed record Request : IRequest<Half?>; }\n",
        "union Half(Launch, Forbidden, Unauthorized);\nstatic class A { [RequireSignedIn] public sealed record Request : IRequest<Half?>; }\n"
    )]
    public async Task Should_Fix(string id, string source, string expected)
    {
        var (text, titles) = await Fix(id, source + Shared);

        await titles.Should().HaveCount(1);
        await text.Should().BeEqualTo(expected + Shared);
        // What the fix wrote is no longer that mistake.
        await ( await Report(text) ).Select(diagnostic => diagnostic.Id).Should().NotContain(id);
    }

    [Test]
    public async Task Should_Leave_The_Scope_To_A_Person()
    {
        var (text, _) = await Fix("LPAD6001", "static class A { public sealed record Request : IRequest<Result>; }" + Shared);

        await ( await Report(text) ).Select(diagnostic => diagnostic.Id).Should().BeEquivalentTo(["LPAD6003"]);
    }

    [Test]
    // Two requests could be meant, or none.
    [Arguments("LPAD6004", "[RequireSignedIn] static class A { public sealed record Request : IRequest<Result>; public sealed record Other : IRequest<Result>; }")]
    [Arguments("LPAD6004", "[RequireSignedIn] sealed class Settings;")]
    // Not a union, and one that is written by hand.
    [Arguments("LPAD6002", "static class A { [RequireSignedIn] public sealed record Request : IRequest<Launch>; }")]
    // Which rule replaces another, or an attribute, is a decision.
    [Arguments("LPAD6009", "static class A { [AllowAnonymousRequest, RequireSignedIn] public sealed record Request : IRequest<Result>; }")]
    [Arguments("LPAD6014", "static class A { [Authorize] public sealed record Request : IRequest<Result>; }")]
    [Arguments("LPAD6003", """static class A { [RequireScope("")] public sealed record Request : IRequest<Result>; }""")]
    public async Task Should_Offer_No_Fix(string id, string source) => await ( await Fix(id, source + Shared) ).Titles.Should().BeEmpty();

    [Test]
    // dotnet format fixes nothing that has no fix all.
    public async Task Should_Fix_Nothing_All_At_Once() => await Fixes.All(fix => fix.GetFixAllProvider() is null).Should().BeTrue();

    // Its own build reports it, and an application can't change it.
    [Test]
    public async Task Should_Leave_The_Event_Hosts_Of_A_Library_To_It()
    {
        var library = Compile("Library", "public sealed record Launched; [EventHost(EventTransport.SignalR), Sends<Launched>] public static partial class LaunchEvents;");
        await ( await Report("", true, true, library) ).Should().BeEmpty();
    }

    [Test]
    public async Task Should_Say_To_Move_The_Request_And_Not_The_Rule_Of_An_Event_Host()
    {
        const string Source = """[EventHost(EventTransport.SignalR, Policy = ["Crew"]), Sends<Launch>, RequireScope("a")] static partial class LaunchEvents { [RequireSignedIn] public sealed record Request : IRequest<Result>; }""" + Shared;
        var diagnostic = ( await Report(Source) ).Single();
        await diagnostic.GetMessage(CultureInfo.InvariantCulture).Should().Contain("move the request out of the host");
        await ( await Fix("LPAD6004", Source) ).Titles.Should().BeEmpty();
    }

    // The endpoint is all that guards the events, in a library too.
    [Test]
    [Arguments("""[EventHost(EventTransport.ServerSentEvents), Sends<Launch>, RequireScope("a"), RequireSignedIn] static partial class LaunchEvents;""", """LPAD6010 RequireScope("a")""")]
    [Arguments("[EventHost(EventTransport.SignalR), Sends<Launch>, RequireSignedIn] static partial class LaunchEvents;", "LPAD6010 RequireSignedIn")]
    [Arguments("[EventHost(EventTransport.SignalR), Sends<Launch>] static partial class LaunchEvents;", "LPAD6012 LaunchEvents")]
    [Arguments("[EventHost(EventTransport.AzureServiceBus), Sends<Launch>] static partial class LaunchEvents;", "")]
    public async Task Should_Report_An_Event_Host_Whose_Rules_Nothing_Asks(string source, string expected)
    {
        var compilation = Create("Library", source + Shared, true, "Program.cs");
        compilation = WithoutAspNetCorePackage(compilation);
        var diagnostics = await compilation.WithAnalyzers([new AuthorizationAnalyzer()]).GetAnalyzerDiagnosticsAsync(TestContext.Current!.Execution.CancellationToken);
        await string.Join("; ", diagnostics.OrderBy(diagnostic => diagnostic.Location.SourceSpan.Start).Select(On)).Should().BeEqualTo(expected);
    }

    private static readonly CodeFixProvider[] Fixes = [new AccessRuleCodeFix(), new RefusalCasesCodeFix()];

    private static string Behavior(string onClass, string onMethod) =>
        $$"""

          [RequestBehavior, GlobalBehavior]{{onClass}}
          public static class Log
          {
              {{onMethod}}
              public static ValueTask<TResponse> Handle<TRequest, TResponse, TNext>(TRequest request, TNext next, CancellationToken cancellationToken) where TRequest : IRequest<TResponse> where TNext : struct, INext<TResponse> => next.InvokeAsync(cancellationToken);
          }
          """;

    private static string On(Diagnostic diagnostic) =>
        diagnostic.Location.SourceTree is { } tree ? $"{diagnostic.Id} {tree.GetText().ToString(diagnostic.Location.SourceSpan)}" : diagnostic.Id;

    private static readonly CSharpParseOptions Parse = new(LanguageVersion.Preview, preprocessorSymbols: ["NET7_0_OR_GREATER"]);

    private static readonly MetadataReference[] WithPackage =
        [.. ReferenceAssemblies.Files.Where(path => Path.GetFileNameWithoutExtension(path) is not ( "Analyzers.Tests" or "Generators.TestSupport" )).Select(ReferenceAssemblies.Of)];
    private static readonly MetadataReference[] WithoutPackage = [.. WithPackage.Where(reference => Path.GetFileNameWithoutExtension(reference.Display) is not ( Package or Package + ".AspNetCore" ))];

    private static CSharpCompilation WithoutAspNetCorePackage(CSharpCompilation compilation) =>
        compilation.RemoveReferences(compilation.References.Where(reference => Path.GetFileNameWithoutExtension(reference.Display) == Package + ".AspNetCore"));

    private static MetadataReference[] References(bool package) => package ? WithPackage : WithoutPackage;

    private static CSharpCompilation Create(string name, string source, bool package, string path, params MetadataReference[] libraries)
    {
        var usings = package ? Usings : Usings.Replace($"using {Package};", "", StringComparison.Ordinal);
        // The header of generated code comes first.
        var text = source.StartsWith("// <auto-generated/>", StringComparison.Ordinal) ? "// <auto-generated/>\n" + usings + source["// <auto-generated/>".Length..] : usings + source;
        var compilation = CSharpCompilation.Create(
            name,
            [CSharpSyntaxTree.ParseText(text, Parse, path)],
            [.. References(package), .. libraries],
            new(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable)
        );
        _ = CSharpGeneratorDriver.Create([new AttributesGenerator().AsSourceGenerator(), new EventAttributesGenerator().AsSourceGenerator()], parseOptions: Parse).RunGeneratorsAndUpdateCompilation(compilation, out var updated, out _);
        return (CSharpCompilation)updated;
    }

    private static MetadataReference Compile(string name, string source, bool package = true, params MetadataReference[] libraries) =>
        Create(name, source, package, "Library.cs", libraries).ToAssemblyReference();

    private static async Task<ImmutableArray<Diagnostic>> Report(string source, bool host = false, bool package = true, MetadataReference? libraries = null, string path = "Program.cs", MetadataReference? more = null, bool web = false)
    {
        var compilation = Create("Application", source, package, path, [.. new[] { libraries, more }.OfType<MetadataReference>()]);
        // What a web application is told is about this package, which the test project references.
        if (web) compilation = WithoutAspNetCorePackage(compilation);
        var errors = compilation.GetDiagnostics(TestContext.Current!.Execution.CancellationToken).Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ToArray();
        if (errors.Length > 0) throw new InvalidOperationException(string.Join("\n", errors.Select(error => error.ToString())));

        var options = new AnalyzerOptions([], new HostOptions(host, web));
        var diagnostics = await compilation.WithAnalyzers([new AuthorizationAnalyzer()], options).GetAnalyzerDiagnosticsAsync(TestContext.Current!.Execution.CancellationToken);
        return [.. diagnostics.OrderBy(diagnostic => diagnostic.Location.SourceSpan.Start).ThenBy(diagnostic => diagnostic.Id, StringComparer.Ordinal).ThenBy(diagnostic => diagnostic.ToString(), StringComparer.Ordinal)];
    }

    private static async Task<(string Text, string[] Titles)> Fix(string id, string source)
    {
        var cancellationToken = TestContext.Current!.Execution.CancellationToken;
        using var workspace = new AdhocWorkspace();
        var project = workspace
                     .AddProject("Application", LanguageNames.CSharp)
                     .WithMetadataReferences(References(true))
                     .WithParseOptions(Parse)
                     .WithCompilationOptions(new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        var generated = Create("Attributes", "", true, "Attributes.cs").SyntaxTrees.Skip(1).ToArray();
        for (var index = 0; index < generated.Length; index++) project = project.AddDocument($"Attributes{index}.g.cs", await generated[index].GetTextAsync(cancellationToken)).Project;
        var document = project.AddDocument("Program.cs", SourceText.From(Usings + source), filePath: "Program.cs");
        var compilation = await document.Project.GetCompilationAsync(cancellationToken);
        var diagnostics = await compilation!.WithAnalyzers([new AuthorizationAnalyzer()]).GetAnalyzerDiagnosticsAsync(cancellationToken);
        var diagnostic = diagnostics.First(diagnostic => diagnostic.Id == id);

        var actions = new List<CodeAction>();
        foreach (var fix in Fixes.Where(fix => fix.FixableDiagnosticIds.Contains(id)))
        {
            await fix.RegisterCodeFixesAsync(new(document, diagnostic, (action, _) => actions.Add(action), cancellationToken));
        }

        if (actions.Count == 0) return ("", []);
        var changed = ( await actions[0].GetOperationsAsync(cancellationToken) ).OfType<ApplyChangesOperation>().Single().ChangedSolution;
        var text = await changed.GetDocument(document.Id)!.GetTextAsync(cancellationToken);
        return (text.ToString()[Usings.Length..], [.. actions.Select(action => action.Title)]);
    }

    private sealed class HostOptions(bool isHost, bool isWeb) : AnalyzerConfigOptionsProvider
    {
        public override AnalyzerConfigOptions GlobalOptions { get; } = new Options(isHost, isWeb);
        public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => GlobalOptions;
        public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => GlobalOptions;

        private sealed class Options(bool isHost, bool isWeb) : AnalyzerConfigOptions
        {
            public override bool TryGetValue(string key, [NotNullWhen(true)] out string? value)
            {
                value = key switch
                {
                    "build_property.KeryxHost" => isHost ? "true" : "false",
                    "build_property.UsingMicrosoftNETSdkWeb" => isWeb ? "true" : "",
                    _ => null,
                };
                return value is { };
            }
        }
    }
}
