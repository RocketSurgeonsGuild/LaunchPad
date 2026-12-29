using System.Collections.Concurrent;
using System.Security.Claims;

using Joinery.Dovetail;
using Joinery.Dovetail.Joints;

using Keryx;

using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;

namespace Authorization.Tests;

/// <summary>An application wired by its joints, with a caller for each service scope.</summary>
public sealed class Application(ServiceProvider services, LogMessages log) : IAsyncDisposable
{
    public ServiceProvider Services { get; } = services;
    public LogMessages Log { get; } = log;
    public int Handled => Services.GetRequiredService<Handled>().Count;

    public static async Task<Application> Create(Action<IServiceCollection>? configure = null, bool validateScopes = true)
    {
        var log = new LogMessages();
        var services = new ServiceCollection();
        await AddTo(services, log);
        configure?.Invoke(services);
        return new(services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = validateScopes, ValidateOnBuild = true, }), log);
    }

    public static async Task AddTo(IServiceCollection services, LogMessages log)
    {
        var context = await DovetailContext.FromAsync(Imports.Joints());
        var configuration = new ConfigurationManager();
        await configuration.ApplyConfiguration(context);
        context.Set<IConfiguration>(configuration);
        services.AddSingleton<IConfiguration>(configuration);
        await services.ApplyService(context);

        services.AddLogging(logging => logging.AddProvider(log).SetMinimumLevel(LogLevel.Trace));
        services.AddSingleton<Handled>();
        services.AddScoped<ScopeCaller>();
        services.AddScoped<ICallerProvider>(provider => provider.GetRequiredService<ScopeCaller>());
        services.AddScoped<Deliveries>();
        services.AddScoped<IDeliveries>(provider => provider.GetRequiredService<Deliveries>());
        services.AddScoped<CurrentUser>();
        services.AddSingleton<IAuthorizationRefusal<Result>, ResultRefusal>();
        services.AddSingleton<IAuthorizationRefusal<LaunchRocket.Answer>, LaunchRocket.Refusal>();
        services.Configure<AuthorizationOptions>(options => options.AddPolicy("Crew", policy => policy.RequireClaim("crew")));
        services.AddJsonTypeInfoResolver(AuthorizationJsonContext.Default);
    }

    /// <summary>A service scope with a caller.</summary>
    public AsyncServiceScope Scope(ClaimsPrincipal? caller)
    {
        var scope = Services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<ScopeCaller>().User = caller;
        return scope;
    }

    public async Task<TResponse> Send<TResponse>(IRequest<TResponse> request, ClaimsPrincipal? caller)
    {
        await using var scope = Scope(caller);
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(request, TestContext.Current!.Execution.CancellationToken);
    }

    public async Task Send(IRequest request, ClaimsPrincipal? caller)
    {
        await using var scope = Scope(caller);
        await scope.ServiceProvider.GetRequiredService<ISender>().Send(request, TestContext.Current!.Execution.CancellationToken);
    }

    public ValueTask DisposeAsync() => Services.DisposeAsync();
}

/// <summary>Everything LaunchPad's authorization logged.</summary>
public sealed class LogMessages : ILoggerProvider
{
    private readonly ConcurrentQueue<(LogLevel Level, string Text)> _messages = new();
    public IReadOnlyList<(LogLevel Level, string Text)> Messages => [.. _messages];

    public ILogger CreateLogger(string categoryName) => new Logger(categoryName == "Rocket.Surgery.LaunchPad.Authorization" ? _messages : null);
    public void Dispose() { }

    private sealed class Logger(ConcurrentQueue<(LogLevel, string)>? messages) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => messages is { };
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            messages?.Enqueue((logLevel, formatter(state, exception)));
    }
}
