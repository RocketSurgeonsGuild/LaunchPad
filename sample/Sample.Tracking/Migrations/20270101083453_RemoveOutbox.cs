using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Sample.Tracking.Migrations;

/// <inheritdoc />
public partial class _20270101083453_RemoveOutbox : Migration
{
    private static readonly string[] _refusedAndSequence = ["RefusedAt", "Sequence"];

    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "LaunchPadOutbox");

        migrationBuilder.DropTable(
            name: "LaunchPadOutboxLease");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "LaunchPadOutbox",
            columns: table => new
            {
                Sequence = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Attempts = table.Column<int>(type: "integer", nullable: false),
                Content = table.Column<byte[]>(type: "bytea", nullable: false),
                EventHost = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                EventId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                EventName = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                RefusedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                RefusedReason = table.Column<string>(type: "text", nullable: true),
                ReportedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                Time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                TraceParent = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                TraceState = table.Column<string>(type: "text", nullable: true)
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
                ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                Holder = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LaunchPadOutboxLease", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_LaunchPadOutbox_RefusedAt_Sequence",
            table: "LaunchPadOutbox",
            columns: _refusedAndSequence);
    }
}
