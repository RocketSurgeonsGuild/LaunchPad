using Events.EntityFramework.Tests.Sender;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

using Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework;
using Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework;

namespace Events.EntityFramework.Tests;

/// <summary>
///     An application's migrations name the types behind the tables, and one of them, <c>OutboxLease</c>, moved to another namespace since
///     the first applications made theirs. The tables are the same ones, so its new name is nothing to migrate.
/// </summary>
public class EarlierMigrationTests
{
    [Test]
    public async Task Should_Not_Change_The_Tables_Of_An_Earlier_Migration()
    {
        await using var context = new EarlierContext(new DbContextOptionsBuilder<EarlierContext>().UseDatabase(DatabaseKind.PostgreSql, "Host=nowhere").Options);

        await context.Database.HasPendingModelChanges().Should().BeFalse();
    }

    // Otherwise the test above would pass whatever the model says.
    [Test]
    public async Task Should_See_A_Change_To_The_Tables()
    {
        await using var context = new EarlierContext(new DbContextOptionsBuilder<EarlierContext>().UseDatabase(DatabaseKind.PostgreSql, "Host=nowhere").ReplaceService<IModelCustomizer, OtherTable>().Options);

        await context.Database.HasPendingModelChanges().Should().BeTrue();
    }

    private sealed class EarlierContext(DbContextOptions<EarlierContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.AddLaunchPadEvents().AddLaunchPadInbox();
    }

    private sealed class OtherTable(ModelCustomizerDependencies dependencies) : RelationalModelCustomizer(dependencies)
    {
        public override void Customize(ModelBuilder modelBuilder, DbContext context)
        {
            base.Customize(modelBuilder, context);
            modelBuilder.Entity<OutboxLease>().ToTable("Other");
        }
    }

    // What dotnet ef migrations add wrote for PostgreSQL, with the names the packages had before.
    [DbContext(typeof(EarlierContext))]
    private sealed class EarlierContextModelSnapshot : ModelSnapshot
    {
        protected override void BuildModel(ModelBuilder modelBuilder)
        {
            modelBuilder.HasAnnotation("ProductVersion", "11.0.1").HasAnnotation("Relational:MaxIdentifierLength", 63);
            NpgsqlModelBuilderExtensions.UseIdentityByDefaultColumns(modelBuilder);

            modelBuilder.Entity("Rocket.Surgery.LaunchPad.EntityFramework.Events.OutboxLease", b =>
                {
                    b.Property<int>("Id")
                        .HasColumnType("integer");

                    b.Property<DateTime>("ExpiresAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid>("Holder")
                        .HasColumnType("uuid");

                    b.HasKey("Id");

                    b.ToTable("LaunchPadOutboxLease");
                });

            modelBuilder.Entity("Rocket.Surgery.LaunchPad.Events.InboxMessage", b =>
                {
                    b.Property<byte[]>("Key")
                        .HasMaxLength(32)
                        .HasColumnType("bytea");

                    b.Property<string>("EventId")
                        .IsRequired()
                        .HasColumnType("text");

                    b.Property<string>("EventName")
                        .IsRequired()
                        .HasMaxLength(512)
                        .HasColumnType("character varying(512)");

                    b.Property<DateTime>("HandledAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("Source")
                        .HasColumnType("text");

                    b.Property<string>("Subscription")
                        .IsRequired()
                        .HasMaxLength(512)
                        .HasColumnType("character varying(512)");

                    b.HasKey("Key");

                    b.HasIndex("HandledAt");

                    b.ToTable("LaunchPadInbox");
                });

            modelBuilder.Entity("Rocket.Surgery.LaunchPad.Events.OutboxMessage", b =>
                {
                    var sequence = b.Property<long>("Sequence")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("bigint");

                    NpgsqlPropertyBuilderExtensions.UseIdentityByDefaultColumn(sequence);

                    b.Property<int>("Attempts")
                        .HasColumnType("integer");

                    b.Property<byte[]>("Content")
                        .IsRequired()
                        .HasColumnType("bytea");

                    b.Property<string>("EventHost")
                        .IsRequired()
                        .HasMaxLength(512)
                        .HasColumnType("character varying(512)");

                    b.Property<string>("EventId")
                        .IsRequired()
                        .HasMaxLength(64)
                        .HasColumnType("character varying(64)");

                    b.Property<string>("EventName")
                        .IsRequired()
                        .HasMaxLength(512)
                        .HasColumnType("character varying(512)");

                    b.Property<DateTime?>("RefusedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("RefusedReason")
                        .HasColumnType("text");

                    b.Property<DateTime?>("ReportedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<DateTime>("Time")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("TraceParent")
                        .HasMaxLength(128)
                        .HasColumnType("character varying(128)");

                    b.Property<string>("TraceState")
                        .HasColumnType("text");

                    b.HasKey("Sequence");

                    b.HasIndex("RefusedAt", "Sequence");

                    b.ToTable("LaunchPadOutbox");
                });
        }
    }
}
