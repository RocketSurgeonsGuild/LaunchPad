using System.Security.Claims;

using Autofac;
using Autofac.Extensions.DependencyInjection;

using Keryx;

using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;

namespace Authorization.Tests;

/// <summary>Who the caller is, for how long, and what the check hands on.</summary>
public class CallerTests
{
    private static readonly ClaimsPrincipal Alice = Callers.WithScopes("rockets:write rockets:read");

    [Test]
    public async Task Should_Check_A_Caller_That_Changes_Within_A_Scope_Again()
    {
        await using var application = await Application.Create();
        await using var scope = application.Scope(Alice);
        var caller = scope.ServiceProvider.GetRequiredService<ScopeCaller>();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        await ( ( await sender.Send(new NeedsScope.Request()) ).Value is Launch ).Should().BeTrue();
        caller.User = Callers.WithScopes("rockets:read");
        await ( ( await sender.Send(new NeedsScope.Request()) ).Value is Forbidden ).Should().BeTrue();
        caller.User = null;
        await ( ( await sender.Send(new NeedsScope.Request()) ).Value is Unauthorized ).Should().BeTrue();
        caller.User = Alice;
        await ( ( await sender.Send(new NeedsScope.Request()) ).Value is Launch ).Should().BeTrue();
    }

    [Test]
    public async Task Should_Have_No_Caller_Once_The_Scope_Is_Disposed()
    {
        await using var application = await Application.Create();
        var scope = application.Scope(Alice);
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var stream = sender.Stream(new WatchLaunches.Request());
        await ( ( await sender.Send(new NeedsScope.Request()) ).Value is Launch ).Should().BeTrue();
        await ( await stream.ToListAsync() ).Count.Should().BeEqualTo(2);
        await ( await sender.Send(new Open.Request()) ).Should().BeEqualTo("alice");
        await scope.DisposeAsync();

        // The provider of this test goes on answering alice: the check doesn't ask it any more.
        await ( ( await sender.Send(new NeedsScope.Request()) ).Value is Unauthorized ).Should().BeTrue();
        await Assert.That(async () => await stream.ToListAsync()).Throws<NotAuthenticatedException>();
        await ( await sender.Send(new Open.Request()) ).Should().BeEqualTo("nobody");
    }

    [Test]
    public async Task Should_Have_No_Caller_When_The_Scope_Ends_While_It_Is_Asked()
    {
        await using var application = await Application.Create(services => services.AddScoped<ICallerProvider, SlowProvider>().AddSingleton<Gate>());
        var gate = application.Services.GetRequiredService<Gate>();
        var scope = application.Services.CreateAsyncScope();
        var sending = scope.ServiceProvider.GetRequiredService<ISender>().Send(new NeedsScope.Request()).AsTask();
        await gate.Asked.Task;
        await scope.DisposeAsync();
        gate.Answer.SetResult(Alice);
        await ( ( await sending ).Value is Unauthorized ).Should().BeTrue();
    }

    [Test]
    public async Task Should_Have_No_Caller_Outside_A_Service_Scope()
    {
        // Without scope validation, a singleton's mediator works, and shares one provider with every other.
        await using var application = await Application.Create(validateScopes: false);
        application.Services.GetRequiredService<ScopeCaller>().User = Alice;
        var sender = application.Services.GetRequiredService<ISender>();
        await ( ( await sender.Send(new NeedsScope.Request()) ).Value is Unauthorized ).Should().BeTrue();
        await ( await sender.Send(new Open.Request()) ).Should().BeEqualTo("nobody");
    }

