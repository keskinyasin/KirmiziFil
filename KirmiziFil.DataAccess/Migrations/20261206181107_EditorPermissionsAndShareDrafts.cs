using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KirmiziFil.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class EditorPermissionsAndShareDrafts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Permissions",
                table: "AspNetUsers",
                type: "int",
                nullable: false,
                defaultValue: 63);

            migrationBuilder.CreateTable(
                name: "ShareDrafts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Target = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ItemId = table.Column<int>(type: "int", nullable: false),
                    ImageLabel = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ImageTitle = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ImageDateLine = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ImageLocation = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ImageExtras = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ImageSummary = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    InstagramCaption = table.Column<string>(type: "nvarchar(2200)", maxLength: 2200, nullable: true),
                    FacebookText = table.Column<string>(type: "nvarchar(3000)", maxLength: 3000, nullable: true),
                    XText = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    WhatsAppText = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ReviewNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    UpdatedByUserId = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SubmittedByUserId = table.Column<int>(type: "int", nullable: true),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ApprovedByUserId = table.Column<int>(type: "int", nullable: true),
                    ApprovedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShareDrafts", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ShareDrafts_Status",
                table: "ShareDrafts",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_ShareDrafts_Target_ItemId",
                table: "ShareDrafts",
                columns: new[] { "Target", "ItemId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ShareDrafts");

            migrationBuilder.DropColumn(
                name: "Permissions",
                table: "AspNetUsers");
        }
    }
}
