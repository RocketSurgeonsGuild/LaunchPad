namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     How long the idempotency behavior keeps a key. Change it with
///     <c>services.Configure&lt;IdempotencyOptions&gt;(options =&gt; options.Expiration = TimeSpan.FromHours(1))</c>; a value that makes no sense
///     stops the application when it starts.
/// </summary>
[PublicAPI]
public sealed class IdempotencyOptions
{
    /// <summary>The longest time either can be: ten years, which every cache and database can still add to a date.</summary>
    internal static readonly TimeSpan MaxTime = TimeSpan.FromDays(3650);

    /// <summary>How long a stored response is kept: 24 hours unless the application says otherwise.</summary>
    public TimeSpan Expiration { get; set; } = TimeSpan.FromHours(24);

    /// <summary>
    ///     How long a key is in use when nobody answers its request, because the process was killed for example: 5 minutes unless the application says
    ///     otherwise. The same request sent again meanwhile is answered with <see cref="Conflict" />, and runs after it. Make it longer than any
    ///     handler takes: it isn't renewed, so a handler that is still running when it ends can run a second time beside itself.
    /// </summary>
    public TimeSpan InUseExpiration { get; set; } = TimeSpan.FromMinutes(5);
}
