using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sample.Migrations;

/// <inheritdoc />
public partial class _Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Bookings",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false),
                Seats = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Bookings", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Launches",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Pad = table.Column<string>(type: "nvarchar(max)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Launches", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "LaunchPadInbox",
            columns: table => new
            {
                Key = table.Column<byte[]>(type: "varbinary(32)", maxLength: 32, nullable: false),
                Subscription = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                EventName = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                Source = table.Column<string>(type: "nvarchar(max)", nullable: true),
                EventId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                HandledAt = table.Column<DateTime>(type: "datetime2", nullable: false)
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
                    .Annotation("SqlServer:Identity", "1, 1"),
                EventId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                EventHost = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                EventName = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                Time = table.Column<DateTime>(type: "datetime2", nullable: false),
                TraceParent = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                TraceState = table.Column<string>(type: "nvarchar(max)", nullable: true),
                Content = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                Attempts = table.Column<int>(type: "int", nullable: false),
                ReportedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                RefusedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                RefusedReason = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LaunchPadOutbox", x => x.Sequence);
            });

        migrationBuilder.CreateTable(
            name: "LaunchPadOutboxLease",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false),
                Holder = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LaunchPadOutboxLease", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Received",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                EventId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Json = table.Column<string>(type: "nvarchar(max)", nullable: false),
                TraceParent = table.Column<string>(type: "nvarchar(max)", nullable: true),
                TraceState = table.Column<string>(type: "nvarchar(max)", nullable: true),
                Process = table.Column<int>(type: "int", nullable: false),
                Send = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Received", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_LaunchPadInbox_HandledAt",
            table: "LaunchPadInbox",
            column: "HandledAt");

        migrationBuilder.CreateIndex(
            name: "IX_LaunchPadOutbox_RefusedAt_Sequence",
            table: "LaunchPadOutbox",
            columns: new[] { "RefusedAt", "Sequence" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Bookings");

        migrationBuilder.DropTable(
            name: "Launches");

        migrationBuilder.DropTable(
            name: "LaunchPadInbox");

        migrationBuilder.DropTable(
            name: "LaunchPadOutbox");

        migrationBuilder.DropTable(
            name: "LaunchPadOutboxLease");

        migrationBuilder.DropTable(
            name: "Received");
    }
}
