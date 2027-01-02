using Microsoft.EntityFrameworkCore;

using Showcase.LaunchSite.Events;
using Showcase.LaunchSite.Received;

namespace Showcase.LaunchSite.Domain;

/// <summary>
///     The data of the launch site. Nothing here says that it has an outbox and an inbox too: the registrations of
///     <see cref="LaunchSiteEvents" /> and <see cref="LaunchSiteReceipts" /> add them.
/// </summary>
public class LaunchSiteContext(DbContextOptions<LaunchSiteContext> options) : DbContext(options)
{
    public DbSet<Booster> Boosters => Set<Booster>();

    public DbSet<Payload> Payloads => Set<Payload>();

    public DbSet<Launch> Launches => Set<Launch>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Booster>(
            booster =>
            {
                booster.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
                booster.Property(x => x.SerialNumber).HasMaxLength(40);
                booster.HasIndex(x => x.Status);
            }
        );
        modelBuilder.Entity<Payload>(
            payload =>
            {
                payload.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
                payload.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20);
                payload.Property(x => x.Name).HasMaxLength(100);
                payload.HasIndex(x => x.Status);
            }
        );
        modelBuilder.Entity<Launch>(
            launch =>
            {
                launch.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
                launch.Property(x => x.Mission).HasMaxLength(100);
                launch.Property(x => x.Pad).HasMaxLength(10);
                launch.Property(x => x.CancelReason).HasMaxLength(200);
                // Two requests that change one launch at once: the second fails, and is answered 412.
                launch.Property(x => x.Revision).IsConcurrencyToken();
                launch.HasIndex(x => new { x.Status, x.PlannedFor });
            }
        );
    }
}

/// <summary>A booster that has reached the launch site.</summary>
public class Booster
{
    public BoosterId Id { get; init; }

    public required string SerialNumber { get; init; }

    public int Engines { get; init; }

    public StockStatus Status { get; set; }

    /// <summary>How often it has flown and come back.</summary>
    public int Flights { get; set; }

    public DateTimeOffset ArrivedAt { get; init; }
}

/// <summary>A payload that has reached the launch site.</summary>
public class Payload
{
    public PayloadId Id { get; init; }

    public required string Name { get; init; }

    public PayloadKind Kind { get; init; }

    public int MassKilograms { get; init; }

    public StockStatus Status { get; set; }

    public DateTimeOffset ArrivedAt { get; init; }
}

/// <summary>Where a booster or a payload is. Only what is <see cref="Available" /> counts as inventory.</summary>
public enum StockStatus
{
    /// <summary>In the hangar, free for a launch.</summary>
    Available,

    /// <summary>On a pad, for a launch that hasn't left.</summary>
    Mounted,

    /// <summary>In flight.</summary>
    Flying,

    /// <summary>A payload in its orbit. It doesn't come back.</summary>
    Deployed,

    /// <summary>Lost with its rocket.</summary>
    Lost,
}

/// <summary>A launch, from its plan to its end.</summary>
public class Launch
{
    public LaunchId Id { get; init; }

    public required string Mission { get; set; }

    public required string Pad { get; set; }

    public DateTimeOffset PlannedFor { get; set; }

    public LaunchStatus Status { get; set; }

    public BoosterId? BoosterId { get; set; }

    public PayloadId? PayloadId { get; set; }

    /// <summary>Counts the changes of the plan, from 1: the entity tag of the launch.</summary>
    public int Revision { get; set; }

    public string? CancelReason { get; set; }

    public DateTimeOffset CreatedAt { get; init; }
}

public enum LaunchStatus
{
    /// <summary>Planned, and waiting for a booster and a payload.</summary>
    Planned,

    /// <summary>A booster stands on the pad with a payload: the control room can launch it.</summary>
    Ready,

    /// <summary>It has left the pad.</summary>
    Launched,

    /// <summary>The payload is in orbit.</summary>
    Completed,

    /// <summary>The rocket was lost.</summary>
    Lost,

    /// <summary>Called off before it left.</summary>
    Cancelled,
}
