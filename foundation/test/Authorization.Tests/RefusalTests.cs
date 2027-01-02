using System.Security.Claims;

using Keryx;

using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;

namespace Authorization.Tests;

/// <summary>What must never let a request through: each test takes one piece away or breaks it, and sees the request refused.</summary>
public class RefusalTests
{
    private static readonly ClaimsPrincipal Everything = Callers.Named("alice", ("scope", "rockets:read rockets:write launches:write"), ("crew", "yes"));

    private static async Task IsForbidden(Application application, IRequest<Result> request, ClaimsPrincipal? caller, string reason, LogLevel level = LogLevel.Error)
    {
        var answer = await application.Send(request, caller);
        await ( answer.Value as Forbidden ).Should().NotBeNull();
        await application.Handled.Should().BeEqualTo(0);
        var (logged, text) = application.Log.Messages.Single();
        await logged.Should().BeEqualTo(level);
        await text.Should().Contain(reason);
    }

    private static async Task IsUnauthorized(Application application, IRequest<Result> request, ClaimsPrincipal? caller)
    {
        var answer = await application.Send(request, caller);
        await ( answer.Value as Unauthorized ).Should().NotBeNull();
        await application.Handled.Should().BeEqualTo(0);
    }

    [Test]
    public async Task Should_Refuse_A_Request_Without_A_Rule()
    {
        await using var application = await Application.Create();
        await IsForbidden(application, new SaysNothing.Request(), Everything, "no_rule");
    }

    [Test]
    public async Task Should_Refuse_A_Request_Whose_Base_Class_Is_Open()
    {
        await using var application = await Application.Create();
        await IsForbidden(application, new DerivedFromOpen.Request(), Everything, "no_rule");
    }

    [Test]
    public async Task Should_Refuse_A_Request_When_Its_Policy_Is_Missing()
    {
        await using var application = await Application.Create();
        await IsForbidden(application, new NeedsMissingPolicy.Request(), Everything, "policy_not_found");
    }

    [Test]
    public async Task Should_Refuse_A_Policy_That_Names_Authentication_Schemes()
    {
        await using var application = await Application.Create(
            services => services.Configure<AuthorizationOptions>(options => options.AddPolicy("Misspelled", policy => policy.RequireAuthenticatedUser().AddAuthenticationSchemes("Bearer")))
        );
        await IsForbidden(application, new NeedsMissingPolicy.Request(), Everything, "policy_with_schemes");
    }

    [Test]
    public async Task Should_Refuse_A_Policy_That_Asks_For_Nothing()
    {
        await using var application = await Application.Create(
            services =>
            {
                services.AddSingleton<IAuthorizationPolicyProvider, EmptyPolicies>();
                services.AddTransient<IAuthorizationService, EverybodyPasses>();
            }
        );
        await IsForbidden(application, new NeedsMissingPolicy.Request(), Everything, "no_requirement");
    }

    [Test]
    public async Task Should_Refuse_A_Policy_Whose_Handler_Is_Missing()
    {
        await using var application = await Application.Create(
            services => services.Configure<AuthorizationOptions>(options => options.AddPolicy("Misspelled", policy => policy.AddRequirements(new NobodyHandlesThis())))
        );
        await IsForbidden(application, new NeedsMissingPolicy.Request(), Everything, "rule_not_met", LogLevel.Information);
    }

    [Test]
    public async Task Should_Refuse_A_Policy_That_Expects_A_Resource()
    {
        await using var application = await Application.Create(
            services => services.Configure<AuthorizationOptions>(options => options.AddPolicy("Misspelled", policy => policy.RequireAssertion(context => context.Resource is { })))
        );
        await IsForbidden(application, new NeedsMissingPolicy.Request(), Everything, "rule_not_met", LogLevel.Information);
    }

    [Test]
    public async Task Should_Refuse_A_Scope_Rule_When_Its_Handler_Is_Missing()
    {
        await using var application = await Application.Create(services => services.RemoveAll<IAuthorizationHandler>());
        await IsForbidden(application, new NeedsScope.Request(), Everything, "rule_not_met", LogLevel.Information);
    }

    [Test]
    public async Task Should_Fail_When_The_Authorization_Service_Is_Missing()
    {
        await using var application = await Application.Create(services => services.RemoveAll<IAuthorizationService>());
        await Assert.That(async () => await application.Send(new NeedsScope.Request(), Everything)).Throws<InvalidOperationException>();
        await application.Handled.Should().BeEqualTo(0);
    }

