using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace Rocket.Surgery.LaunchPad.Validation;

/// <summary>
///     How much validating one request may cost, and how much an answer says of what is wrong with it. Change them with
///     <c>services.Configure&lt;ValidationLimits&gt;(limits =&gt; limits.MaxFailures = 20)</c>; a value that makes no sense stops the
///     application when it starts.
/// </summary>
/// <remarks>
///     Where a list is cut, its last entry is of the code <see cref="MoreFailures" /> and says so. No limit lets an invalid value through:
///     validation goes on until it is certain whether there is an error.
/// </remarks>
[PublicAPI]
public sealed class ValidationLimits
{
    /// <summary>The code of the entry that ends a list that was cut. An <see cref="IValidationMessageProvider" /> can replace its message.</summary>
    public const string MoreFailures = "MoreFailures";

    /// <summary>The message of that entry.</summary>
    internal const string MoreFailuresMessage = "There are more failures than are listed here";

    /// <summary>The least a size can be: an answer that was cut has room for the entry that says so.</summary>
    internal const int MinSize = 256;

    /// <summary>The most a size can be: 64 KiB, more than any server or client takes.</summary>
    internal const int MaxSize = 65536;

    private static readonly AsyncLocal<Scope?> Ambient = new();
    private static readonly ConditionalWeakTable<Regex, Regex> Limited = [];

    /// <summary>
    ///     How many failures a result has at most, warnings and information included: 100 unless the application says otherwise. Validation stops
    ///     at the first failure that is one too many, once there is an error.
    /// </summary>
    public int MaxFailures { get; set; } = 100;

    /// <summary>
    ///     How long the patterns of one request may take altogether: 2 seconds unless the application says otherwise. A pattern that isn't
    ///     done by then has failed, and so has each one that comes after. The time is looked at before each pattern, so the last one can take as
    ///     long again.
    /// </summary>
    public TimeSpan MaxPatternTime { get; set; } = TimeSpan.FromSeconds(2);

    /// <summary>
    ///     The size of the <c>Validation-Notices</c> header and of the <c>validation-notices-bin</c> trailer, in bytes as they are sent: 1024 unless
    ///     the application says otherwise.
    /// </summary>
    public int MaxNoticesSize { get; set; } = 1024;

    /// <summary>The size of gRPC's <c>validation-failures-bin</c> trailer, in bytes as it is sent: 4096 unless the application says otherwise.</summary>
    public int MaxFailuresSize { get; set; } = 4096;

    /// <summary>The size of the detail of gRPC's status, in bytes as it is sent: 1024 unless the application says otherwise.</summary>
    public int MaxDetailSize { get; set; } = 1024;

    /// <summary>The limits of whatever is being validated or answered: the defaults where nothing began any.</summary>
    internal static ValidationLimits Current => Running?.Limits ?? ValidationNotices.Current?.Limits ?? Defaults;

    private static ValidationLimits Defaults { get; } = new();

    // What was started inside a scope and still runs when it ends has none.
    private static Scope? Running => Ambient.Value is { IsOver: false } scope ? scope : null;

    /// <summary>The entry that ends a list that was cut.</summary>
    internal static ValidationFailure More(ValidationSeverity severity, string? message = null) => new("", MoreFailures, message ?? MoreFailuresMessage, severity);

    /// <summary>
    ///     Applies the limits to everything that is validated until the result is disposed, together: the patterns share one
    ///     <see cref="MaxPatternTime" />. LaunchPad's mediator behaviors, transports and form component do this; an application that calls an
    ///     <see cref="IValidator{T}" /> itself can use <see cref="ValidateAsync{T}" />, and has no limit for all patterns together otherwise. Where
    ///     limits already apply this does nothing: the outer ones count for the whole request.
    /// </summary>
    /// <returns>What ends the limits.</returns>
    public ValidationLimitsScope Begin()
    {
        if (Running is not null) return default;
        var scope = new Scope(this);
        Ambient.Value = scope;
        return new(scope);
    }

    /// <summary>
    ///     Validates a value within the limits.
    /// </summary>
    /// <param name="validator">The validator.</param>
    /// <param name="value">The value.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <typeparam name="T">The type validated.</typeparam>
    /// <returns>The rules the value did not meet.</returns>
    public ValueTask<ValidationResult> ValidateAsync<T>(IValidator<T> validator, T value, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(validator);
        return Running is null ? Within(validator, value, cancellationToken) : validator.ValidateAsync(value, cancellationToken);
    }

