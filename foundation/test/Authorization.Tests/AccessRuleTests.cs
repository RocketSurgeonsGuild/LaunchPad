using System.Security.Claims;

using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;

namespace Authorization.Tests;

/// <summary>What each rule asks of a caller, and where a caller's scopes come from.</summary>
public class AccessRuleTests
{
    private const string LongScopeClaim = "http://schemas.microsoft.com/identity/claims/scope";

    private static async Task<bool> Passes(Keryx.IRequest<Result> request, ClaimsPrincipal caller, Action<RoleScopes>? roles = null)
    {
        await using var application = await Application.Create(services => services.Configure<AccessRuleOptions>(options => roles?.Invoke(options.RoleScopes)));
        var answer = await application.Send(request, caller);
        await ( answer.Value is Launch or Forbidden ).Should().BeTrue();
        await application.Handled.Should().BeEqualTo(answer.Value is Launch ? 1 : 0);
        return answer.Value is Launch;
    }

    [Test]
    [Arguments("scope", "rockets:write", true)]
    [Arguments("scp", "rockets:write", true)]
    [Arguments(LongScopeClaim, "rockets:write", true)]
    [Arguments("scope", "openid rockets:write profile", true)]
    [Arguments("scope", " rockets:write  ", true)]
    [Arguments("scope", "rockets:writer", false)]
    [Arguments("scope", "Rockets:Write", false)]
    [Arguments("scope", "rockets:write,rockets:read", false)]
    [Arguments("scope", "rockets:*", false)]
    [Arguments("scope", "", false)]
    [Arguments("permissions", "rockets:write", false)]
    public async Task Should_Read_Scopes(string claim, string value, bool passes) =>
        await ( await Passes(new NeedsScope.Request(), Callers.Named("alice", (claim, value))) ).Should().BeEqualTo(passes);

    [Test]
    public async Task Should_Read_The_Scopes_Of_Every_Claim()
    {
        await ( await Passes(new NeedsTwoScopes.Request(), Callers.Named("alice", ("scope", "rockets:read"), ("scope", "rockets:write"))) ).Should().BeTrue();
        await ( await Passes(new NeedsTwoScopes.Request(), Callers.Named("alice", ("scope", "rockets:read"), ("scp", "rockets:write"))) ).Should().BeTrue();
        await ( await Passes(new NeedsTwoScopes.Request(), Callers.WithScopes("rockets:read")) ).Should().BeFalse();
    }

    [Test]
    public async Task Should_Read_The_Scopes_Of_Every_Identity_That_Is_Signed_In()
    {
        var caller = new ClaimsPrincipal([Callers.Identity("alice", ("scope", "rockets:read")), Callers.Identity("alice", ("scope", "rockets:write")),]);
        await ( await Passes(new NeedsTwoScopes.Request(), caller) ).Should().BeTrue();

        var half = new ClaimsPrincipal([Callers.Identity("alice", ("scope", "rockets:read")), new ClaimsIdentity([new("scope", "rockets:write"),]),]);
        await ( await Passes(new NeedsTwoScopes.Request(), half) ).Should().BeFalse();
    }

    [Test]
    [Arguments("rockets:read", true)]
    [Arguments("rockets:write", true)]
    [Arguments("launches:write", false)]
    public async Task Should_Take_Any_Of_The_Scopes(string scope, bool passes) =>
        await ( await Passes(new NeedsAnyScope.Request(), Callers.WithScopes(scope)) ).Should().BeEqualTo(passes);

    [Test]
    [Arguments("rockets:read rockets:write launches:write", true)]
    [Arguments("rockets:write launches:write", false)]
    [Arguments("rockets:read launches:write", false)]
    [Arguments("rockets:read rockets:write", false)]
    public async Task Should_Ask_Every_Rule_Of_The_Request_And_Its_Base_Classes(string scopes, bool passes) =>
        await ( await Passes(new Stacked.Request(), Callers.WithScopes(scopes)) ).Should().BeEqualTo(passes);

    [Test]
    public async Task Should_Let_Anyone_Signed_In_Pass_RequireSignedIn() => await ( await Passes(new NeedsSignIn.Request(), Callers.Named("alice")) ).Should().BeTrue();

    [Test]
    public async Task Should_Ask_A_Policy()
    {
        await ( await Passes(new NeedsPolicy.Request(), Callers.Named("alice", ("crew", "yes"))) ).Should().BeTrue();
        await ( await Passes(new NeedsPolicy.Request(), Callers.Named("alice")) ).Should().BeFalse();
    }

    [Test]
    public async Task Should_Give_A_Policy_The_Whole_Caller_As_AspNetCore_Does()
    {
        // What a claims transformation adds is often an identity without an authentication type.
        var transformed = new ClaimsPrincipal([Callers.Identity("alice"), new ClaimsIdentity([new("crew", "yes"),]),]);
        await ( await Passes(new NeedsPolicy.Request(), transformed) ).Should().BeTrue();
    }

    [Test]
    public async Task Should_Not_Count_Roles_By_Default() =>
        await ( await Passes(new NeedsScope.Request(), Callers.Named("service", (ClaimTypes.Role, "rockets:write"), (ClaimTypes.Role, "Rockets.Operator"))) ).Should().BeFalse();