    [Test]
    public async Task Should_Have_No_Caller_Outside_A_Service_Scope_With_Another_Container()
    {
        var services = new ServiceCollection();
        await Application.AddTo(services, new());
        services.AddSingleton<Singleton>();
        var builder = new ContainerBuilder();
        builder.Populate(services);
        await using var application = new AutofacServiceProvider(builder.Build());
        // A scope comes first, as in an application that starts a host.
        await using (var first = application.CreateAsyncScope())
        {
            first.ServiceProvider.GetRequiredService<ScopeCaller>().User = Alice;
            await ( ( await first.ServiceProvider.GetRequiredService<ISender>().Send(new NeedsScope.Request()) ).Value is Launch ).Should().BeTrue();
        }

        application.GetRequiredService<ScopeCaller>().User = Alice;

        await ( ( await application.GetRequiredService<ISender>().Send(new NeedsScope.Request()) ).Value is Unauthorized ).Should().BeTrue();
        await ( ( await application.GetRequiredService<Singleton>().Sender.Send(new NeedsScope.Request()) ).Value is Unauthorized ).Should().BeTrue();

        var scope = application.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<ScopeCaller>().User = Alice;
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        await ( ( await sender.Send(new NeedsScope.Request()) ).Value is Launch ).Should().BeTrue();
        await scope.DisposeAsync();
        await ( ( await sender.Send(new NeedsScope.Request()) ).Value is Unauthorized ).Should().BeTrue();
    }

    [Test]
    public async Task Should_Not_Give_The_Caller_To_A_Scope_Opened_In_A_Handler()
    {
        await using var application = await Application.Create();
        await ( ( await application.Send(new SendsGuardedRequestInNewScope.Request(), Alice) ).Value is Unauthorized ).Should().BeTrue();
    }

    [Test]
    public async Task Should_Give_The_Caller_Of_A_Scope_To_Another_While_Both_Last()
    {
        await using var application = await Application.Create();
        var scopes = application.Services.GetRequiredService<IServiceScopeFactory>();
        var outer = application.Scope(Alice);
        var caller = outer.ServiceProvider.GetRequiredService<ScopeCaller>();
        var ended = scopes.CreateAsyncScopeWithCallerOf(outer.ServiceProvider);
        await using var inner = scopes.CreateAsyncScopeWithCallerOf(outer.ServiceProvider);
        await using var innermost = scopes.CreateAsyncScopeWithCallerOf(inner.ServiceProvider);
        // The new scope's own provider says somebody else, whom nobody asked for.
        inner.ServiceProvider.GetRequiredService<ScopeCaller>().User = Callers.Named("mallory", ("scope", "rockets:write"));
        ISender[] senders = [.. new[] { ended, inner, innermost }.Select(scope => scope.ServiceProvider.GetRequiredService<ISender>())];
        foreach (var sender in senders)
        {
            await ( ( await sender.Send(new NeedsScope.Request()) ).Value is Launch ).Should().BeTrue();
            await ( await sender.Send(new Open.Request()) ).Should().BeEqualTo("alice");
        }

        // One scope ends, and the others go on.
        await ended.DisposeAsync();
        await ( ( await senders[0].Send(new NeedsScope.Request()) ).Value is Unauthorized ).Should().BeTrue();
        await ( ( await senders[1].Send(new NeedsScope.Request()) ).Value is Launch ).Should().BeTrue();

        // The caller is asked for again, and not kept.
        caller.User = Callers.WithScopes("rockets:read");
        foreach (var sender in senders[1..]) await ( ( await sender.Send(new NeedsScope.Request()) ).Value is Forbidden ).Should().BeTrue();
        caller.User = Alice;

        await outer.DisposeAsync();
        foreach (var sender in senders[1..]) await ( ( await sender.Send(new NeedsScope.Request()) ).Value is Unauthorized ).Should().BeTrue();
    }

    [Test]
    public async Task Should_Give_A_Scope_A_Caller_Once()
    {
        await using var application = await Application.Create();
        await using var scope = application.Scope(null);
        var guard = scope.ServiceProvider.GetRequiredService<AccessGuard>();
        await guard.TryGive(_ => new(Alice)).Should().BeTrue();
        await guard.TryGive(_ => new(Callers.Named("mallory"))).Should().BeFalse();
        await ( await scope.ServiceProvider.GetRequiredService<ISender>().Send(new Open.Request()) ).Should().BeEqualTo("alice");

        // Nor one that has ended.
        await using var other = application.Scope(null);
        var disposed = other.ServiceProvider.GetRequiredService<AccessGuard>();
        disposed.Dispose();
        await disposed.TryGive(_ => new(Alice)).Should().BeFalse();
    }

