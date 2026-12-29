using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Rocket.Surgery.LaunchPad.Events;

namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

/// <summary>
///     The tables of the outbox and its lease, which are part of the application's own model and migrations.
/// </summary>
/// <remarks>
///     It says as much as the attributes of an entity would and no more, whenever it runs: the application's <c>OnModelCreating</c> can change any
///     of it, such as a table's name, before or after.
/// </remarks>
internal static class OutboxModel
{
    public static void Configure(IConventionModelBuilder model)
    {
        if (model.Entity(typeof(OutboxMessage), fromDataAnnotation: true) is { } message)
        {
            message.ToTable("LaunchPadOutbox", fromDataAnnotation: true);
            Key(message, nameof(OutboxMessage.Sequence), ValueGenerated.OnAdd);
            MaxLength(message, nameof(OutboxMessage.EventId), 64);
            MaxLength(message, nameof(OutboxMessage.EventHost), 512);
            MaxLength(message, nameof(OutboxMessage.EventName), 512);
            MaxLength(message, nameof(OutboxMessage.TraceParent), 128);
        }

        if (model.Entity(typeof(OutboxLease), fromDataAnnotation: true) is { } lease)
        {
            lease.ToTable("LaunchPadOutboxLease", fromDataAnnotation: true);
            Key(lease, nameof(OutboxLease.Id), ValueGenerated.Never);
        }
    }

    private static void Key(IConventionEntityTypeBuilder entity, string name, ValueGenerated valueGenerated)
    {
        if (Property(entity, name) is not { } property) return;
        entity.PrimaryKey([property.Metadata], fromDataAnnotation: true);
        property.ValueGenerated(valueGenerated, fromDataAnnotation: true);
    }

    private static void MaxLength(IConventionEntityTypeBuilder entity, string name, int length) => Property(entity, name)?.HasMaxLength(length, fromDataAnnotation: true);

    private static IConventionPropertyBuilder? Property(IConventionEntityTypeBuilder entity, string name) =>
        entity.Property(entity.Metadata.ClrType.GetProperty(name)!, fromDataAnnotation: true);
}
