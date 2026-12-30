using System.Linq.Expressions;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Rendering;

namespace Rocket.Surgery.LaunchPad.Validation.Blazor;

/// <summary>
///     Shows the warnings and information of one field of the surrounding <see cref="EditForm" />, as <see cref="ValidationMessage{TValue}" />
///     shows its errors: a <c>div</c> for each, of the class <c>validation-warning</c> or <c>validation-info</c>.
/// </summary>
/// <typeparam name="TValue">The type of the field.</typeparam>
[PublicAPI]
public sealed class ValidationNotice<TValue> : ValidationNoticesBase
{
    private Expression<Func<TValue>>? _for;
    private FieldIdentifier _field;

    /// <summary>
    ///     The field: <c>For="() => Model.Name"</c>.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public Expression<Func<TValue>>? For { get; set; }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        if (For is null) throw new InvalidOperationException($"{GetType().Name} requires a value for the {nameof(For)} parameter.");
        if (For == _for) return;
        _field = FieldIdentifier.Create(For);
        _for = For;
    }

    /// <inheritdoc />
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        foreach (var notice in Form.GetValidationNotices(_field))
        {
            builder.OpenElement(0, "div");
            builder.AddAttribute(1, "class", ClassOf(notice));
            builder.AddMultipleAttributes(2, AdditionalAttributes);
            builder.AddContent(3, notice.Message);
            builder.CloseElement();
        }
    }
}

/// <summary>
///     Shows the warnings and information of the whole of the surrounding <see cref="EditForm" />, as <see cref="ValidationSummary" /> shows
///     its errors: a <c>ul</c> of the class <c>validation-notices</c>, whose items have the class <c>validation-warning</c> or
///     <c>validation-info</c>. There is none where there is nothing to say.
/// </summary>
[PublicAPI]
public sealed class ValidationNoticeSummary : ValidationNoticesBase
{
    /// <inheritdoc />
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        var notices = Form.GetValidationNotices();
        if (notices.Count == 0) return;
        builder.OpenElement(0, "ul");
        builder.AddAttribute(1, "class", "validation-notices");
        builder.AddMultipleAttributes(2, AdditionalAttributes);
        foreach (var notice in notices)
        {
            builder.OpenElement(3, "li");
            builder.AddAttribute(4, "class", ClassOf(notice));
            builder.AddContent(5, notice.Message);
            builder.CloseElement();
        }

        builder.CloseElement();
    }
}

/// <summary>
///     Draws again when the validation of the surrounding form has something new to say.
/// </summary>
[PublicAPI]
public abstract class ValidationNoticesBase : ComponentBase, IDisposable
{
    private EditContext? _form;

    private protected ValidationNoticesBase() { }

    /// <summary>
    ///     What else the element has: <c>class</c> replaces LaunchPad's.
    /// </summary>
    [Parameter(CaptureUnmatchedValues = true)]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    [CascadingParameter]
    private EditContext? CurrentEditContext { get; set; }

    private protected EditContext Form => _form!;

    /// <inheritdoc />
    public void Dispose()
    {
        Detach();
        GC.SuppressFinalize(this);
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (CurrentEditContext is null) throw new InvalidOperationException($"{GetType().Name} must be placed inside an {nameof(EditForm)}.");
        if (ReferenceEquals(CurrentEditContext, _form)) return;
        Detach();
        _form = CurrentEditContext;
        _form.OnValidationStateChanged += OnValidationStateChanged;
    }

    private protected static string ClassOf(ValidationFailure notice) => notice.Severity == ValidationSeverity.Warning ? "validation-warning" : "validation-info";

    private void Detach()
    {
        _form?.OnValidationStateChanged -= OnValidationStateChanged;
        _form = null;
    }

    private void OnValidationStateChanged(object? sender, ValidationStateChangedEventArgs e) => _ = InvokeAsync(StateHasChanged);
}
