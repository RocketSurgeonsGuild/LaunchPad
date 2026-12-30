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
///         of a <c>[Mutable]</c> type is validated this way with the rules of the type it is of.
///     </para>
///     <para>
///         The whole model is validated when the form asks with <see cref="EditContext.ValidateAsync" />, which a form's submit
///         uses. <see cref="EditContext.Validate" />, which is obsolete, can't wait: with this validator the form throws, as it does
///         for any asynchronous validator.
///     </para>
///     <para>
///         Only errors are messages of the form, so only they keep it from being submitted. Warnings and information are its notices:
///         <see cref="ValidationNotice{TValue}" /> shows those of a field, <see cref="ValidationNoticeSummary" /> all of them, and
///         <see cref="ValidationNoticesExtensions" /> gives them to a component of the application.
///     </para>
///     <para>
///         A failure is shown at the input of the object and member its path names, those of nested objects and of the items of a list
///         included. The validator is found by the model's type among those the generated <c>Add...Validators</c> methods registered
///         (<see cref="ObjectValidators" />), and the generated validators say which objects they validate (<see cref="ValidatedFields" />),
///         with no reflection. A model without a validator is an error. A form shows no more failures than
///         <see cref="ValidationLimits.MaxFailures" />, and says in its summary when there are more.
///     </para>
/// </remarks>
[PublicAPI]
public sealed class LaunchPadValidator : ComponentBase, IDisposable
{
    private readonly List<Shown> _shown = [];
    private EditContext? _editContext;
    private ValidationMessageStore? _messages;
    private ObjectValidator? _validator;
    private int _changes;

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

        // What nobody validates any more must not keep the form from being submitted.
        _shown.Clear();
        _messages!.Clear();
        FormNotices.Of(_editContext).Set([]);
        _editContext.NotifyValidationStateChanged();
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
        int changes;
        do
        {
            changes = _changes;
            using (Limits.Begin())
            {
                result = await validator.ValidateAsync(Services, context.Model, cancellationToken).ConfigureAwait(true);
            }

            // The form has no validator any more, so nobody knows whether what it holds now is valid: it isn't submitted.
            cancellationToken.ThrowIfCancellationRequested();
            if (!ReferenceEquals(context, _editContext)) throw new OperationCanceledException();
        }
        // What was changed while the rules ran would be submitted without having been validated.
        while (changes != _changes);

        Report(context, result);
    }

    // Every failure of the model replaces what was shown before.
    private void Report(EditContext context, ValidationResult result)
    {
        _shown.Clear();
        Show(context, Fields(context), result);
    }

    private void OnFieldChanged(object? sender, FieldChangedEventArgs e)
    {
        _changes++;
        var context = _editContext!;
        var identifier = e.FieldIdentifier;

        // The model's validator doesn't validate every object an input can be about.
        if (Fields(context).Find(identifier.Model, identifier.FieldName) is not { } field) return;
        if (field.TryValidate(Limits, out var result))
        {
            Report(context, identifier, field, result);
            return;
        }

        context.RegisterAsyncFieldValidator(identifier, cancellationToken => ValidateField(context, identifier, field, cancellationToken));
    }

    private async Task ValidateField(EditContext context, FieldIdentifier identifier, ValidatedField field, CancellationToken cancellationToken)
    {
        var result = await field.ValidateAsync(Limits, cancellationToken).ConfigureAwait(true);

        // The field changed again, or the form went away, while its rules ran: a later validation answers for it.
        cancellationToken.ThrowIfCancellationRequested();
        if (ReferenceEquals(context, _editContext)) Report(context, identifier, field, result);
    }

    // The failures of a field replace those shown for it and for what is in it.
    private void Report(EditContext context, in FieldIdentifier identifier, ValidatedField validated, ValidationResult result)
    {
        var fields = Fields(context);

        // An item may have moved in its list, or left it, while its rules ran.
        if (fields.Find(identifier.Model, identifier.FieldName) is not { } field) return;
        for (var i = _shown.Count - 1; i >= 0; i--)
        {
            var shown = _shown[i];
            var path = shown.Field.Model == context.Model ? shown.Field.FieldName : fields.Find(shown.Field.Model, shown.Field.FieldName)?.Path;
            if (path is null || shown.Field.Equals(identifier) || field.Contains(path)) _shown.RemoveAt(i);
        }

        if (field.Path != validated.Path)
        {
            result = new([.. result.Failures.Select(z => new ValidationFailure(field.Path + z.Path[validated.Path.Length..], z.Code, z.Message, z.Severity, z.Arguments))]);
        }

        Show(context, fields, result);
    }

    private void Show(EditContext context, ValidatedFields fields, ValidationResult result)
    {
        foreach (var failure in result.Failures)
        {
            var (owner, member) = fields.Locate(failure.Path);
            _shown.Add(new(new(owner, member), failure));
        }

        _messages!.Clear();
        foreach (var (field, failure) in _shown)
        {
            if (failure.Severity == ValidationSeverity.Error) _messages.Add(field, failure.Message);
        }

        FormNotices.Of(context).Set(_shown.Where(static z => z.Failure.Severity != ValidationSeverity.Error));
        context.NotifyValidationStateChanged();
    }

    // Those the model has now: a list may have changed since the last time.
    private ValidatedFields Fields(EditContext context) => Validator(context).Fields(Services, context.Model);
}

/// <summary>A failure and the field of the form it is shown at.</summary>
internal readonly record struct Shown(FieldIdentifier Field, ValidationFailure Failure);
