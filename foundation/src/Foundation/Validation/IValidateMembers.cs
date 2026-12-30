namespace Rocket.Surgery.LaunchPad.Validation;

/// <summary>
///     Validates one member of a <typeparamref name="T" /> at a time: what a form does when a field changes. Every generated validator is one.
/// </summary>
/// <remarks>
///     The rules checked are those declared for the member, with the member's current value. A member with no rules is valid. The view model
///     of a <c>[Mutable]</c> type checks the rules of the type it is of this way without making one, so a rule that reads the whole value is
///     left to the validation of the whole view model.
/// </remarks>
/// <typeparam name="T">The type validated.</typeparam>
[PublicAPI]
public interface IValidateMembers<in T>
{
    /// <summary>
    ///     Validates one member, if none of its rules waits.
    /// </summary>
    /// <param name="value">The value the member is of.</param>
    /// <param name="member">The member's name.</param>
    /// <param name="result">The failures of the member's rules, when the method returns <see langword="true" />.</param>
    /// <returns><see langword="false" /> when a rule of the member is asynchronous: validate it with <see cref="ValidateMemberAsync" />.</returns>
    bool TryValidateMember(T value, string member, out ValidationResult result);

    /// <summary>
    ///     Validates one member.
    /// </summary>
    /// <param name="value">The value the member is of.</param>
    /// <param name="member">The member's name.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The failures of the member's rules.</returns>
    ValueTask<ValidationResult> ValidateMemberAsync(T value, string member, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Adds the objects in a value that are validated with it, so that a form can tell which input a failure is about. A validator that
    ///     validates none adds nothing.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">Where to add them.</param>
    void FindNested(T value, ValidatedFields fields) { }
}
