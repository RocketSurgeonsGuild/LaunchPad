using Microsoft.EntityFrameworkCore;

namespace Showcase.Archive;

/// <summary>How a mission went, as far as the archive has heard.</summary>
public enum MissionOutcome
{
    /// <summary>The rocket has left and nothing else is known.</summary>
    InFlight,

    /// <summary>The payload is in its orbit.</summary>
    Deployed,

    /// <summary>The rocket was lost with its payload.</summary>
    Lost,
}

/// <summary>What became of the booster.</summary>
public enum BoosterOutcome
{
    /// <summary>It hasn't come down yet.</summary>
    Unknown,

    /// <summary>It landed, and flies again.</summary>
    Returned,

    /// <summary>It didn't.</summary>
    Lost,
}

/// <summary>The record of one flight.</summary>
public sealed class Mission
{
    /// <summary>The launch, as the launch site numbers it.</summary>
    public Guid LaunchId { get; set; }

    public Guid? BoosterId { get; set; }
    public Guid? PayloadId { get; set; }
    public DateTimeOffset? LaunchedAt { get; set; }
    public MissionOutcome Outcome { get; set; }
    public BoosterOutcome Booster { get; set; }

    /// <summary>The orbit the payload was left in, when it was.</summary>
    public int? OrbitKilometers { get; set; }

    /// <summary>When the archive knew all there is to know, and said so.</summary>
    public DateTimeOffset? ClosedAt { get; set; }

    /// <summary>Nothing more can happen to it: the rocket is lost, or the payload is out and the booster is down, one way or the other.</summary>
    public bool IsOver => Outcome == MissionOutcome.Lost || ( Outcome == MissionOutcome.Deployed && Booster != BoosterOutcome.Unknown );
}

/// <summary>The archive's database. LaunchPad adds the tables of the outbox and the inbox to its model, as the event hosts use it.</summary>
public sealed class ArchiveContext(DbContextOptions<ArchiveContext> options) : DbContext(options)
{
    public DbSet<Mission> Missions => Set<Mission>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.Entity<Mission>().HasKey(mission => mission.LaunchId);

    /// <summary>The record of a launch. The events of one flight come in any order, so whichever is first makes it.</summary>
    public async ValueTask<Mission> MissionOf(Guid launchId, CancellationToken cancellationToken)
    {
        if (await Missions.FindAsync([launchId], cancellationToken) is { } mission) return mission;
        mission = new() { LaunchId = launchId };
        Missions.Add(mission);
        return mission;
    }
}
