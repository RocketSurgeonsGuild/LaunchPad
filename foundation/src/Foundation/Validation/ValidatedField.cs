namespace Rocket.Surgery.LaunchPad.Validation;

/// <summary>
///     One field of a value, or of an object in it.
/// </summary>
[PublicAPI]
public sealed class ValidatedField
{
    private readonly string _member;
    private readonly ValidatedMembers _members;
    private readonly string _prefix;

    internal ValidatedField(string path, string member, ValidatedMembers members, string prefix)
    {
        Path = path;
        _member = member;
        _members = members;
        _prefix = prefix;
    }

    /// <summary>
    ///     Where the field is, seen from the whole value: <c>Stages[0].Thrust</c>.
    /// </summary>
    public string Path { get; }

    /// <summary>
    ///     Whether a path is the field's, or leads to something in it.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <returns><see langword="true" /> for <c>Stages</c>, <c>Stages[0]</c> and <c>Stages[0].Thrust</c> where the field is <c>Stages</c>.</returns>
    public bool Contains(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return path.StartsWith(Path, StringComparison.Ordinal) && ( path.Length == Path.Length || path[Path.Length] is '.' or '[' );
    }

    // The rules that run may be about more than the field, whose failures would take the place of its own.
    private bool IsWider => _prefix.Length + _member.Length != Path.Length;

    /// <summary>
    ///     Validates the field, if none of its rules waits.
    /// </summary>
    /// <param name="limits">What it may cost, and how many failures the field can have.</param>
    /// <param name="result">Its failures, whose paths start at the whole value, when the method returns <see langword="true" />.</param>
    /// <returns><see langword="false" /> when a rule of the field is asynchronous.</returns>
    public bool TryValidate(ValidationLimits limits, out ValidationResult result)
    {
        using (Begin(limits))
        {
            if (!_members.TryValidate(_member, out result)) return false;
        }

        result = Own(result);
        return true;
    }

    /// <summary>
    ///     Validates the field.
    /// </summary>
    /// <param name="limits">What it may cost, and how many failures the field can have.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Its failures, whose paths start at the whole value.</returns>
    public async ValueTask<ValidationResult> ValidateAsync(ValidationLimits limits, CancellationToken cancellationToken = default)
    {
        using (Begin(limits))
        {
            return Own(await _members.ValidateAsync(_member, cancellationToken).ConfigureAwait(false));
        }
    }

    private ValidationLimitsScope Begin(ValidationLimits limits)
    {
        ArgumentNullException.ThrowIfNull(limits);
        return ( IsWider ? new() { MaxFailures = int.MaxValue, MaxPatternTime = limits.MaxPatternTime } : limits ).Begin();
    }

    private ValidationResult Own(ValidationResult result)
    {
        if (result.Failures.IsEmpty) return result;
        var own = new List<ValidationFailure>(result.Failures.Length);
        foreach (var failure in result.Failures)
        {
            // A list that was cut says so for the field it is about.
            var path = failure.Code == ValidationLimits.MoreFailures ? Path : _prefix + failure.Path;
            if (Contains(path)) own.Add(new(path, failure.Code, failure.Message, failure.Severity, failure.Arguments));
        }

        return new([.. own]);
    }
}
