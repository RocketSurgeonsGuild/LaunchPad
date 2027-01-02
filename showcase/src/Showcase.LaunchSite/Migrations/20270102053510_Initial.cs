using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Showcase.LaunchSite.Migrations;

/// <inheritdoc />
public partial class _20270102053510_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Boosters",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                SerialNumber = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Engines = table.Column<int>(type: "integer", nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Flights = table.Column<int>(type: "integer", nullable: false),
                ArrivedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Boosters", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Launches",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Mission = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Pad = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                PlannedFor = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                BoosterId = table.Column<Guid>(type: "uuid", nullable: true),
                PayloadId = table.Column<Guid>(type: "uuid", nullable: true),
                Revision = table.Column<int>(type: "integer", nullable: false),
                CancelReason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Launches", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "LaunchPadInbox",
            columns: table => new
            {
                Key = table.Column<byte[]>(type: "bytea", maxLength: 32, nullable: false),
                Subscription = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                EventName = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                Source = table.Column<string>(type: "text", nullable: true),
                EventId = table.Column<string>(type: "text", nullable: false),
                HandledAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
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
                Time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                TraceParent = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                TraceState = table.Column<string>(type: "text", nullable: true),
                Content = table.Column<byte[]>(type: "bytea", nullable: false),
                Attempts = table.Column<int>(type: "integer", nullable: false),
                ReportedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                RefusedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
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
                ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LaunchPadOutboxLease", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Payloads",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                MassKilograms = table.Column<int>(type: "integer", nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                ArrivedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Payloads", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Boosters_Status",
            table: "Boosters",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_Launches_Status_PlannedFor",
            table: "Launches",
            columns: new[] { "Status", "PlannedFor" });

        migrationBuilder.CreateIndex(
            name: "IX_LaunchPadInbox_HandledAt",
            table: "LaunchPadInbox",
            column: "HandledAt");

        migrationBuilder.CreateIndex(
            name: "IX_LaunchPadOutbox_RefusedAt_Sequence",
            table: "LaunchPadOutbox",
            columns: new[] { "RefusedAt", "Sequence" });

        migrationBuilder.CreateIndex(
            name: "IX_Payloads_Status",
            table: "Payloads",
            column: "Status");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Boosters");

        migrationBuilder.DropTable(
            name: "Launches");

        migrationBuilder.DropTable(
            name: "LaunchPadInbox");

        migrationBuilder.DropTable(
            name: "LaunchPadOutbox");

        migrationBuilder.DropTable(
            name: "LaunchPadOutboxLease");

        migrationBuilder.DropTable(
            name: "Payloads");
    }
}
