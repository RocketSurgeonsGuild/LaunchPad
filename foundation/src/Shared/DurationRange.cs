namespace Rocket.Surgery.LaunchPad.Durations;

/// <summary>
///     The one check of a duration an application sets in its options. A package that has such an option compiles this file, so that none
///     needs the internals of another for it.
/// </summary>
internal static class DurationRange
{
    /// <summary>Returns a duration that is in its range, both ends included.</summary>
    /// <param name="value">The duration.</param>
    /// <param name="minimum">The shortest it may be.</param>
    /// <param name="maximum">The longest it may be.</param>
    /// <param name="name">The option's name.</param>
    /// <exception cref="ArgumentOutOfRangeException">It is shorter or longer than that.</exception>
    public static TimeSpan Check(TimeSpan value, TimeSpan minimum, TimeSpan maximum, string name) =>
        value >= minimum && value <= maximum ? value : throw new ArgumentOutOfRangeException(name, value, $"It has to be between {minimum} and {maximum}.");
}
