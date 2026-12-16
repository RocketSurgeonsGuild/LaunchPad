using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sample.Core.Models;

namespace Sample.Core.Domain;

/// <summary>
///     A rocket in inventory
/// </summary>
public class ReadyRocket : IVersioned // : IReadyRocket
{
    public RocketId Id { get; set; }
    [StringLength(30)] public string SerialNumber { get; set; } = null!;
    public RocketType Type { get; set; }

    public IEnumerable<LaunchRecord> LaunchRecords { get; set; } = null!;

    /// <inheritdoc />
    public Guid Version { get; set; }

    private class EntityConfiguration : IEntityTypeConfiguration<ReadyRocket>
    {
        public void Configure(EntityTypeBuilder<ReadyRocket> builder)
        {
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Version).IsConcurrencyToken();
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