    [Test]
    public async Task Should_Fail_Every_Request_Of_An_Application_That_Applies_No_Joints()
    {
        await using var services = new ServiceCollection().AddKeryx().AddSingleton<Handled>().BuildServiceProvider(true);
        await using var scope = services.CreateAsyncScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        await Assert.That(async () => await sender.Send(new NeedsScope.Request())).Throws<InvalidOperationException>();
        await Assert.That(async () => await sender.Send(new Open.Request())).Throws<InvalidOperationException>();
        await Assert.That(async () => await sender.Send(new ScrubLaunch.Request())).Throws<InvalidOperationException>();
        await Assert.That(async () => await sender.Stream(new WatchLaunches.Request()).ToListAsync()).Throws<InvalidOperationException>();
        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(0);
    }

    [Test]
    public async Task Should_Refuse_When_Nothing_Says_Who_The_Caller_Is()
    {
        await using var application = await Application.Create(services => services.RemoveAll<ICallerProvider>());
        await IsUnauthorized(application, new NeedsScope.Request(), Everything);
    }

    [Test]
    public async Task Should_Refuse_When_There_Is_No_Caller()
    {
        await using var application = await Application.Create();
        await IsUnauthorized(application, new NeedsScope.Request(), null);
    }

    [Test]
    public async Task Should_Not_Believe_The_Claims_Of_An_Anonymous_Caller()
    {
        await using var application = await Application.Create();
        await IsUnauthorized(application, new NeedsScope.Request(), Callers.Anonymous(("scope", "rockets:write")));
    }

    // As ASP.NET Core has it for a request nobody signed in for: a principal is there, and may have claims.
    [Test]
    public async Task Should_Refuse_Each_Kind_Of_Request_Of_An_Anonymous_Caller()
    {
        var anonymous = Callers.Anonymous(("sub", "mallory"), ("scope", "rockets:read rockets:write launches:write"), ("crew", "yes"));
        await using var application = await Application.Create();
        await IsUnauthorized(application, new NeedsSignIn.Request(), anonymous);
        await Assert.That(async () => await application.Send(new ScrubLaunch.Request(), anonymous)).Throws<NotAuthenticatedException>();
        await using var scope = application.Scope(anonymous);
        await Assert.That(async () => await scope.ServiceProvider.GetRequiredService<ISender>().Stream(new WatchLaunches.Request()).ToListAsync()).Throws<NotAuthenticatedException>();

        await application.Handled.Should().BeEqualTo(0);
        await application.Log.Messages.Count.Should().BeEqualTo(3);
        await application.Log.Messages.Should().All(message => message.Text.Contains(" from nobody because of ", StringComparison.Ordinal) && message.Text.EndsWith(": not_signed_in", StringComparison.Ordinal));
    }

    [Test]
    public async Task Should_Fail_When_The_Caller_Provider_Throws()
    {
        await using var application = await Application.Create(services => services.AddScoped<ICallerProvider, BrokenProvider>());
        await Assert.That(async () => await application.Send(new NeedsScope.Request(), Everything)).Throws<TimeoutException>();
        await Assert.That(async () => await application.Send(new Open.Request(), Everything)).Throws<TimeoutException>();
        await application.Handled.Should().BeEqualTo(0);
    }

    [Test]
    public async Task Should_Fail_When_A_Policys_Handler_Throws()
    {
        await using var application = await Application.Create(
            services => services.Configure<AuthorizationOptions>(options => options.AddPolicy("Misspelled", policy => policy.RequireAssertion(bool (_) => throw new TimeoutException())))
        );
        await Assert.That(async () => await application.Send(new NeedsMissingPolicy.Request(), Everything)).Throws<TimeoutException>();
        await application.Handled.Should().BeEqualTo(0);
    }

    [Test]
    public async Task Should_Throw_When_Nothing_Can_Answer_The_Refusal()
    {
        await using var application = await Application.Create();
        await Assert.That(async () => await application.Send(new CannotAnswer.Request(), null)).Throws<NotAuthenticatedException>();

        await using var without = await Application.Create(services => services.RemoveAll<IAuthorizationRefusal<Result>>());
        await Assert.That(async () => await without.Send(new NeedsScope.Request(), Callers.WithScopes(""))).Throws<NotAuthorizedException>();
        await ( application.Handled + without.Handled ).Should().BeEqualTo(0);
    }

