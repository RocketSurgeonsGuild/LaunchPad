using Microsoft.EntityFrameworkCore;

namespace Showcase.Factory.Domain;

/// <summary>
///     The data of the factory. Nothing here says that it has an outbox too: the registration of <see cref="FactoryEvents" /> adds it.
/// </summary>
public class FactoryContext(DbContextOptions<FactoryContext> options) : DbContext(options)
{
    public DbSet<PartStock> Parts => Set<PartStock>();

    public DbSet<BuildOrder> Orders => Set<BuildOrder>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PartStock>(
            part =>
            {
                part.HasKey(x => x.Kind);
                part.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20);
                // The warehouse a new factory starts with: enough for two boosters.
                part.HasData(
                    new PartStock { Kind = PartKind.Engine, Quantity = 6 },
                    new PartStock { Kind = PartKind.OxygenTank, Quantity = 2 },
                    new PartStock { Kind = PartKind.MethaneTank, Quantity = 2 }
                );
            }
        );
        modelBuilder.Entity<BuildOrder>(
            order =>
            {
                order.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20);
                order.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
                order.Property(x => x.PayloadKind).HasConversion<string>().HasMaxLength(20);
                order.Property(x => x.SerialNumber).HasMaxLength(40);
                order.Property(x => x.PayloadName).HasMaxLength(100);
                order.HasIndex(x => new { x.Status, x.OrderedAt });
            }
        );
    }
}

/// <summary>How many of one part the warehouse has.</summary>
public class PartStock
{
    public PartKind Kind { get; init; }

    public int Quantity { get; set; }
}

/// <summary>The parts a booster is built from.</summary>
public enum PartKind
{
    Engine,
    OxygenTank,
    MethaneTank,
}

/// <summary>An order for a booster or a payload, from the moment it is placed until it has left for the launch site.</summary>
public class BuildOrder
{
    public Guid Id { get; init; }

    public OrderKind Kind { get; init; }

    public OrderStatus Status { get; set; }

    /// <summary>What is written on the hull of a booster, or the name of a payload.</summary>
    public required string SerialNumber { get; init; }

    /// <summary>A booster's engines.</summary>
    public int Engines { get; init; }

    public string? PayloadName { get; init; }

    public Showcase.Events.PayloadKind? PayloadKind { get; init; }

    public int? PayloadMassKilograms { get; init; }

    public DateTimeOffset OrderedAt { get; init; }

    public DateTimeOffset? StartedAt { get; set; }

    /// <summary>When the line is done with it, known once it has started.</summary>
    public DateTimeOffset? FinishesAt { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }
}

public enum OrderKind
{
    Booster,
    Payload,
}

public enum OrderStatus
{
    /// <summary>Waits for its turn, or for parts.</summary>
    Queued,

    /// <summary>On the line.</summary>
    Building,

    /// <summary>Finished, and on its way to the launch site.</summary>
    Completed,
}
