using System;
using Microsoft.EntityFrameworkCore.Migrations;
using NetTopologySuite.Geometries;

#nullable disable

namespace Tauchplaetze.Core.Data.Migrations
{
    /// <inheritdoc />
    public partial class FillingStations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FillingStations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Slug = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Operator = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    HasOutdoorFilling = table.Column<bool>(type: "bit", nullable: false),
                    Access = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MembershipUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Location = table.Column<Point>(type: "geography", nullable: false),
                    PostalCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    Locality = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Canton = table.Column<string>(type: "nchar(2)", fixedLength: true, maxLength: 2, nullable: true),
                    WebsiteUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PriceListUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    SusvId = table.Column<int>(type: "int", nullable: true),
                    OsmId = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    SusvName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    SusvLocality = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SusvWebsiteUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SusvAccess = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    SusvLocation = table.Column<Point>(type: "geography", nullable: true),
                    SusvPostalCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    SusvPhone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    SusvOperator = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    SusvNitrox = table.Column<bool>(type: "bit", nullable: true),
                    SusvOutdoorFilling = table.Column<bool>(type: "bit", nullable: true),
                    SusvSyncedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    SusvMissedRuns = table.Column<byte>(type: "tinyint", nullable: false),
                    SusvRemovedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    SusvAttributionRemoved = table.Column<bool>(type: "bit", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IsInitialStock = table.Column<bool>(type: "bit", nullable: false),
                    FirstPublishedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CheckedAt = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FillingStations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FillingStationGases",
                columns: table => new
                {
                    StationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Gas = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Price = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FillingStationGases", x => new { x.StationId, x.Gas });
                    table.ForeignKey(
                        name: "FK_FillingStationGases_FillingStations_StationId",
                        column: x => x.StationId,
                        principalTable: "FillingStations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FillingStationTranslations",
                columns: table => new
                {
                    StationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Culture = table.Column<string>(type: "nchar(2)", fixedLength: true, maxLength: 2, nullable: false),
                    SusvDescription = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    SusvDetailUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FillingHours = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    ShopHours = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    AccessDetails = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    Requirements = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    Instructions = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    Directions = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FillingStationTranslations", x => new { x.StationId, x.Culture });
                    table.ForeignKey(
                        name: "FK_FillingStationTranslations_FillingStations_StationId",
                        column: x => x.StationId,
                        principalTable: "FillingStations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FillingStations_Slug",
                table: "FillingStations",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FillingStations_SusvId",
                table: "FillingStations",
                column: "SusvId",
                unique: true,
                filter: "[SusvId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FillingStationGases");

            migrationBuilder.DropTable(
                name: "FillingStationTranslations");

            migrationBuilder.DropTable(
                name: "FillingStations");
        }
    }
}
