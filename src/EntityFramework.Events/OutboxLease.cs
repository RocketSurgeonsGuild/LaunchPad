using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

/// <summary>
///     The one row that says which instance of the application sends the outbox, and until when. The sender inserts it when it is missing: a
///     row seeded by the model would be in every migration.
/// </summary>
[PublicAPI]
[Table("LaunchPadOutboxLease")]
public sealed class OutboxLease
{
    /// <summary>
    ///     The key of the one row.
    /// </summary>
    internal const int OutboxId = 1;

    /// <summary>
    ///     The row's key.
    /// </summary>
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int Id { get; init; }

    /// <summary>
    ///     The instance that holds the lease. Every sender has an ID of its own, which it makes when it starts.
    /// </summary>
    public Guid Holder { get; init; }

    /// <summary>
    ///     When the lease ends unless its holder renews it, by the database's clock.
    /// </summary>
    public DateTimeOffset ExpiresAt { get; init; }
}
