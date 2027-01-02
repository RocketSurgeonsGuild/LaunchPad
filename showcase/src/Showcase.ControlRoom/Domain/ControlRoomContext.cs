using Microsoft.EntityFrameworkCore;

using Showcase.ControlRoom.Events;
using Showcase.ControlRoom.Received;

namespace Showcase.ControlRoom.Domain;

/// <summary>
///     The data of the control room. Nothing here says that it has an outbox and an inbox too: the registrations of
///     <see cref="ControlRoomEvents" /> and <see cref="ControlRoomReceipts" /> add them.
/// </summary>
public class ControlRoomContext(DbContextOptions<ControlRoomContext> options) : DbContext(options)
{
    public DbSet<Flight> Flights => Set<Flight>();

    public DbSet<LogEntry> Log => Set<LogEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Flight>(
            flight =>
            {
                flight.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
                flight.Property(x => x.ToldStatus).HasConversion<string>().HasMaxLength(20);
                flight.Property(x => x.Mission).HasMaxLength(100);
                flight.Property(x => x.Pad).HasMaxLength(10);
                flight.Property(x => x.BoosterSerialNumber).HasMaxLength(40);
                flight.Property(x => x.PayloadName).HasMaxLength(100);
                flight.Property(x => x.AbortReason).HasMaxLength(200);
                flight.HasIndex(x => x.Status);
            }
        );
        modelBuilder.Entity<LogEntry>(
            entry =>
            {
                entry.Property(x => x.Message).HasMaxLength(300);
                entry.HasIndex(x => x.At);
            }
        );
    }
}

/// <summary>A launch, as the control room follows it.</summary>
public class Flight
{
    /// <summary>The launch site's ID of the launch.</summary>
    public LaunchId Id { get; init; }

    public required string Mission { get; set; }

    public required string Pad { get; set; }

    public DateTimeOffset PlannedFor { get; set; }

    /// <summary>The revision of the launch site's plan this is. An older one that arrives late changes nothing.</summary>
    public int PlanRevision { get; set; }

    public FlightStatus Status { get; set; }

    /// <summary>The status the watchers were told last. The flight director tells them when it differs.</summary>
    public FlightStatus? ToldStatus { get; set; }

    public BoosterId? BoosterId { get; set; }

    public string? BoosterSerialNumber { get; set; }

    public PayloadId? PayloadId { get; set; }

    public string? PayloadName { get; set; }

    /// <summary>An operator holds the launch: it doesn't leave at its planned time.</summary>
    public bool OnHold { get; set; }

    /// <summary>An operator has asked to end the flight. The flight director does it on its next look.</summary>
    public string? AbortReason { get; set; }

    public DateTimeOffset? LaunchedAt { get; set; }

    public DateTimeOffset? PayloadDeployedAt { get; set; }

    public DateTimeOffset? BoosterLandedAt { get; set; }

    public DateTimeOffset? BoosterLostAt { get; set; }

    public DateTimeOffset? LostAt { get; set; }
}

/// <summary>A line of the mission log: something the control room heard or did.</summary>
public class LogEntry
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public LaunchId? LaunchId { get; init; }

    public required string Message { get; init; }

    public DateTimeOffset At { get; init; }
}
