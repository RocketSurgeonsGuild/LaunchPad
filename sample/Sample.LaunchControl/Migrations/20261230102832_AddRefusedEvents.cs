using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sample.LaunchControl.Migrations;

/// <inheritdoc />
public partial class _20261230102832_AddRefusedEvents : Migration
{
    private static readonly string[] _refusedAndSequence = ["RefusedAt", "Sequence"];

    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "Attempts",
            table: "LaunchPadOutbox",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<DateTime>(
            name: "ReportedAt",
            table: "LaunchPadOutbox",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_LaunchPadOutbox_RefusedAt_Sequence",
            table: "LaunchPadOutbox",
            columns: _refusedAndSequence);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_LaunchPadOutbox_RefusedAt_Sequence",
            table: "LaunchPadOutbox");

        migrationBuilder.DropColumn(
            name: "Attempts",
            table: "LaunchPadOutbox");

        migrationBuilder.DropColumn(
            name: "ReportedAt",
            table: "LaunchPadOutbox");
    }
}
