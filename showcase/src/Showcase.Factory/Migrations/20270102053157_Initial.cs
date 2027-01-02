using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Showcase.Factory.Migrations;

/// <inheritdoc />
public partial class _20270102053157_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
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
            name: "Orders",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                SerialNumber = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Engines = table.Column<int>(type: "integer", nullable: false),
                PayloadName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                PayloadKind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                PayloadMassKilograms = table.Column<int>(type: "integer", nullable: true),
                OrderedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                FinishesAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Orders", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Parts",
            columns: table => new
            {
                Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Quantity = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Parts", x => x.Kind);
            });

        migrationBuilder.InsertData(
            table: "Parts",
            columns: new[] { "Kind", "Quantity" },
            values: new object[,]
            {
                { "Engine", 6 },
                { "MethaneTank", 2 },
                { "OxygenTank", 2 }
            });

        migrationBuilder.CreateIndex(
            name: "IX_LaunchPadOutbox_RefusedAt_Sequence",
            table: "LaunchPadOutbox",
            columns: new[] { "RefusedAt", "Sequence" });

        migrationBuilder.CreateIndex(
            name: "IX_Orders_Status_OrderedAt",
            table: "Orders",
            columns: new[] { "Status", "OrderedAt" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "LaunchPadOutbox");

        migrationBuilder.DropTable(
            name: "LaunchPadOutboxLease");

        migrationBuilder.DropTable(
            name: "Orders");

        migrationBuilder.DropTable(
            name: "Parts");
    }
}
