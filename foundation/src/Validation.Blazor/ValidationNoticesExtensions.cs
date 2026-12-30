using Microsoft.AspNetCore.Components.Forms;

namespace Rocket.Surgery.LaunchPad.Validation.Blazor;

/// <summary>
///     The warnings and information a <see cref="LaunchPadValidator" /> found, for a component that shows them its own way: draw them again
///     when <see cref="EditContext.OnValidationStateChanged" /> is raised.
/// </summary>
[PublicAPI]
public static class ValidationNoticesExtensions
{
    /// <summary>
    ///     The warnings and information of the whole form.
    /// </summary>
    /// <param name="editContext">The form's context.</param>
    /// <returns>The failures that keep nobody from submitting the form.</returns>
    public static IReadOnlyList<ValidationFailure> GetValidationNotices(this EditContext editContext)
    {
        ArgumentNullException.ThrowIfNull(editContext);
        return [.. FormNotices.Of(editContext).Items.Select(static z => z.Failure)];
    }

    /// <summary>
    ///     The warnings and information of a field.
    /// </summary>
    /// <param name="editContext">The form's context.</param>
    /// <param name="field">The field.</param>
    /// <returns>The failures that keep nobody from submitting the form.</returns>
    public static IReadOnlyList<ValidationFailure> GetValidationNotices(this EditContext editContext, FieldIdentifier field)
    {
        ArgumentNullException.ThrowIfNull(editContext);
        return [.. FormNotices.Of(editContext).Items.Where(z => z.Field.Equals(field)).Select(static z => z.Failure)];
    }
}

/// <summary>The notices of a form, which its context holds.</summary>
internal sealed class FormNotices
{
    private static readonly object Key = new();

    public IReadOnlyList<Shown> Items { get; private set; } = [];

    public void Set(IEnumerable<Shown> items) => Items = [.. items];

    public static FormNotices Of(EditContext context)
    {
        if (context.Properties.TryGetValue(Key, out var found)) return (FormNotices)found;
        var notices = new FormNotices();
        context.Properties[Key] = notices;
        return notices;
    }
}
