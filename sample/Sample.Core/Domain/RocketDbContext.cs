using Microsoft.EntityFrameworkCore;
using Rocket.Surgery.LaunchPad.EntityFramework;

namespace Sample.Core.Domain;

/// <summary>
///     The samples' database. Its strong IDs (RocketId, LaunchRecordId) are domain primitives: the Entity Framework joint of LaunchPad.Primitives
///     stores them as their Guid and gives a key a new ID when its entity is added.
/// </summary>
/// <remarks>
///     Every save gives each <see cref="IVersioned" /> entity it adds or changes a new version, the entity tag of its models.
/// </remarks>
public class RocketDbContext(DbContextOptions<RocketDbContext>? options = null) : LpContext<RocketDbContext>(options ?? new DbContextOptions<RocketDbContext>())
{
    public DbSet<ReadyRocket> Rockets { get; set; } = null!;
    public DbSet<LaunchRecord> LaunchRecords { get; set; } = null!;

    /// <inheritdoc />
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        NewVersions();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    /// <inheritdoc />
    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        NewVersions();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void NewVersions()
    {
        ChangeTracker.DetectChanges();
        foreach (var entry in ChangeTracker.Entries<IVersioned>())
        {
            if (entry.State is EntityState.Added or EntityState.Modified) entry.Entity.Version = Guid.NewGuid();
        }
    }
}
