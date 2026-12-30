namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     How the idempotency behavior keeps the responses it stores. Change them with
///     <c>services.Configure&lt;IdempotencyOptions&gt;(options =&gt; options.Expiration = TimeSpan.FromHours(1))</c>.
/// </summary>
[PublicAPI]
public sealed class IdempotencyOptions
{
    /// <summary>How long a stored response is kept: 24 hours unless the application says otherwise.</summary>
    public TimeSpan Expiration { get; set; } = TimeSpan.FromHours(24);
}
