using Microsoft.EntityFrameworkCore;

namespace Sample.Tracking;

/// <summary>
///     The data of the ground stations. Nothing here says that it has an inbox too: the registration of <see cref="LaunchReceipts" /> adds it.
/// </summary>
public class TrackingContext(DbContextOptions<TrackingContext> options) : DbContext(options)
{
    public DbSet<Track> Tracks => Set<Track>();
}

/// <summary>
///     A rocket a ground station follows. Nothing keeps a launch from having two of them, except that the inbox handles its event once.
/// </summary>
public class Track
{
    public Guid Id { get; init; }

    public required Guid LaunchId { get; init; }

    public required string Rocket { get; init; }

    public required string Station { get; init; }

    public required DateTimeOffset TrackedAt { get; init; }
}
