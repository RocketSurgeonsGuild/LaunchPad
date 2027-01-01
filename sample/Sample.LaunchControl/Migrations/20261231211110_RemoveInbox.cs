using Microsoft.EntityFrameworkCore.Migrations;

namespace Sample.LaunchControl.Migrations;

/// <inheritdoc />
public partial class _20261231211110_RemoveInbox : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "LaunchPadInbox");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "LaunchPadInbox",
            columns: table => new
            {
                Key = table.Column<byte[]>(type: "bytea", maxLength: 32, nullable: false),
                EventId = table.Column<string>(type: "text", nullable: false),
                EventName = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                HandledAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                Source = table.Column<string>(type: "text", nullable: true),
                Subscription = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LaunchPadInbox", x => x.Key);
            });

        migrationBuilder.CreateIndex(
            name: "IX_LaunchPadInbox_HandledAt",
            table: "LaunchPadInbox",
            column: "HandledAt");
    }
}
