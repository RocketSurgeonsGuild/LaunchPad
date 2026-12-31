using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Rocket.Surgery.LaunchPad.Events.EntityFramework;

/// <summary>
///     The tables of the outbox, its lease and the inbox, which are part of the application's own model and migrations.
/// </summary>
/// <remarks>
///     It says as much as the attributes of an entity would and no more, whenever it runs: the application's <c>OnModelCreating</c> can change any
///     of it but the times, such as a table's name, before or after. All of the tables are there whichever of them an application uses, so that a context has the
///     same migrations whether its event hosts or <c>AddLaunchPadEvents</c> added them.
/// </remarks>
internal static class EventsModel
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

        if (model.Entity(typeof(InboxMessage), fromDataAnnotation: true) is { } handled)
        {
            handled.ToTable("LaunchPadInbox", fromDataAnnotation: true);
            Key(handled, nameof(InboxMessage.Key), ValueGenerated.Never);
            MaxLength(handled, nameof(InboxMessage.Key), 32);
            MaxLength(handled, nameof(InboxMessage.Subscription), 512);
            MaxLength(handled, nameof(InboxMessage.EventName), 512);
            // The oldest are deleted.
            if (Property(handled, nameof(InboxMessage.HandledAt)) is { } handledAt) handled.HasIndex([handledAt.Metadata], fromDataAnnotation: true);
        }
    }

    /// <summary>Takes the tables out of a model that isn't the application's.</summary>
    public static void Remove(IConventionModelBuilder model)
    {
        foreach (var type in (Type[])[typeof(OutboxMessage), typeof(OutboxLease), typeof(InboxMessage)])
        {
            if (model.Metadata.FindEntityType(type) is { } entity) model.HasNoEntityType(entity, fromDataAnnotation: true);
        }
    }

    /// <summary>
    ///     Makes the times what the outbox and the inbox compare with the database's clock: UTC, as exact as the database can be. A rule the
    ///     application has for its own times, such as a converter to a number or a precision of seconds, would stop the sender or end its lease
    ///     early, so it doesn't reach these.
    /// </summary>
    public static void KeepTimes(IMutableModel model)
    {
        Time(typeof(OutboxMessage), nameof(OutboxMessage.Time));
        Time(typeof(OutboxMessage), nameof(OutboxMessage.ReportedAt));
        Time(typeof(OutboxMessage), nameof(OutboxMessage.RefusedAt));
        Time(typeof(OutboxLease), nameof(OutboxLease.ExpiresAt));
        Time(typeof(InboxMessage), nameof(InboxMessage.HandledAt));

        void Time(Type entity, string name)
        {
            if (model.FindEntityType(entity)?.FindProperty(name) is not { } property) return;
            property.SetProviderClrType(null);
            property.SetValueComparer((ValueComparer?)null);
            property.SetColumnType(null);
            property.SetPrecision(null);
            property.SetValueConverter(new UtcConverter());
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

    /// <summary>Most databases give a time back without saying that it is UTC, and PostgreSQL takes no other.</summary>
    private sealed class UtcConverter() : ValueConverter<DateTime, DateTime>(
        time => time.Kind == DateTimeKind.Local ? time.ToUniversalTime() : DateTime.SpecifyKind(time, DateTimeKind.Utc),
        time => DateTime.SpecifyKind(time, DateTimeKind.Utc)
    );
}
