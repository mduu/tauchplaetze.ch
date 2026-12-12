using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tauchplaetze.Core.Data.Migrations
{
    /// <inheritdoc />
    public partial class SusvInstagram : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SocialPosts_Date_Kind",
                table: "SocialPosts");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "FirstConfirmedAt",
                table: "SusvEntries",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.Sql("UPDATE SusvEntries SET FirstConfirmedAt = ReviewedAt WHERE ReviewStatus = 'Confirmed'");

            migrationBuilder.CreateIndex(
                name: "IX_SocialPosts_Date_Kind",
                table: "SocialPosts",
                columns: new[] { "Date", "Kind" },
                unique: true,
                filter: "[Kind] <> 'Susv'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SocialPosts_Date_Kind",
                table: "SocialPosts");

            migrationBuilder.DropColumn(
                name: "FirstConfirmedAt",
                table: "SusvEntries");

            migrationBuilder.CreateIndex(
                name: "IX_SocialPosts_Date_Kind",
                table: "SocialPosts",
                columns: new[] { "Date", "Kind" },
                unique: true);
        }
    }
}