    [Test]
    public async Task Should_Refuse_A_Struct_Request_With_A_Nullable_Response()
    {
        await using var application = await Application.Create();
        await Assert.That(async () => await application.Send(new CountRockets.Request(), null)).Throws<NotAuthenticatedException>();
        await application.Handled.Should().BeEqualTo(0);
        await ( await application.Send(new CountRockets.Request(), Everything) ).Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Refuse_A_Request_With_No_Response_By_Throwing()
    {
        await using var application = await Application.Create();
        await Assert.That(async () => await application.Send(new ScrubLaunch.Request(), null)).Throws<NotAuthenticatedException>();
        await Assert.That(async () => await application.Send(new ScrubLaunch.Request(), Callers.WithScopes("rockets:read"))).Throws<NotAuthorizedException>();
        await application.Handled.Should().BeEqualTo(0);
        await application.Send(new ScrubLaunch.Request(), Everything);
        await application.Handled.Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Refuse_A_Stream_When_Its_First_Item_Is_Asked_For()
    {
        await using var application = await Application.Create();
        await using var scope = application.Scope(Callers.WithScopes("rockets:write"));
        var stream = scope.ServiceProvider.GetRequiredService<ISender>().Stream(new WatchLaunches.Request());
        await using var items = stream.GetAsyncEnumerator();
        await Assert.That(async () => await items.MoveNextAsync()).Throws<NotAuthorizedException>();
        await application.Handled.Should().BeEqualTo(0);

        // The same stream, asked again, is checked again.
        scope.ServiceProvider.GetRequiredService<ScopeCaller>().User = Everything;
        await ( await stream.ToListAsync() ).Count.Should().BeEqualTo(2);
        scope.ServiceProvider.GetRequiredService<ScopeCaller>().User = null;
        await Assert.That(async () => await stream.ToListAsync()).Throws<NotAuthenticatedException>();
        await application.Handled.Should().BeEqualTo(1);
    }

    [Test]
    [MethodDataSource(nameof(ForeignAttributes))]
    public async Task Should_Refuse_A_Request_With_An_Authorization_Attribute_That_Is_Not_LaunchPads(IRequest<Result> request, string attribute)
    {
        await using var application = await Application.Create();
        await IsForbidden(application, request, Everything, attribute);
        await application.Log.Messages.Single().Text.Should().Contain("foreign_attribute");
    }

    public static IEnumerable<Func<(IRequest<Result>, string)>> ForeignAttributes() =>
    [
        () => ( new ForeignPolicy.Request(), nameof(RequireTenantAdminAttribute) ),
        () => ( new ForeignRequirement.Request(), nameof(RequireTenantAttribute) ),
        () => ( new ForeignOpen.Request(), nameof(AnyoneAttribute) ),
        () => ( new ForeignOnBase.Request(), nameof(RequireTenantAdminAttribute) ),
        () => ( new MicrosoftAuthorize.Request(), nameof(AuthorizeAttribute) ),
    ];

    [Test]
    public async Task Should_Refuse_A_Request_When_A_Class_Around_It_Has_An_Authorization_Attribute()
    {
        await using var application = await Application.Create();
        await IsForbidden(application, new RuleOnClass.Request(), Everything, "RequireScopeAttribute: misplaced_rule");
        await using var foreign = await Application.Create();
        await IsForbidden(foreign, new Around.ForeignOnOuterClass.Request(), Everything, "AuthorizeAttribute: misplaced_rule");
    }

    [Test]
    public async Task Should_Fail_When_The_Execution_Context_Does_Not_Flow()
    {
        await using var application = await Application.Create();
        await using var scope = application.Scope(Everything);
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        ValueTask<Result> sending;
        ValueTask scrubbing;
        using (ExecutionContext.SuppressFlow())
        {
            sending = sender.Send(new NeedsScope.Request());
            scrubbing = sender.Send(new ScrubLaunch.Request());
        }

        await Assert.That(async () => await sending).Throws<InvalidOperationException>();
        await Assert.That(async () => await scrubbing).Throws<InvalidOperationException>();
        await application.Handled.Should().BeEqualTo(0);
    }

    [Test]
    public async Task Should_Fail_Each_Time_For_An_Attribute_That_Can_Not_Be_Made()
    {
        await using var application = await Application.Create();
        // The second time as well, and with the same exception.
        await Assert.That(async () => await application.Send(new BlankScope.Request(), Everything)).Throws<ArgumentException>();
        await Assert.That(async () => await application.Send(new BlankScope.Request(), Everything)).Throws<ArgumentException>();
        await application.Handled.Should().BeEqualTo(0);
    }

    [Test]
    public async Task Should_Not_Ask_A_Policy_About_An_Anonymous_Caller()
    {
        var asked = 0;
        await using var application = await Application.Create(
            services => services.Configure<AuthorizationOptions>(options => options.AddPolicy("Misspelled", policy => policy.RequireAssertion(_ => ++asked > 0)))
        );
        await IsUnauthorized(application, new NeedsMissingPolicy.Request(), Callers.Anonymous());
        await asked.Should().BeEqualTo(0);
        await application.Send(new NeedsMissingPolicy.Request(), Everything);
        await asked.Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Ignore_AllowAnonymousRequest_Beside_A_Rule()
    {
        await using var application = await Application.Create();
        await IsUnauthorized(application, new OpenWithRule.Request(), null);
        await IsUnauthorized(application, new OpenOnGuardedBase.Request(), null);
    }

    [Test]
    public async Task Should_Show_A_Refused_Caller_No_Validation_Error()
    {
        await using var application = await Application.Create();
        var invalid = new LaunchRocket.Request("");
        await ( ( await application.Send(invalid, null) ).Value as Unauthorized ).Should().NotBeNull();
        await ( ( await application.Send(invalid, Callers.WithScopes("rockets:read")) ).Value as Forbidden ).Should().NotBeNull();
        await ( ( await application.Send(invalid, Everything) ).Value as UnprocessableEntity ).Should().NotBeNull();
    }

    [Test]
    public async Task Should_Replay_No_Stored_Answer_To_A_Refused_Caller_And_Store_No_Refusal()
    {
        await using var application = await Application.Create();
        var request = new LaunchRocket.Request("Falcon") { IdempotencyKey = new("launch-1"), };
        await ( ( await application.Send(request, null) ).Value as Unauthorized ).Should().NotBeNull();
        await ( ( await application.Send(request, Everything) ).Value as Launch ).Should().NotBeNull();
        await ( ( await application.Send(request, Everything) ).Value as Launch ).Should().NotBeNull();
        await application.Handled.Should().BeEqualTo(1);

        await ( ( await application.Send(request, null) ).Value as Unauthorized ).Should().NotBeNull();
        await ( ( await application.Send(request, Callers.WithScopes("rockets:read")) ).Value as Forbidden ).Should().NotBeNull();
    }

    [Test]
    public async Task Should_Tell_The_Client_Neither_The_Rule_Nor_The_Reason()
    {
        await using var application = await Application.Create();
        var forbidden = (Forbidden)( await application.Send(new NeedsScope.Request(), Callers.WithScopes("rockets:read")) ).Value!;
        await forbidden.Should().BeEqualTo(new Forbidden("You may not send this request.") { Properties = forbidden.Properties, });
        await forbidden.Properties.Count.Should().BeEqualTo(0);

        var mistake = (Forbidden)( await application.Send(new NeedsMissingPolicy.Request(), Everything) ).Value!;
        await mistake.Detail.Should().BeEqualTo(forbidden.Detail);

        var thrown = await Assert.That(async () => await application.Send(new ScrubLaunch.Request(), Callers.WithScopes("rockets:read"))).Throws<NotAuthorizedException>();
        await thrown!.Message.Should().BeEqualTo(forbidden.Detail);
        await thrown.Properties.Count.Should().BeEqualTo(0);
        await thrown.InnerException.Should().BeNull();
    }

    [Test]
    public async Task Should_Fail_With_The_Exception_Of_A_Service_That_Needs_A_User_In_Its_Constructor()
    {
        await using var application = await Application.Create();
        // Keryx makes what a handler needs before the check runs, so the caller gets the service's exception, and no Unauthorized.
        var thrown = await Assert.That(async () => await application.Send(new NeedsUserInConstructor.Request(), null)).Throws<InvalidOperationException>();
        await thrown!.Message.Should().BeEqualTo("There is no user.");
        await application.Handled.Should().BeEqualTo(0);
        await application.Log.Messages.Count.Should().BeEqualTo(0);
    }

    private sealed class NobodyHandlesThis : IAuthorizationRequirement;

    private sealed class BrokenProvider : ICallerProvider
    {
        public ValueTask<ClaimsPrincipal?> GetCallerAsync(CancellationToken cancellationToken) => throw new TimeoutException();
    }

    // ASP.NET Core's own builder makes no policy without a requirement; an application's provider can.
    private sealed class EmptyPolicies : IAuthorizationPolicyProvider
    {
        public Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
        {
            var requirements = new List<IAuthorizationRequirement> { new NobodyHandlesThis(), };
            var policy = new AuthorizationPolicyBuilder().AddRequirements([.. requirements]).Build();
            return Task.FromResult<AuthorizationPolicy?>(Empty(policy));
        }

        public Task<AuthorizationPolicy> GetDefaultPolicyAsync() => throw new NotSupportedException();
        public Task<AuthorizationPolicy?> GetFallbackPolicyAsync() => throw new NotSupportedException();

        private static AuthorizationPolicy Empty(AuthorizationPolicy policy)
        {
            typeof(AuthorizationPolicy).GetField("<Requirements>k__BackingField", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                                       .SetValue(policy, Array.Empty<IAuthorizationRequirement>());
            return policy;
        }
    }

    private sealed class EverybodyPasses : IAuthorizationService
    {
        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, IEnumerable<IAuthorizationRequirement> requirements) => Task.FromResult(AuthorizationResult.Success());
        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, string policyName) => Task.FromResult(AuthorizationResult.Success());
    }
}
