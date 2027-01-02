using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Showcase.ControlRoom.Migrations;

/// <inheritdoc />
public partial class _20270102054505_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Flights",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Mission = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Pad = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                PlannedFor = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                PlanRevision = table.Column<int>(type: "integer", nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                ToldStatus = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                BoosterId = table.Column<Guid>(type: "uuid", nullable: true),
                BoosterSerialNumber = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                PayloadId = table.Column<Guid>(type: "uuid", nullable: true),
                PayloadName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                OnHold = table.Column<bool>(type: "boolean", nullable: false),
                AbortReason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                LaunchedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                PayloadDeployedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                BoosterLandedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                BoosterLostAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                LostAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Flights", x => x.Id);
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
            name: "Log",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                LaunchId = table.Column<Guid>(type: "uuid", nullable: true),
                Message = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                At = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Log", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Flights_Status",
            table: "Flights",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_LaunchPadInbox_HandledAt",
            table: "LaunchPadInbox",
            column: "HandledAt");

        migrationBuilder.CreateIndex(
            name: "IX_LaunchPadOutbox_RefusedAt_Sequence",
            table: "LaunchPadOutbox",
            columns: new[] { "RefusedAt", "Sequence" });

        migrationBuilder.CreateIndex(
            name: "IX_Log_At",
            table: "Log",
            column: "At");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Flights");

        migrationBuilder.DropTable(
            name: "LaunchPadInbox");

        migrationBuilder.DropTable(
            name: "LaunchPadOutbox");

        migrationBuilder.DropTable(
            name: "LaunchPadOutboxLease");

        migrationBuilder.DropTable(
            name: "Log");
    }
}
