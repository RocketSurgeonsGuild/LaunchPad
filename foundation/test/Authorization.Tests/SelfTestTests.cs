using System.Reflection;
using System.Runtime.CompilerServices;

using Authorization.Tests.Unchecked;

using Joinery.Dovetail;

using Keryx;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Authorization.Joints;

namespace Authorization.Tests;

/// <summary>An application whose pipelines don't have the check doesn't start.</summary>
public class SelfTestTests
{
    private static async Task<IHost> Build(Action<IServiceCollection> configure)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        // Before the joints are applied, and it still doesn't start before the self test.
        builder.Services.AddSingleton<Started>().AddHostedService(provider => provider.GetRequiredService<Started>());
        await Application.AddTo(builder.Services, new());
        configure(builder.Services);
        return builder.Build();
    }

    private static async Task DoesNotStart(Action<IServiceCollection> configure, string message, bool first = true)
    {
        using var host = await Build(configure);
        var thrown = await Assert.That(async () => await host.StartAsync()).Throws<InvalidOperationException>();
        await thrown!.Message.Should().StartWith("The application doesn't start, since its requests could run without their access rules being checked.");
        await thrown.Message.Should().Contain(message);
        // Nothing else of the application did.
        if (first) await host.Services.GetRequiredService<Started>().Count.Should().BeEqualTo(0);
        await host.Services.GetRequiredService<Handled>().Count.Should().BeEqualTo(0);
    }

    [Test]
    public async Task Should_Start_With_The_Check()
    {
        using var host = await Build(_ => { });
        await host.StartAsync();
        await host.Services.GetRequiredService<Started>().Count.Should().BeEqualTo(1);
        await host.StopAsync();
    }

    [Test]
    public async Task Should_Not_Start_When_The_Check_Is_Excluded() =>
        await DoesNotStart(services => services.RemoveAll<ISender>().AddUncheckedMediator(), "a request with a response: something else answered it");

    [Test]
    public async Task Should_Not_Start_Either_When_Hosted_Services_Start_At_The_Same_Time() =>
        await DoesNotStart(
            services => services.RemoveAll<ISender>().AddUncheckedMediator().Configure<HostOptions>(options => options.ServicesStartConcurrently = true),
            "something else answered it",
            // The host starts all of them at once.
            false
        );

    [Test]
    [Arguments(0, "a request with a response")]
    [Arguments(1, "a request with no response")]
    [Arguments(2, "a stream")]
    public async Task Should_Not_Start_When_One_Kind_Of_Request_Is_Not_Checked(int kind, string named) =>
        await DoesNotStart(services => services.AddTransient<ISender>(provider => new PartlyChecked(provider, kind)), $"{named}: something else answered it");

    // The check's answer comes back, and the handler ran all the same.
    [Test]
    [Arguments(0, "a request with a response")]
    [Arguments(1, "a request with no response")]
    [Arguments(2, "a stream")]
    public async Task Should_Not_Start_When_A_Request_Is_Handled_Beside_The_Check(int kind, string named) =>
        await DoesNotStart(services => services.AddTransient<ISender>(provider => new AlsoHandled(provider, kind)), $"{named}: something else answered it");

    [Test]
    public async Task Should_Not_Start_When_The_Mediator_Does_Not_Know_The_Package() =>
        await DoesNotStart(services => services.AddTransient<ISender, KnowsNothing>(), "the mediator could not send it");

    [Test]
    public async Task Should_Not_Start_When_The_Guard_Is_Missing() =>
        await DoesNotStart(services => services.RemoveAll<AccessGuard>(), "the mediator could not send it");

    [Test]
    public async Task Should_Leave_An_Application_Without_A_Mediator_Alone()
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        new AuthorizationJoint().Register(await DovetailContext.FromAsync(Imports.Joints()), builder.Services);
        using var host = builder.Build();
        await host.StartAsync();
        await host.StopAsync();
    }

    [Test]
    public async Task Should_Run_No_Handler_For_A_Probe_Someone_Else_Sends()
    {
        await using var application = await Application.Create();
        await ( await application.Send(new AuthorizationProbes.WithResponse.Request(), null) ).Should().BeNull();
    }

    [Test]
    public async Task Should_Have_No_Constraints_But_Keryxs()
    {
        // Keryx leaves a behavior out of the pipeline of a request that doesn't fit its constraints, without a word.
        var constraints = typeof(AuthorizationCheck)
                         .GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                         .SelectMany(method => method.GetGenericArguments().Select(argument => (Method: method, Argument: argument)))
                         .Select(
                              it =>
                                  $"{it.Argument.Name}: {it.Argument.GenericParameterAttributes} {string.Join(',', it.Argument.GetGenericParameterConstraints().Where(type => type != typeof(ValueType)).Select(type => type.Name))}".Trim()
                          )
                         .Distinct()
                         .Order(StringComparer.Ordinal);
        await constraints.Should().BeEquivalentTo(
            [
                "TItem: None",
                "TNext: NotNullableValueTypeConstraint, DefaultConstructorConstraint INext",
                "TNext: NotNullableValueTypeConstraint, DefaultConstructorConstraint INext`1",
                "TNext: NotNullableValueTypeConstraint, DefaultConstructorConstraint IStreamNext`1",
                "TRequest: None IRequest",
                "TRequest: None IRequest`1",
                "TRequest: None IStreamRequest`1",
                "TResponse: None",
            ]
        );

        var refusal = typeof(IAuthorizationRefusal<>).GetGenericArguments()[0];
        await ( refusal.GenericParameterAttributes & GenericParameterAttributes.SpecialConstraintMask ).Should().BeEqualTo(GenericParameterAttributes.None);
        await refusal.GetGenericParameterConstraints().Length.Should().BeEqualTo(0);
        // "notnull" is no constraint for the runtime, only an annotation that Keryx reads.
        var parameters = typeof(AuthorizationCheck).GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly).SelectMany(method => method.GetGenericArguments());
        foreach (var parameter in parameters.Append(refusal).Where(parameter => parameter.Name is "TItem" or "TResponse" or "TRequest"))
        {
            await parameter.CustomAttributes.Any(
                                attribute => attribute.AttributeType.Name == "NullableAttribute" && attribute.ConstructorArguments[0].Value is (byte)1
                            )
                           .Should()
                           .BeFalse();
        }
    }

    private sealed class Started : IHostedLifecycleService
    {
        public int Count { get; private set; }

        public Task StartingAsync(CancellationToken cancellationToken)
        {
            Count++;
            return Task.CompletedTask;
        }

        public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;
        public Task StartedAsync(CancellationToken cancellationToken) => Task.CompletedTask;
        public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;
        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
        public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    /// <summary>The checked mediator for two kinds of request, and the unchecked one for the third.</summary>
    private sealed class PartlyChecked(IServiceProvider provider, int kind) : ISender
    {
        private readonly IMediator _checked = provider.GetRequiredService<IMediator>();
        private readonly ISender _unchecked = new ServiceCollection().AddUncheckedMediator().BuildServiceProvider().GetRequiredService<ISender>();

        public ValueTask<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default) =>
            ( kind == 0 ? _unchecked : _checked ).Send(request, cancellationToken);

        public ValueTask Send(IRequest request, CancellationToken cancellationToken = default) => ( kind == 1 ? _unchecked : _checked ).Send(request, cancellationToken);

        public IAsyncEnumerable<TItem> Stream<TItem>(IStreamRequest<TItem> request, CancellationToken cancellationToken = default) =>
            ( kind == 2 ? _unchecked : _checked ).Stream(request, cancellationToken);
    }

    /// <summary>The checked mediator, which gives one kind of request to the unchecked one as well.</summary>
    private sealed class AlsoHandled(IServiceProvider provider, int kind) : ISender
    {
        private readonly IMediator _checked = provider.GetRequiredService<IMediator>();
        private readonly ISender _unchecked = new ServiceCollection().AddUncheckedMediator().BuildServiceProvider().GetRequiredService<ISender>();

        public async ValueTask<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
        {
            if (kind == 0) await _unchecked.Send(request, cancellationToken);
            return await _checked.Send(request, cancellationToken);
        }

        public async ValueTask Send(IRequest request, CancellationToken cancellationToken = default)
        {
            if (kind == 1) await _unchecked.Send(request, cancellationToken);
            await _checked.Send(request, cancellationToken);
        }

        public async IAsyncEnumerable<TItem> Stream<TItem>(IStreamRequest<TItem> request, [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            if (kind == 2) await _unchecked.Stream(request, cancellationToken).ToListAsync(cancellationToken);
            await foreach (var item in _checked.Stream(request, cancellationToken)) yield return item;
        }
    }

    private sealed class KnowsNothing : ISender
    {
        public ValueTask<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default) =>
            throw new KeryxHandlerNotFoundException(request.GetType());

        public ValueTask Send(IRequest request, CancellationToken cancellationToken = default) => throw new KeryxHandlerNotFoundException(request.GetType());

        public async IAsyncEnumerable<TItem> Stream<TItem>(IStreamRequest<TItem> request, [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            await Task.CompletedTask;
            throw new KeryxHandlerNotFoundException(request.GetType());
#pragma warning disable CS0162
            yield break;
#pragma warning restore CS0162
        }
    }
}
