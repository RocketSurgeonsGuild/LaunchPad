using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Rendering;
using NodaTime;
using NodaTime.Text;

namespace Sample.BlazorServer.Shared;

/// <summary>
///     An input for a NodaTime <see cref="OffsetDateTime" />, or a nullable one, as the browser's <c>datetime-local</c> input, which
///     <see cref="InputDate{TValue}" /> doesn't offer for NodaTime. The browser edits the local date and time; the value keeps its offset (UTC
///     for a value that has none yet). An empty input is no value, which only a nullable one accepts.
/// </summary>
/// <typeparam name="TValue"><see cref="OffsetDateTime" /> or <see cref="Nullable{T}" /> of it.</typeparam>
public sealed class InputOffsetDateTime<TValue> : InputBase<TValue>
{
    private static readonly LocalDateTimePattern Pattern = LocalDateTimePattern.CreateWithInvariantCulture("uuuu'-'MM'-'dd'T'HH':'mm");

    /// <inheritdoc />
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "input");
        builder.AddMultipleAttributes(1, AdditionalAttributes);
        builder.AddAttribute(2, "type", "datetime-local");
        if (!string.IsNullOrEmpty(NameAttributeValue)) builder.AddAttribute(3, "name", NameAttributeValue);
        builder.AddAttribute(4, "class", CssClass);
        builder.AddAttribute(5, "value", CurrentValueAsString);
        builder.AddAttribute(6, "onchange", EventCallback.Factory.CreateBinder<string?>(this, value => CurrentValueAsString = value, CurrentValueAsString));
        builder.SetUpdatesAttributeName("value");
        builder.CloseElement();
    }

    /// <inheritdoc />
    protected override string FormatValueAsString(TValue? value) => value is OffsetDateTime dateTime ? Pattern.Format(dateTime.LocalDateTime) : "";

    /// <inheritdoc />
    protected override bool TryParseValueFromString(string? value, [MaybeNullWhen(false)] out TValue result, [NotNullWhen(false)] out string? validationErrorMessage)
    {
        validationErrorMessage = null;
        if (string.IsNullOrEmpty(value) && Nullable.GetUnderlyingType(typeof(TValue)) is { })
        {
            // no value: TValue is a nullable OffsetDateTime
            result = default!;
            return true;
        }

        if (Pattern.Parse(value ?? "") is { Success: true, Value: var local })
        {
            var offset = CurrentValue is OffsetDateTime current ? current.Offset : Offset.Zero;
            result = (TValue)(object)local.WithOffset(offset);
            return true;
        }

        result = default;
        validationErrorMessage = $"{DisplayName ?? FieldIdentifier.FieldName} must be a date and time.";
        return false;
    }
}
