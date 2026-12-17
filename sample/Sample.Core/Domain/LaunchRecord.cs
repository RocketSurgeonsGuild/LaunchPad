using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sample.Core.Models;

namespace Sample.Core.Domain;

public class LaunchRecord : IVersioned // : ILaunchRecord
{
    public LaunchRecordId Id { get; set; }
    [StringLength(1000)] public string? Partner { get; set; }
    [StringLength(1000)] public string? Payload { get; set; }
    public long PayloadWeightKg { get; set; }
    public DateTimeOffset? ActualLaunchDate { get; set; }
    public DateTimeOffset ScheduledLaunchDate { get; set; }

    public RocketId RocketId { get; set; }
    public ReadyRocket Rocket { get; set; } = null!;

    /// <inheritdoc />
    public Guid Version { get; set; }

    private class EntityConfiguration : IEntityTypeConfiguration<LaunchRecord>
    {
        public void Configure(EntityTypeBuilder<LaunchRecord> builder)
        {
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Version).IsConcurrencyToken();
        }
    }
}

public interface ILaunchRecord
{
    LaunchRecordId Id { get; set; }
    string? Partner { get; set; }
    string? Payload { get; set; }
    long PayloadWeightKg { get; set; }
    DateTimeOffset? ActualLaunchDate { get; set; }
    DateTimeOffset ScheduledLaunchDate { get; set; }
}
