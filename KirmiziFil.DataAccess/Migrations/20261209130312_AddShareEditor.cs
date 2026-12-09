using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KirmiziFil.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddShareEditor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ImageColor",
                table: "ShareDrafts",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ImageFocusX",
                table: "ShareDrafts",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ImageFocusY",
                table: "ShareDrafts",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ImageZoom",
                table: "ShareDrafts",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PostSplit",
                table: "ShareDrafts",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "StorySplit",
                table: "ShareDrafts",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TextAlign",
                table: "ShareDrafts",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TitleScale",
                table: "ShareDrafts",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ImageColor",
                table: "ShareDrafts");

            migrationBuilder.DropColumn(
                name: "ImageFocusX",
                table: "ShareDrafts");

            migrationBuilder.DropColumn(
                name: "ImageFocusY",
                table: "ShareDrafts");

            migrationBuilder.DropColumn(
                name: "ImageZoom",
                table: "ShareDrafts");

            migrationBuilder.DropColumn(
                name: "PostSplit",
                table: "ShareDrafts");

            migrationBuilder.DropColumn(
                name: "StorySplit",
                table: "ShareDrafts");

            migrationBuilder.DropColumn(
                name: "TextAlign",
                table: "ShareDrafts");

            migrationBuilder.DropColumn(
                name: "TitleScale",
                table: "ShareDrafts");
        }
    }
}
