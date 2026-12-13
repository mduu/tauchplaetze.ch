using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tauchplaetze.Core.Data.Migrations
{
    /// <inheritdoc />
    public partial class WaterBodyProfile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Bottom",
                table: "WaterBodies",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Facts",
                table: "WaterBodies",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "KnownForDe",
                table: "WaterBodies",
                type: "nvarchar(600)",
                maxLength: 600,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "KnownForEn",
                table: "WaterBodies",
                type: "nvarchar(600)",
                maxLength: 600,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "KnownForFr",
                table: "WaterBodies",
                type: "nvarchar(600)",
                maxLength: 600,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "KnownForIt",
                table: "WaterBodies",
                type: "nvarchar(600)",
                maxLength: 600,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Bottom",
                table: "WaterBodies");

            migrationBuilder.DropColumn(
                name: "Facts",
                table: "WaterBodies");

            migrationBuilder.DropColumn(
                name: "KnownForDe",
                table: "WaterBodies");

            migrationBuilder.DropColumn(
                name: "KnownForEn",
                table: "WaterBodies");

            migrationBuilder.DropColumn(
                name: "KnownForFr",
                table: "WaterBodies");

            migrationBuilder.DropColumn(
                name: "KnownForIt",
                table: "WaterBodies");
        }
    }
}
