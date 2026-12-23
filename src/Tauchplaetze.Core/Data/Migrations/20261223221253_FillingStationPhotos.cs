using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tauchplaetze.Core.Data.Migrations
{
    /// <inheritdoc />
    public partial class FillingStationPhotos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "FillingStationId",
                table: "MediaItems",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "HeroMediaId",
                table: "FillingStations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_MediaItems_FillingStationId_SortOrder",
                table: "MediaItems",
                columns: new[] { "FillingStationId", "SortOrder" });

            migrationBuilder.AddForeignKey(
                name: "FK_MediaItems_FillingStations_FillingStationId",
                table: "MediaItems",
                column: "FillingStationId",
                principalTable: "FillingStations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MediaItems_FillingStations_FillingStationId",
                table: "MediaItems");

            migrationBuilder.DropIndex(
                name: "IX_MediaItems_FillingStationId_SortOrder",
                table: "MediaItems");

            migrationBuilder.DropColumn(
                name: "FillingStationId",
                table: "MediaItems");

            migrationBuilder.DropColumn(
                name: "HeroMediaId",
                table: "FillingStations");
        }
    }
}
