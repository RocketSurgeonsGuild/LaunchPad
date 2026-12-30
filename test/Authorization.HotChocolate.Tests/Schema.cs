using HotChocolate;
using HotChocolate.Execution;
using HotChocolate.Resolvers;
using HotChocolate.Subscriptions;

using Keryx;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Authorization.HotChocolate.Tests;

/// <summary>Sends a request as a hand-written field does, and names the caller or the case that refused it.</summary>
internal static class Sends
{
    public static async Task<string> Who(ISender sender, CancellationToken cancellationToken) =>
        await sender.Send(new WhoAmI.Request(), cancellationToken) switch
        {
            Launch launch => launch.By,
            Unauthorized => nameof(Unauthorized),
            Forbidden => nameof(Forbidden),
            _ => throw new NotImplementedException(),
        };
}

public sealed class Query
{
    /// <summary>In a scope of its own, as Hot Chocolate resolves queries.</summary>
    public Task<string> WhoAmI(ISender sender, CancellationToken cancellationToken) => Sends.Who(sender, cancellationToken);

    /// <summary>In the scope of the operation.</summary>
    [UseRequestScope]
    public Task<string> WhoAmIInItsScope(ISender sender, CancellationToken cancellationToken) => Sends.Who(sender, cancellationToken);

    /// <summary>Has no response, so the refusal is thrown.</summary>
    public async Task<bool> Scrub(ISender sender, CancellationToken cancellationToken)
    {
        await sender.Send(new ScrubLaunch.Request(), cancellationToken);
        return true;
    }

    /// <summary>Fields below a field, each in a scope of its own.</summary>
    public IEnumerable<Pad> Pads() => [new("39A"), new("39B")];
}

public sealed record Pad(string Name)
{
    public Task<string> WhoAmI(ISender sender, CancellationToken cancellationToken) => Sends.Who(sender, cancellationToken);
}

/// <summary>What an event tells a client: who asked for it, and what the fields send as.</summary>
public sealed record News(string Text, string SubscribedBy)
{
    public Task<string> WhoAmI(ISender sender, CancellationToken cancellationToken) => Sends.Who(sender, cancellationToken);

    /// <summary>In the scope Hot Chocolate opened for the event, which it initializes nowhere.</summary>
    [UseRequestScope]
    public Task<string> WhoAmIInItsScope(ISender sender, CancellationToken cancellationToken) => Sends.Who(sender, cancellationToken);

    public async Task<string?> WhoLoads(WhoLoader loader, CancellationToken cancellationToken) => await loader.LoadAsync(Text, cancellationToken);
}

/// <summary>One resolver for every item of a list.</summary>
public sealed class NewsBatches : ObjectTypeExtension<News>
{
    protected override void Configure(IObjectTypeDescriptor<News> descriptor)
    {
        descriptor.Field("whoAreWe").Type<NonNullType<StringType>>().ResolveBatch(Resolve);
        descriptor.Field("whoAreWeInItsScope").Type<NonNullType<StringType>>().UseRequestScope().ResolveBatch(Resolve);
    }

    private static async ValueTask<IReadOnlyList<ResolverResult>> Resolve(IReadOnlyList<IResolverContext> contexts)
    {
        var who = await Sends.Who(contexts[0].Service<ISender>(), contexts[0].RequestAborted);
        return [.. contexts.Select(_ => ResolverResult.Ok(who))];
    }
}

/// <summary>Takes its services from the scope of the operation, or of the event.</summary>
public sealed class WhoLoader(ISender sender, IBatchScheduler scheduler, DataLoaderOptions options) : BatchDataLoader<string, string>(scheduler, options)
{
    protected override async Task<IReadOnlyDictionary<string, string>> LoadBatchAsync(IReadOnlyList<string> keys, CancellationToken cancellationToken)
    {
        var who = await Sends.Who(sender, cancellationToken);
        return keys.ToDictionary(it => it, _ => who);
    }
}

public sealed class Subscription
{
    [Subscribe(With = nameof(SubscribeToNews))]
    public async Task<News> News([EventMessage] string text, [ScopedState] string subscribedBy, ISender sender, KeptSenders kept, CancellationToken cancellationToken)
    {
        var who = await Sends.Who(sender, cancellationToken);
        kept.Keep(who, sender);
        return new(text, subscribedBy);
    }

    /// <summary>Asks for nothing itself, so the fields below it are the first to send a request.</summary>
    [Subscribe(With = nameof(SubscribeToNews), MessageType = typeof(string))]
    public News Headline() => new("one", "nobody");

    [UseRequestScope]
    [Subscribe(With = nameof(SubscribeToNews), MessageType = typeof(string))]
    public News HeadlineInItsScope() => new("one", "nobody");

    public async ValueTask<ISourceStream<string>> SubscribeToNews(
        [ScopedState] SetState<string> subscribedBy,
        ISender sender,
        ITopicEventReceiver events,
        Listeners listeners,
        CancellationToken cancellationToken
    )
    {
        subscribedBy(await Sends.Who(sender, cancellationToken));
        var stream = await events.SubscribeAsync<string>(nameof(News), cancellationToken);
        listeners.Add();
        return stream;
    }
}