    [Test]
    public async Task Should_Count_Listed_Roles_Only_Without_A_Scope_Claim()
    {
        static void Operator(RoleScopes roles) => roles.Add("Rockets.Operator", "rockets:read").Add("Rockets.Operator", "rockets:write");
        var role = (ClaimTypes.Role, "Rockets.Operator");

        await ( await Passes(new NeedsTwoScopes.Request(), Callers.Named("service", role), Operator) ).Should().BeTrue();
        await ( await Passes(new NeedsTwoScopes.Request(), Callers.Named("service", (ClaimTypes.Role, "rockets.operator")), Operator) ).Should().BeFalse();
        await ( await Passes(new NeedsTwoScopes.Request(), Callers.Named("alice", role, ("scope", "rockets:read")), Operator) ).Should().BeFalse();
        await ( await Passes(new NeedsTwoScopes.Request(), Callers.Named("alice", role, (LongScopeClaim, "openid")), Operator) ).Should().BeFalse();
        // An empty claim is one too.
        await ( await Passes(new NeedsTwoScopes.Request(), Callers.Named("alice", role, ("scope", "")), Operator) ).Should().BeFalse();
        // The scope claim of one identity is enough to leave the roles of another out.
        var cookieAndToken = new ClaimsPrincipal([Callers.Identity("alice", role), Callers.Identity("alice", ("scope", "openid")),]);
        await ( await Passes(new NeedsTwoScopes.Request(), cookieAndToken, Operator) ).Should().BeFalse();
        // Nor do roles add to a claim that says less, whoever makes it.
        var halfSignedIn = new ClaimsPrincipal([Callers.Identity("alice", role), new ClaimsIdentity([new("scope", "rockets:read"),]),]);
        await ( await Passes(new NeedsTwoScopes.Request(), halfSignedIn, Operator) ).Should().BeFalse();
        // Nor does a role count that nobody signed in with.
        var claimed = new ClaimsPrincipal([Callers.Identity("alice"), new ClaimsIdentity([new(ClaimTypes.Role, "Rockets.Operator"),]),]);
        await ( await Passes(new NeedsTwoScopes.Request(), claimed, Operator) ).Should().BeFalse();
    }

    [Test]
    public async Task Should_Read_Roles_From_The_Claim_The_Identity_Names()
    {
        var identity = new ClaimsIdentity([new("roles", "Rockets.Operator"),], "Test", "name", "roles");
        await ( await Passes(new NeedsScope.Request(), new(identity), roles => roles.Add("Rockets.Operator", "rockets:write")) ).Should().BeTrue();
    }

    [Test]
    public async Task Should_Not_Take_A_Scope_Or_A_Policy_That_Can_Not_Exist()
    {
        await Assert.That(() => new RequireScopeAttribute()).Throws<ArgumentException>();
        await Assert.That(() => new RequireAnyScopeAttribute()).Throws<ArgumentException>();
        await Assert.That(() => new RequireScopeAttribute(null!)).Throws<ArgumentNullException>();
        foreach (var blank in new[] { null!, "", " ", "rockets:read rockets:write", "rockets:read\t", })
        {
            await Assert.That(() => new RequireScopeAttribute("rockets:read", blank)).Throws<ArgumentException>();
            await Assert.That(() => new RequireAnyScopeAttribute("rockets:read", blank)).Throws<ArgumentException>();
            await Assert.That(() => new AccessRuleOptions().RoleScopes.Add("Operator", blank)).Throws<ArgumentException>();
        }

        foreach (var blank in new[] { null!, "", " ", }) await Assert.That(() => new RequirePolicyAttribute(blank)).Throws<ArgumentException>();
        await Assert.That(() => new AccessRuleOptions().RoleScopes.Add("Operator")).Throws<ArgumentException>();
        await Assert.That(() => new AccessRuleOptions().RoleScopes.Add("", "rockets:read")).Throws<ArgumentException>();
    }

    [Test]
    public async Task Should_Not_Change_A_Rule_After_It_Was_Written()
    {
        string[] scopes = ["rockets:write"];
        var rule = new RequireScopeAttribute(scopes);
        scopes[0] = "rockets:read";
        await rule.Scopes.Should().BeEquivalentTo(["rockets:write",]);
        await Assert.That(() => ( (IList<string>)rule.Scopes )[0] = "rockets:read").Throws<NotSupportedException>();

        // Settings the mediator would not ask.
        IAuthorizeData policy = new RequirePolicyAttribute("Crew");
        await Assert.That(() => policy.Policy = "").Throws<NotSupportedException>();
        await Assert.That(() => policy.Roles = "Admin").Throws<NotSupportedException>();
        await Assert.That(() => policy.AuthenticationSchemes = "Bearer").Throws<NotSupportedException>();
    }

    [Test]
    public async Task Should_Count_The_Applications_Own_Handler_For_Access_Rules()
    {
        await using var application = await Application.Create(services => services.AddSingleton<IAuthorizationHandler, AdministratorsPass>());
        await ( ( await application.Send(new NeedsScope.Request(), Callers.Named("root")) ).Value is Launch ).Should().BeTrue();
        await ( ( await application.Send(new NeedsScope.Request(), Callers.Named("alice")) ).Value is Forbidden ).Should().BeTrue();
        // Not even they pass a request that states nothing.
        await ( ( await application.Send(new SaysNothing.Request(), Callers.Named("root")) ).Value is Forbidden ).Should().BeTrue();
    }

    private sealed class AdministratorsPass : IAuthorizationHandler
    {
        public Task HandleAsync(AuthorizationHandlerContext context)
        {
            if (context.User.Identity?.Name != "root") return Task.CompletedTask;
            foreach (var requirement in context.PendingRequirements.ToArray()) context.Succeed(requirement);
            return Task.CompletedTask;
        }
    }
}
