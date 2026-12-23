using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tauchplaetze.Core.Data.Migrations
{
    /// <remarks>
    /// «Hidden» teilt sich auf: Mit <c>SusvId</c> war es ein neuer Eintrag des SUSV vor der Bestätigung, also ein Entwurf. Ohne war es ein verworfener Eintrag aus dem Seed, also archiviert.
    /// Der Weg zurück kennt nur «Hidden» und verliert diesen Unterschied.
    /// </remarks>
    public partial class FillingStationRevisions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsMachineTranslated",
                table: "FillingStationTranslations",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PriceEn",
                table: "FillingStationGases",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PriceFr",
                table: "FillingStationGases",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PriceIt",
                table: "FillingStationGases",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "FillingStationRevisions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FillingStationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Origin = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ConfirmsCheck = table.Column<bool>(type: "bit", nullable: false),
                    Number = table.Column<int>(type: "int", nullable: false),
                    BaseNumber = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SnapshotPath = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    SnapshotHash = table.Column<string>(type: "nchar(64)", fixedLength: true, maxLength: 64, nullable: false),
                    SnapshotVersion = table.Column<int>(type: "int", nullable: false),
                    Comment = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    AuthorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ReviewerId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ReviewedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ReviewComment = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RedactedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RedactedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FillingStationRevisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FillingStationRevisions_FillingStations_FillingStationId",
                        column: x => x.FillingStationId,
                        principalTable: "FillingStations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FillingStationRevisions_AuthorId_Status",
                table: "FillingStationRevisions",
                columns: new[] { "AuthorId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_FillingStationRevisions_FillingStationId_Number",
                table: "FillingStationRevisions",
                columns: new[] { "FillingStationId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FillingStationRevisions_FillingStationId_Status",
                table: "FillingStationRevisions",
                columns: new[] { "FillingStationId", "Status" });

            migrationBuilder.Sql("UPDATE FillingStations SET Status = CASE WHEN SusvId IS NULL THEN 'Archived' ELSE 'Draft' END WHERE Status = 'Hidden'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE FillingStations SET Status = 'Hidden' WHERE Status IN ('Archived', 'Draft')");

            migrationBuilder.DropTable(
                name: "FillingStationRevisions");

            migrationBuilder.DropColumn(
                name: "IsMachineTranslated",
                table: "FillingStationTranslations");

            migrationBuilder.DropColumn(
                name: "PriceEn",
                table: "FillingStationGases");

            migrationBuilder.DropColumn(
                name: "PriceFr",
                table: "FillingStationGases");

            migrationBuilder.DropColumn(
                name: "PriceIt",
                table: "FillingStationGases");
        }
    }
}
