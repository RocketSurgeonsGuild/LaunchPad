using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sample.Core.Models;

namespace Sample.Core.Domain;

public class LaunchRecord // : ILaunchRecord
{
    public LaunchRecordId Id { get; set; }
    [StringLength(1000)] public string? Partner { get; set; }
    [StringLength(1000)] public string? Payload { get; set; }
    public long PayloadWeightKg { get; set; }
    public DateTimeOffset? ActualLaunchDate { get; set; }
    public DateTimeOffset ScheduledLaunchDate { get; set; }

    public RocketId RocketId { get; set; }
    // [StringLength] is a rule of LaunchPad's validation too: the navigation to the other entity is not validated with it.
    [Rocket.Surgery.LaunchPad.Validation.Rules.SkipValidation] public ReadyRocket Rocket { get; set; } = null!;

    private class EntityConfiguration : IEntityTypeConfiguration<LaunchRecord>
    {
        public void Configure(EntityTypeBuilder<LaunchRecord> builder) => builder.HasKey(x => x.Id);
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