    [Test]
    public async Task Should_Not_Give_The_Caller_Of_The_Root_Services()
    {
        await using var application = await Application.Create();
        await Assert.That(() => application.Services.GetRequiredService<IServiceScopeFactory>().CreateAsyncScopeWithCallerOf(application.Services)).Throws<InvalidOperationException>();

        // Without scope validation, there is one, who is nobody's caller.
        await using var unvalidated = await Application.Create(validateScopes: false);
        unvalidated.Services.GetRequiredService<ScopeCaller>().User = Alice;
        await using var scope = unvalidated.Services.GetRequiredService<IServiceScopeFactory>().CreateAsyncScopeWithCallerOf(unvalidated.Services);
        await ( await scope.ServiceProvider.GetRequiredService<ISender>().Send(new Open.Request()) ).Should().BeEqualTo("nobody");
    }

    [Test]
    public async Task Should_Ask_For_The_Caller_Of_Every_Request()
    {
        await using var application = await Application.Create();
        await using var scope = application.Scope(Alice);
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var caller = scope.ServiceProvider.GetRequiredService<ScopeCaller>();
        var message = new OnPaymentSettled.Message(1);
        scope.ServiceProvider.GetRequiredService<Deliveries>().Delivered = message;

        await sender.Send(new Open.Request());
        await sender.Send(new Open.Request());
        await sender.Send(message);
        await sender.Send(new NeedsScope.Request());
        await sender.Send(new SaysNothing.Request());
        await caller.Asked.Should().BeEqualTo(5);
    }

    [Test]
    public async Task Should_Hand_The_Caller_On()
    {
        await using var application = await Application.Create();
        await ( await application.Send(new Open.Request(), Alice) ).Should().BeEqualTo("alice");
        await ( await application.Send(new Open.Request(), null) ).Should().BeEqualTo("nobody");
        // One who isn't signed in is nobody.
        await ( await application.Send(new Open.Request(), Callers.Anonymous((ClaimTypes.Name, "mallory"))) ).Should().BeEqualTo("nobody");
        await Callers.HandedOn().Should().BeEqualTo("no check ran");

        await using var without = await Application.Create(services => services.AddScoped<ICallerProvider>(_ => null!));
        await ( await without.Send(new Open.Request(), Alice) ).Should().BeEqualTo("nobody");
    }

    [Test]
    public async Task Should_Hand_On_Nobody_To_An_Open_Request_Sent_From_Another_Scope()
    {
        await using var application = await Application.Create();
        await ( await application.Send(new SendsOpenRequest.Request(InNewScope: false), Alice) ).Should().BeEqualTo(new SendsOpenRequest.Answer("alice", "alice", "alice"));
        await ( await application.Send(new SendsOpenRequest.Request(InNewScope: true), Alice) ).Should().BeEqualTo(new SendsOpenRequest.Answer("alice", "nobody", "alice"));
    }

    [Test]
    public async Task Should_Keep_Callers_Of_Requests_That_Run_At_The_Same_Time_Apart()
    {
        await using var application = await Application.Create();
        var answers = await Task.WhenAll(
            Enumerable.Range(0, 200)
                      .Select(async i => (Expected: $"user-{i}", Answer: await application.Send(new SendsOpenRequest.Request(InNewScope: i % 2 == 0), Callers.Named($"user-{i}")), InNewScope: i % 2 == 0))
        );
        foreach (var (expected, answer, inNewScope) in answers)
        {
            await answer.Should().BeEqualTo(new SendsOpenRequest.Answer(expected, inNewScope ? "nobody" : expected, expected));
        }
    }

    private sealed class Singleton(ISender sender)
    {
        public ISender Sender { get; } = sender;
    }

    private sealed class Gate
    {
        public TaskCompletionSource Asked { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource<ClaimsPrincipal> Answer { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private sealed class SlowProvider(Gate gate) : ICallerProvider
    {
        public async ValueTask<ClaimsPrincipal?> GetCallerAsync(CancellationToken cancellationToken)
        {
            gate.Asked.SetResult();
            return await gate.Answer.Task;
        }
    }
}
