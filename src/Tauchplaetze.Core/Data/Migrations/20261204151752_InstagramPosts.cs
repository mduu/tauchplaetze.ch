using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tauchplaetze.Core.Data.Migrations
{
    /// <summary>
    /// Instagram (Story 009). Bestehende Fotos dürfen nur in die Kanäle, wenn sie eigene Fotos der Admins sind:
    /// Name beim Foto gleich Anzeigename, keine Quelle. Fotos anderer brauchen deren Zustimmung.
    /// </summary>
    public partial class InstagramPosts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ChannelsAllowed",
                table: "MediaItems",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("""
                UPDATE m SET ChannelsAllowed = 1
                FROM MediaItems m
                JOIN AspNetUsers u ON u.Id = m.UploadedBy
                WHERE m.SourceUrl IS NULL
                  AND m.Photographer = u.DisplayName
                  AND EXISTS (SELECT 1 FROM AspNetUserRoles ur JOIN AspNetRoles r ON r.Id = ur.RoleId WHERE ur.UserId = u.Id AND r.Name = 'Admin')
                """);


            migrationBuilder.CreateTable(
                name: "SocialPosts",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Kind = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    DiveSiteSlugs = table.Column<string>(type: "varchar(400)", unicode: false, maxLength: 400, nullable: false),
                    MediaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ExternalId = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: true),
                    PostedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SocialPosts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SocialTokens",
                columns: table => new
                {
                    Channel = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    ProtectedToken = table.Column<string>(type: "varchar(2000)", unicode: false, maxLength: 2000, nullable: false),
                    RefreshedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SocialTokens", x => x.Channel);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SocialPosts_Date_Kind",
                table: "SocialPosts",
                columns: new[] { "Date", "Kind" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SocialPosts");

            migrationBuilder.DropTable(
                name: "SocialTokens");

            migrationBuilder.DropColumn(
                name: "ChannelsAllowed",
                table: "MediaItems");
        }
    }
}
