using Microsoft.EntityFrameworkCore;

namespace Sample.LaunchControl;

/// <summary>
///     The data of launch control. Nothing here says that it has an outbox too: the registration of <see cref="LaunchEvents" /> adds it.
/// </summary>
public class LaunchContext(DbContextOptions<LaunchContext> options) : DbContext(options)
{
    public DbSet<Launch> Launches => Set<Launch>();
}

public class Launch
{
    public Guid Id { get; init; }

    public required string Rocket { get; init; }

    public required string Pad { get; init; }

    public required DateTimeOffset LaunchedAt { get; init; }
}
