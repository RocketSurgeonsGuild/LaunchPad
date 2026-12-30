using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Sample.Migrations;

/// <inheritdoc />
public partial class _Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Animal",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Discriminator = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                Stay_End = table.Column<DateOnly>(type: "date", nullable: false),
                Stay_Start = table.Column<DateOnly>(type: "date", nullable: false),
                Tag = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                Price_Amount = table.Column<decimal>(type: "numeric", nullable: true),
                Price_Currency = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Animal", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "CompositeKey",
            columns: table => new
            {
                Customer = table.Column<Guid>(type: "uuid", nullable: false),
                Email = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CompositeKey", x => new { x.Customer, x.Email });
            });

        migrationBuilder.CreateTable(
            name: "ConvertedKey",
            columns: table => new
            {
                Id = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ConvertedKey", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Lists",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Emails = table.Column<string[]>(type: "character varying(320)[]", nullable: false),
                Gaps = table.Column<string[]>(type: "character varying(320)[]", nullable: false),
                Names = table.Column<string[]>(type: "character varying(100)[]", nullable: true),
                Ratings = table.Column<decimal[]>(type: "numeric(18,2)[]", nullable: false),
                Statuses = table.Column<int[]>(type: "integer[]", nullable: false),
                Short = table.Column<string[]>(type: "character varying(50)[]", nullable: false),
                Converted = table.Column<string>(type: "text", nullable: false),
                Prices = table.Column<string>(type: "jsonb", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Lists", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Master",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Master", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "NeverGenerated",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_NeverGenerated", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "NumberKey",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_NumberKey", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "NumericKey",
            columns: table => new
            {
                Id = table.Column<decimal>(type: "numeric(5,1)", precision: 5, scale: 1, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_NumericKey", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "OwnSettings",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                AttributeLength = table.Column<string>(type: "character varying(77)", maxLength: 77, nullable: false),
                AttributePrecision = table.Column<decimal>(type: "numeric(9,4)", precision: 9, scale: 4, nullable: false),
                AttributeType = table.Column<string>(type: "varchar(500)", nullable: false),
                AttributeUnicode = table.Column<string>(type: "character varying(320)", unicode: false, maxLength: 320, nullable: false),
                Length = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                Precision = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false),
                Type = table.Column<decimal>(type: "numeric(9,4)", nullable: false),
                TypeWithoutSize = table.Column<string>(type: "varchar", maxLength: 320, nullable: false),
                Converted = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_OwnSettings", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "ShortKey",
            columns: table => new
            {
                Id = table.Column<string>(type: "character varying(20)", unicode: false, maxLength: 20, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ShortKey", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Unmapped",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                PrivateSetter_End = table.Column<DateOnly>(type: "date", nullable: false),
                PrivateSetter_Start = table.Column<DateOnly>(type: "date", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Unmapped", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Values",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Email = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false),
                OptionalEmail = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: true),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                OptionalName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                Unconstrained = table.Column<string>(type: "character varying(4096)", maxLength: 4096, nullable: false),
                Pin = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false),
                Country = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                Score = table.Column<int>(type: "integer", nullable: false),
                OptionalScore = table.Column<int>(type: "integer", nullable: true),
                Rating = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                OptionalRating = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                Price = table.Column<decimal>(type: "numeric", nullable: false),
                Distance = table.Column<double>(type: "double precision", nullable: false),
                Ratio = table.Column<float>(type: "real", nullable: false),
                Level = table.Column<byte>(type: "smallint", nullable: false),
                Day = table.Column<DateOnly>(type: "date", nullable: false),
                OptionalDay = table.Column<DateOnly>(type: "date", nullable: true),
                Shift = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                Timestamp = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                OptionalMoment = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                Account = table.Column<Guid>(type: "uuid", nullable: false),
                OptionalAccount = table.Column<Guid>(type: "uuid", nullable: true),
                Transaction = table.Column<long>(type: "bigint", nullable: false),
                Sku = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                Number = table.Column<int>(type: "integer", nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                OptionalStatus = table.Column<int>(type: "integer", nullable: true),
                Role = table.Column<string>(type: "text", nullable: false),
                Size = table.Column<string>(type: "text", nullable: false),
                OptionalSize = table.Column<string>(type: "text", nullable: true),
                Delivery = table.Column<int>(type: "integer", nullable: false),
                Owned_Email = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false),
                Owned_Rating = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                Owned_Skus = table.Column<string[]>(type: "character varying(50)[]", nullable: false),
                Owned_Stay_End = table.Column<DateOnly>(type: "date", nullable: false),
                Owned_Stay_Start = table.Column<DateOnly>(type: "date", nullable: false),
                Address_City = table.Column<string>(type: "text", nullable: true),
                Address_Country = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                Address_Floor = table.Column<int>(type: "integer", nullable: true),
                Address_Street = table.Column<string>(type: "text", nullable: false),
                Cash_Amount = table.Column<decimal>(type: "numeric", nullable: false),
                Cash_Currency = table.Column<string>(type: "text", nullable: false),
                Complex_Email = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false),
                Complex_Rating = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                Complex_Skus = table.Column<string[]>(type: "character varying(50)[]", nullable: false),
                Complex_Stay_End = table.Column<DateOnly>(type: "date", nullable: false),
                Complex_Stay_Start = table.Column<DateOnly>(type: "date", nullable: false),
                Dollars_Amount = table.Column<decimal>(type: "numeric", nullable: false),
                Dollars_Currency = table.Column<string>(type: "text", nullable: false),
                Household_Country = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                Household_Family = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Location_Latitude = table.Column<double>(type: "double precision", nullable: false),
                Location_Longitude = table.Column<double>(type: "double precision", nullable: false),
                OptionalAddress_City = table.Column<string>(type: "text", nullable: true),
                OptionalAddress_Country = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true),
                OptionalAddress_Floor = table.Column<int>(type: "integer", nullable: true),
                OptionalAddress_Street = table.Column<string>(type: "text", nullable: true),
                OptionalDollars_Amount = table.Column<decimal>(type: "numeric", nullable: true),
                OptionalDollars_Currency = table.Column<string>(type: "text", nullable: true),
                OptionalStay_End = table.Column<DateOnly>(type: "date", nullable: true),
                OptionalStay_Start = table.Column<DateOnly>(type: "date", nullable: true),
                Parcel_Delivery = table.Column<int>(type: "integer", nullable: true),
                Parcel_Handler = table.Column<string>(type: "text", nullable: true),
                Parcel_Size = table.Column<string>(type: "text", nullable: false),
                Parcel_Status = table.Column<int>(type: "integer", nullable: false),
                Stay_End = table.Column<DateOnly>(type: "date", nullable: false),
                Stay_Start = table.Column<DateOnly>(type: "date", nullable: false),
                WorkShift_End = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                WorkShift_Start = table.Column<TimeOnly>(type: "time without time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Values", x => x.Id);
                table.UniqueConstraint("AK_Values_Sku", x => x.Sku);
            });

        migrationBuilder.CreateTable(
            name: "Detail",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Detail", x => x.Id);
                table.ForeignKey(
                    name: "FK_Detail_Master_Id",
                    column: x => x.Id,
                    principalTable: "Master",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "References",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ShortId = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                ConvertedId = table.Column<string>(type: "text", nullable: true),
                NumericId = table.Column<decimal>(type: "numeric(5,1)", precision: 5, scale: 1, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_References", x => x.Id);
                table.ForeignKey(
                    name: "FK_References_ConvertedKey_ConvertedId",
                    column: x => x.ConvertedId,
                    principalTable: "ConvertedKey",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_References_NumericKey_NumericId",
                    column: x => x.NumericId,
                    principalTable: "NumericKey",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_References_ShortKey_ShortId",
                    column: x => x.ShortId,
                    principalTable: "ShortKey",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateIndex(
            name: "IX_References_ConvertedId",
            table: "References",
            column: "ConvertedId");

        migrationBuilder.CreateIndex(
            name: "IX_References_NumericId",
            table: "References",
            column: "NumericId");

        migrationBuilder.CreateIndex(
            name: "IX_References_ShortId",
            table: "References",
            column: "ShortId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Animal");

        migrationBuilder.DropTable(
            name: "CompositeKey");

        migrationBuilder.DropTable(
            name: "Detail");

        migrationBuilder.DropTable(
            name: "Lists");

        migrationBuilder.DropTable(
            name: "NeverGenerated");

        migrationBuilder.DropTable(
            name: "NumberKey");

        migrationBuilder.DropTable(
            name: "OwnSettings");

        migrationBuilder.DropTable(
            name: "References");

        migrationBuilder.DropTable(
            name: "Unmapped");

        migrationBuilder.DropTable(
            name: "Values");

        migrationBuilder.DropTable(
            name: "Master");

        migrationBuilder.DropTable(
            name: "ConvertedKey");

        migrationBuilder.DropTable(
            name: "NumericKey");

        migrationBuilder.DropTable(
            name: "ShortKey");
    }
}
