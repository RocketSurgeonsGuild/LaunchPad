using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Rocket.Surgery.LaunchPad.Events.EntityFramework;

namespace Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework;

/// <summary>
///     The tables of the outbox and its lease, which only a context whose event hosts send events has.
/// </summary>
internal sealed class OutboxModel : TableModel
{
    /// <summary>The tables.</summary>
    public static OutboxModel Tables { get; } = new();

    protected override IReadOnlyList<(Type Entity, string[] Times)> Entities { get; } =
    [
        (typeof(OutboxMessage), [nameof(OutboxMessage.Time), nameof(OutboxMessage.ReportedAt), nameof(OutboxMessage.RefusedAt)]),
        (typeof(OutboxLease), [nameof(OutboxLease.ExpiresAt)]),
    ];

    protected override void Configure(IConventionModelBuilder model)
    {
        if (model.Entity(typeof(OutboxMessage), fromDataAnnotation: true) is { } message)
        {
            message.ToTable("LaunchPadOutbox", fromDataAnnotation: true);
            Key(message, nameof(OutboxMessage.Sequence), ValueGenerated.OnAdd);
            MaxLength(message, nameof(OutboxMessage.EventId), 64);
            MaxLength(message, nameof(OutboxMessage.EventHost), 512);
            MaxLength(message, nameof(OutboxMessage.EventName), 512);
            MaxLength(message, nameof(OutboxMessage.TraceParent), 128);
            // The next to send are read past all that were refused, and the oldest of those are listed and deleted.
            if (Property(message, nameof(OutboxMessage.RefusedAt)) is { } refusedAt && Property(message, nameof(OutboxMessage.Sequence)) is { } sequence)
            {
                message.HasIndex([refusedAt.Metadata, sequence.Metadata], fromDataAnnotation: true);
            }
        }

        if (model.Entity(typeof(OutboxLease), fromDataAnnotation: true) is { } lease)
        {
            lease.ToTable("LaunchPadOutboxLease", fromDataAnnotation: true);
            Key(lease, nameof(OutboxLease.Id), ValueGenerated.Never);
        }
    }
}
