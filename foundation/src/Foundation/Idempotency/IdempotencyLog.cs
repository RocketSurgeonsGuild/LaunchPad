using Microsoft.Extensions.Logging;

namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>What idempotency logs. No message has the key in it, nor the caller. The exception is the store's or the cache's own, whose text may name both.</summary>
internal static partial class IdempotencyLog
{
    [LoggerMessage(
        1,
        LogLevel.Warning,
        "The response of {Operation} could not be stored for its idempotency key. Its caller has it, but the same request sent again is answered as in conflict while the key is in use, and runs again after that."
    )]
    public static partial void ResponseNotStored(ILogger logger, string operation, Exception exception);

    [LoggerMessage(
        2,
        LogLevel.Warning,
        "The distributed cache could not be read, so an idempotency key was checked against the memory of this instance only. The request runs, although another instance may have answered it before."
    )]
    public static partial void KeyNotChecked(ILogger logger, Exception exception);

    [LoggerMessage(
        3,
        LogLevel.Warning,
        "The distributed cache has an entry for an idempotency key that HybridCache doesn't take, so the request runs, although it may have been answered before. HybridCache takes no entry from before its cache was cleared, nor from before this instance started if the distributed cache couldn't be reached then."
    )]
    public static partial void EntryNotTaken(ILogger logger);

    [LoggerMessage(
        4,
        LogLevel.Warning,
        "The idempotency key of {Operation} could not be released. The same request sent again is answered as in conflict for as long as the key is in use, and runs after that."
    )]
    public static partial void KeyNotReleased(ILogger logger, string operation, Exception exception);

    [LoggerMessage(
        5,
        LogLevel.Warning,
        "{Operation} took {Elapsed}, longer than its idempotency key was in use ({InUseExpiration}, IdempotencyOptions.InUseExpiration). The same request sent again after that time would have run beside it."
    )]
    public static partial void TookTooLong(ILogger logger, string operation, TimeSpan elapsed, TimeSpan inUseExpiration);

    [LoggerMessage(6, LogLevel.Information, "{Operation} was answered with the response stored for its idempotency key, and did not run again.")]
    public static partial void Replayed(ILogger logger, string operation);

    [LoggerMessage(7, LogLevel.Information, "{Operation} did not run: the request first sent with its idempotency key is not answered yet.")]
    public static partial void InUse(ILogger logger, string operation);

    [LoggerMessage(
        8,
        LogLevel.Warning,
        "The response of {Operation} was not stored: its idempotency key was no longer in use when it was done, and another request had taken it. Its caller has the response."
    )]
    public static partial void KeyTaken(ILogger logger, string operation);

    [LoggerMessage(
        9,
        LogLevel.Warning,
        "Nothing stores the responses of requests with an idempotency key, so each of them runs every time it is sent: {Requests}. Reference Microsoft.Extensions.Caching.Hybrid, whose cache LaunchPad then stores them in, or register an IIdempotencyStore."
    )]
    public static partial void NoStore(ILogger logger, string requests);
}