    // The limits last until the last rule has run, those that wait included.
    private async ValueTask<ValidationResult> Within<T>(IValidator<T> validator, T value, CancellationToken cancellationToken)
    {
        using (Begin())
        {
            return await validator.ValidateAsync(value, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Whether a pattern matches, or <see langword="null" /> where the time that is left doesn't let it find out.</summary>
    internal static bool? IsMatch(Regex pattern, string value)
    {
        var scope = Running;
        if (scope is { IsOutOfTime: true }) return null;
        var limited = Limit(pattern, Current.MaxPatternTime);
        var started = Stopwatch.GetTimestamp();
        try
        {
            var isMatch = limited.IsMatch(value);

            // The copy says that the value is one the pattern gets done with. Only the pattern knows which letters it takes for the same.
            return ReferenceEquals(limited, pattern) || !DependsOnCulture(pattern) ? isMatch : pattern.IsMatch(value);
        }
        catch (RegexMatchTimeoutException)
        {
            // Its clock is coarse, and may have stopped a little before the time was up.
            if (limited.MatchTimeout >= Current.MaxPatternTime) scope?.Spend(limited.MatchTimeout);
            return null;
        }
        finally
        {
            scope?.Spend(Stopwatch.GetElapsedTime(started));
        }
    }

    // A pattern has a limit of its own, which can't be changed: one that has none, or a longer one than all may take, is made anew with it. A
    // pattern that doesn't backtrack takes a time in proportion to the value's length, and is left as it is.
    private static Regex Limit(Regex pattern, TimeSpan limit)
    {
        if (( pattern.MatchTimeout != Regex.InfiniteMatchTimeout && pattern.MatchTimeout <= limit ) || pattern.Options.HasFlag(RegexOptions.NonBacktracking)) return pattern;
        if (Limited.TryGetValue(pattern, out var limited) && limited.MatchTimeout == limit) return limited;

        // One that ignores case reads the culture it is made in, which here would be the caller's: the copy is kept for all of them.
        var culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        try
        {
            limited = new(pattern.ToString(), pattern.Options, limit);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }

        Limited.AddOrUpdate(pattern, limited);
        return limited;
    }

    // A pattern that ignores case has the letters of the culture it was made in or for ("I" is not the capital of "i" in Turkish), and doesn't say
    // which that was.
    private static bool DependsOnCulture(Regex pattern)
    {
        if (pattern.Options.HasFlag(RegexOptions.CultureInvariant)) return false;
        if (pattern.Options.HasFlag(RegexOptions.IgnoreCase)) return true;
        var text = pattern.ToString().AsSpan();
        for (var start = text.IndexOf("(?"); start >= 0; start = text.IndexOf("(?"))
        {
            text = text[( start + 2 )..];
            foreach (var option in text)
            {
                if (option is 'i' or 'I') return true;
                if (!char.IsAsciiLetter(option) && option is not ( '+' or '-' )) break;
            }
        }

        return false;
    }

    // The fields of a GraphQL operation can be validated at the same time.
    internal sealed class Scope(ValidationLimits limits)
    {
        private long _ticks;

        public ValidationLimits Limits => limits;

        // What was started inside and still runs, such as the events of a GraphQL subscription, is not of the request any more.
        public bool IsOver { get; private set; }

        public bool IsOutOfTime => Interlocked.Read(ref _ticks) >= limits.MaxPatternTime.Ticks;

        public void Spend(TimeSpan time) => Interlocked.Add(ref _ticks, time.Ticks);

        public void End()
        {
            IsOver = true;
            Ambient.Value = null;
        }
    }
}

/// <summary>
///     The time <see cref="ValidationLimits.Begin" /> applies the limits for. Dispose it in the method that began them.
/// </summary>
[PublicAPI]
public readonly struct ValidationLimitsScope : IDisposable
{
    private readonly ValidationLimits.Scope? _scope;

    internal ValidationLimitsScope(ValidationLimits.Scope scope) => _scope = scope;

    /// <inheritdoc />
    public void Dispose() => _scope?.End();
}
