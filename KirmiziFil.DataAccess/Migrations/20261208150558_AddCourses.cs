using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KirmiziFil.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddCourses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Topic",
                table: "WorkshopSessions",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AgeGroup",
                table: "Workshops",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "InstallmentCount",
                table: "Workshops",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Kind",
                table: "Workshops",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Level",
                table: "Workshops",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Prerequisites",
                table: "Workshops",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PricingNote",
                table: "Workshops",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.UpdateData(
                table: "WorkshopSessions",
                keyColumn: "Id",
                keyValue: 1,
                column: "Topic",
                value: null);

            migrationBuilder.UpdateData(
                table: "WorkshopSessions",
                keyColumn: "Id",
                keyValue: 2,
                column: "Topic",
                value: null);

            migrationBuilder.UpdateData(
                table: "WorkshopSessions",
                keyColumn: "Id",
                keyValue: 3,
                column: "Topic",
                value: null);

            migrationBuilder.UpdateData(
                table: "WorkshopSessions",
                keyColumn: "Id",
                keyValue: 4,
                column: "Topic",
                value: null);

            migrationBuilder.UpdateData(
                table: "WorkshopSessions",
                keyColumn: "Id",
                keyValue: 5,
                column: "Topic",
                value: null);

            migrationBuilder.UpdateData(
                table: "WorkshopSessions",
                keyColumn: "Id",
                keyValue: 6,
                column: "Topic",
                value: null);

            migrationBuilder.UpdateData(
                table: "WorkshopSessions",
                keyColumn: "Id",
                keyValue: 7,
                column: "Topic",
                value: null);

            migrationBuilder.UpdateData(
                table: "WorkshopSessions",
                keyColumn: "Id",
                keyValue: 8,
                column: "Topic",
                value: null);

            migrationBuilder.UpdateData(
                table: "WorkshopSessions",
                keyColumn: "Id",
                keyValue: 9,
                column: "Topic",
                value: null);

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "AgeGroup", "InstallmentCount", "Kind", "Level", "Prerequisites", "PricingNote" },
                values: new object[] { null, null, 0, null, null, null });

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "AgeGroup", "InstallmentCount", "Kind", "Level", "Prerequisites", "PricingNote" },
                values: new object[] { null, null, 0, null, null, null });

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "AgeGroup", "InstallmentCount", "Kind", "Level", "Prerequisites", "PricingNote" },
                values: new object[] { null, null, 0, null, null, null });

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "AgeGroup", "InstallmentCount", "Kind", "Level", "Prerequisites", "PricingNote" },
                values: new object[] { null, null, 0, null, null, null });

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "AgeGroup", "InstallmentCount", "Kind", "Level", "Prerequisites", "PricingNote" },
                values: new object[] { null, null, 0, null, null, null });

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "AgeGroup", "InstallmentCount", "Kind", "Level", "Prerequisites", "PricingNote" },
                values: new object[] { null, null, 0, null, null, null });

            migrationBuilder.CreateIndex(
                name: "IX_Workshops_Kind",
                table: "Workshops",
                column: "Kind");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Workshops_Kind",
                table: "Workshops");

            migrationBuilder.DropColumn(
                name: "Topic",
                table: "WorkshopSessions");

            migrationBuilder.DropColumn(
                name: "AgeGroup",
                table: "Workshops");

            migrationBuilder.DropColumn(
                name: "InstallmentCount",
                table: "Workshops");

            migrationBuilder.DropColumn(
                name: "Kind",
                table: "Workshops");

            migrationBuilder.DropColumn(
                name: "Level",
                table: "Workshops");

            migrationBuilder.DropColumn(
                name: "Prerequisites",
                table: "Workshops");

            migrationBuilder.DropColumn(
                name: "PricingNote",
                table: "Workshops");
        }
    }
}
