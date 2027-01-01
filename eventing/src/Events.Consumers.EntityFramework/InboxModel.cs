using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Rocket.Surgery.LaunchPad.Events.EntityFramework;

namespace Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework;

/// <summary>
///     The table of the inbox, which only a context whose event hosts receive events has.
/// </summary>
internal sealed class InboxModel : TableModel
{
    /// <summary>The table.</summary>
    public static InboxModel Table { get; } = new();

    protected override IReadOnlyList<(Type Entity, string[] Times)> Entities { get; } = [(typeof(InboxMessage), [nameof(InboxMessage.HandledAt)])];

    protected override void Configure(IConventionModelBuilder model)
    {
        if (model.Entity(typeof(InboxMessage), fromDataAnnotation: true) is not { } handled) return;
        handled.ToTable("LaunchPadInbox", fromDataAnnotation: true);
        Key(handled, nameof(InboxMessage.Key), ValueGenerated.Never);
        MaxLength(handled, nameof(InboxMessage.Key), 32);
        MaxLength(handled, nameof(InboxMessage.Subscription), 512);
        MaxLength(handled, nameof(InboxMessage.EventName), 512);
        // The oldest are deleted.
        if (Property(handled, nameof(InboxMessage.HandledAt)) is { } handledAt) handled.HasIndex([handledAt.Metadata], fromDataAnnotation: true);
    }
}
