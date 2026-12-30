using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Options;

namespace Rocket.Surgery.LaunchPad.Validation.Blazor;

/// <summary>
///     Validates the model of the surrounding <see cref="EditForm" /> with the validator LaunchPad generated for it, and reports the
///     failures through the form's <see cref="EditContext" /> so the validation summary and messages show them.
/// </summary>
/// <remarks>
///     <para>
///         A field is validated when it changes, with the rules of that member alone (<see cref="IValidateMembers{T}" />): at once when
///         they are synchronous, and otherwise as an asynchronous field validation of the form
///         (<see cref="EditContext.RegisterAsyncFieldValidator" />), so <see cref="EditContext.IsValidationPending(in FieldIdentifier)" />
///         is <see langword="true" /> for the field until its rules have run, and a later change cancels an earlier one. The view model
///         of a <c>[Mutable]</c> type is validated this way with the rules of the type it is of, without making one.
///     </para>
///     <para>
///         The whole model is validated when the form asks with <see cref="EditContext.ValidateAsync" />, which a form's submit
///         uses. <see cref="EditContext.Validate" />, which is obsolete, can't wait: with this validator the form throws, as it does
///         for any asynchronous validator.
///     </para>
///     <para>
///         The validator is found by the model's type among those the generated <c>Add...Validators</c> methods registered
///         (<see cref="ObjectValidators" />), with no reflection. A model without one is an error. A failure is shown on the field its
///         path names; warnings and information are shown as messages too. A form shows no more failures than
///         <see cref="ValidationLimits.MaxFailures" />, and says in its summary when there are more.
///     </para>
/// </remarks>
[PublicAPI]
public sealed class LaunchPadValidator : ComponentBase, IDisposable
{
    private EditContext? _editContext;
    private ValidationMessageStore? _messages;
    private ObjectValidator? _validator;

    [CascadingParameter]
    private EditContext? CurrentEditContext { get; set; }

    [Inject]
    private IServiceProvider Services { get; set; } = null!;

    [Inject]
    private ObjectValidators Validators { get; set; } = null!;

    /// <inheritdoc />
    public void Dispose() => Detach();

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (ReferenceEquals(CurrentEditContext, _editContext)) return;
        Detach();
        _editContext = CurrentEditContext ?? throw new InvalidOperationException($"{nameof(LaunchPadValidator)} must be placed inside an {nameof(EditForm)}.");
        _messages = new(_editContext);
        _validator = null;
        _editContext.OnValidationRequested += OnValidationRequested;
        _editContext.OnFieldChanged += OnFieldChanged;
    }

    private void Detach()
    {
        if (_editContext is null) return;
        _editContext.OnValidationRequested -= OnValidationRequested;
        _editContext.OnFieldChanged -= OnFieldChanged;
        _editContext = null;
    }

    private ValidationLimits Limits => ( Services.GetService(typeof(IOptions<ValidationLimits>)) as IOptions<ValidationLimits> )?.Value ?? new();

    private ObjectValidator Validator(EditContext context) =>
        _validator ??= Validators.Find(context.Model.GetType())
         ?? throw new InvalidOperationException(
                $"No validator is registered for {context.Model.GetType()}: it has no rules, or the Add...Validators method of its assembly was not called."
            );

    private void OnValidationRequested(object? sender, ValidationRequestedEventArgs e)
    {
        var context = _editContext!;
        var validator = Validator(context);

        // Validation is asynchronous: the form awaits it in ValidateAsync, and refuses it in Validate, as it does any asynchronous validator.
        e.AddAsyncValidator(cancellationToken => ValidateModel(context, validator, cancellationToken));
    }

    private async Task ValidateModel(EditContext context, ObjectValidator validator, CancellationToken cancellationToken)
    {
        ValidationResult result;
        using (Limits.Begin())
        {
            result = await validator.ValidateAsync(Services, context.Model, cancellationToken).ConfigureAwait(true);
        }

        cancellationToken.ThrowIfCancellationRequested();
        if (ReferenceEquals(context, _editContext)) Report(context, result);
    }

    // Every failure of the model replaces what was shown before.
    private void Report(EditContext context, ValidationResult result)
    {
        _messages!.Clear();
        foreach (var failure in result.Failures)
        {
            _messages.Add(context.Field(failure.Path), failure.Message);
        }

        context.NotifyValidationStateChanged();
    }

    private void OnFieldChanged(object? sender, FieldChangedEventArgs e)
    {
        var context = _editContext!;
        var field = e.FieldIdentifier;
        // A field of another object (a nested model) is validated with the whole model.
        if (!ReferenceEquals(field.Model, context.Model)) return;

        var validator = Validator(context);
        using (Limits.Begin())
        {
            if (validator.TryValidateMember(Services, context.Model, field.FieldName, out var result))
            {
                Report(context, field, result);
                return;
            }
        }

        context.RegisterAsyncFieldValidator(field, cancellationToken => ValidateField(context, validator, field, cancellationToken));
    }

    private async Task ValidateField(EditContext context, ObjectValidator validator, FieldIdentifier field, CancellationToken cancellationToken)
    {
        ValidationResult result;
        using (Limits.Begin())
        {
            result = await validator.ValidateMemberAsync(Services, context.Model, field.FieldName, cancellationToken).ConfigureAwait(true);
        }

        // The field changed again, or the form went away, while its rules ran: a later validation answers for it.
        cancellationToken.ThrowIfCancellationRequested();
        if (ReferenceEquals(context, _editContext)) Report(context, field, result);
    }

    private void Report(EditContext context, in FieldIdentifier field, ValidationResult result)
    {
        _messages!.Clear(field);
        foreach (var failure in result.Failures)
        {
            _messages.Add(field, failure.Message);
        }

        context.NotifyValidationStateChanged();
    }
}
