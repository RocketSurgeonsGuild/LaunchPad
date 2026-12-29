using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Sample.Tracking.Migrations;

/// <inheritdoc />
public partial class _20261229125917_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "LaunchPadInbox",
            columns: table => new
            {
                Key = table.Column<byte[]>(type: "bytea", maxLength: 32, nullable: false),
                Subscription = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                EventName = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                Source = table.Column<string>(type: "text", nullable: true),
                EventId = table.Column<string>(type: "text", nullable: false),
                HandledAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LaunchPadInbox", x => x.Key);
            });

        migrationBuilder.CreateTable(
            name: "LaunchPadOutbox",
            columns: table => new
            {
                Sequence = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                EventId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                EventHost = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                EventName = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                Time = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                TraceParent = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                TraceState = table.Column<string>(type: "text", nullable: true),
                Content = table.Column<byte[]>(type: "bytea", nullable: false),
                RefusedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                RefusedReason = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LaunchPadOutbox", x => x.Sequence);
            });

        migrationBuilder.CreateTable(
            name: "LaunchPadOutboxLease",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false),
                Holder = table.Column<Guid>(type: "uuid", nullable: false),
                ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LaunchPadOutboxLease", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Tracks",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                LaunchId = table.Column<Guid>(type: "uuid", nullable: false),
                Rocket = table.Column<string>(type: "text", nullable: false),
                Station = table.Column<string>(type: "text", nullable: false),
                TrackedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Tracks", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_LaunchPadInbox_HandledAt",
            table: "LaunchPadInbox",
            column: "HandledAt");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "LaunchPadInbox");

        migrationBuilder.DropTable(
            name: "LaunchPadOutbox");

        migrationBuilder.DropTable(
            name: "LaunchPadOutboxLease");

        migrationBuilder.DropTable(
            name: "Tracks");
    }
}
