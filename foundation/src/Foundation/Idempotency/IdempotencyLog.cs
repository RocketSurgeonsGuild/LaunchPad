using Microsoft.Extensions.Logging;

namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>What idempotency logs. No message has the key in it, nor the caller. The exception is the store's or the cache's own.</summary>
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
}
