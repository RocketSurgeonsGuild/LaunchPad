using System.Reflection;
using System.Runtime.CompilerServices;

using Keryx;

using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;

using Serilog.Events;

namespace Sample.Core.Tests;

/// <summary>Sends every request of the assembly, so that one somebody adds without thinking of its access rule doesn't go unnoticed.</summary>
public class AccessTests() : HandleTestHostBase(LogEventLevel.Warning)
{
    [Test]
    [MethodDataSource(nameof(Requests))]
    public async Task Should_Refuse_A_Caller_Who_Is_Not_Signed_In(Type request)
    {
        await using var scope = ServiceProvider.CreateAsyncScope();

        await ( await Refusal(scope, request) ).Should().BeEqualTo(nameof(Unauthorized));
    }

    [Test]
    [MethodDataSource(nameof(Requests))]
    public async Task Should_Refuse_A_Caller_Without_Scopes(Type request)
    {
        await using var scope = ServiceProvider.GetRequiredService<IServiceScopeFactory>().CreateAsyncScope(new ServiceIdentity("tests"));

        await ( await Refusal(scope, request) ).Should().BeEqualTo(nameof(Forbidden));
    }

    public static IEnumerable<Type> Requests() =>
        typeof(Scopes).Assembly.GetTypes().Where(static type => type is { IsAbstract: false } && type.GetInterfaces().Any(static z => Name(z) is not null));

    /// <summary>Sends a request nobody filled in: the access rules are asked before anything reads it.</summary>
    private async Task<string> Refusal(AsyncServiceScope scope, Type type)
    {
        var contract = type.GetInterfaces().First(static z => Name(z) is not null);
        var send = typeof(AccessTests).GetMethod(Name(contract)!, BindingFlags.NonPublic | BindingFlags.Static)!;
        if (contract.IsGenericType) send = send.MakeGenericMethod(contract.GetGenericArguments());
        return await (Task<string>)send.Invoke(null, [scope.ServiceProvider.GetRequiredService<IMediator>(), RuntimeHelpers.GetUninitializedObject(type), TestContext.CancellationToken])!;
    }

    private static string? Name(Type contract) =>
        contract == typeof(IRequest) ? nameof(Send)
        : !contract.IsGenericType ? null
        : contract.GetGenericTypeDefinition() == typeof(IRequest<>) ? nameof(Ask)
        : contract.GetGenericTypeDefinition() == typeof(IStreamRequest<>) ? nameof(Stream)
        : null;

    private static async Task<string> Ask<TResponse>(IMediator mediator, IRequest<TResponse> request, CancellationToken cancellationToken) =>
        ( (IUnion)( await mediator.Send(request, cancellationToken) )! ).Value!.GetType().Name;

    private static Task<string> Send(IMediator mediator, IRequest request, CancellationToken cancellationToken) =>
        Thrown(() => mediator.Send(request, cancellationToken).AsTask());

    private static Task<string> Stream<TItem>(IMediator mediator, IStreamRequest<TItem> request, CancellationToken cancellationToken) =>
        Thrown(async () => await mediator.Stream(request, cancellationToken).FirstOrDefaultAsync(cancellationToken));

    private static async Task<string> Thrown(Func<Task> send)
    {
        try
        {
            await send();
            return "answered";
        }
        catch (NotAuthenticatedException)
        {
            return nameof(Unauthorized);
        }
        catch (NotAuthorizedException)
        {
            return nameof(Forbidden);
        }
    }
}
