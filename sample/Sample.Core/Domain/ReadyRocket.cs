using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sample.Core.Models;

namespace Sample.Core.Domain;

/// <summary>
///     A rocket in inventory
/// </summary>
// An entity: [StringLength] describes its columns to Entity Framework, and is no rule of LaunchPad's validation.
[Rocket.Surgery.LaunchPad.Validation.Rules.SkipValidation]
public class ReadyRocket // : IReadyRocket
{
    public RocketId Id { get; set; }
    [StringLength(30)] public string SerialNumber { get; set; } = null!;
    public RocketType Type { get; set; }

    [Rocket.Surgery.LaunchPad.Validation.Rules.ValidateNested]
    public IEnumerable<LaunchRecord> LaunchRecords { get; set; } = null!;

    private class EntityConfiguration : IEntityTypeConfiguration<ReadyRocket>
    {
        public void Configure(EntityTypeBuilder<ReadyRocket> builder)
        {
            builder.HasKey(x => x.Id);
            builder.ToTable("Rockets");
        }
    }
}

public interface IReadyRocket
{
    RocketId Id { get; set; }
    string SerialNumber { get; set; }
    RocketType Type { get; set; }
}
