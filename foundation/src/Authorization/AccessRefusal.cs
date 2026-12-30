namespace Rocket.Surgery.LaunchPad.Authorization;

/// <summary>
///     Why a request is refused, for the log and the metrics. The client learns only the <see cref="Answer" />.
/// </summary>
/// <param name="Answer">What the client is answered.</param>
/// <param name="Reason">The reason, as the metrics have it.</param>
/// <param name="Rule">The rule that wasn't met, or <c>none</c>.</param>
/// <param name="Mistake">What is wrong with the application, or null when only the caller is.</param>
internal sealed record AccessRefusal(AccessAnswer Answer, string Reason, string Rule, string? Mistake = null)
{
    public const string NoRule = "none";

    /// <summary>
    ///     The rule the caller doesn't meet, or null when it isn't a rule that failed.
    /// </summary>
    public AccessRuleAttribute? Unmet { get; init; }
}
