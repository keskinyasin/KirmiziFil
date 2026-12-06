using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KirmiziFil.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkshopEventReview : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CreatedByUserId",
                table: "Workshops",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReviewNote",
                table: "Workshops",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReviewStatus",
                table: "Workshops",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Draft");

            migrationBuilder.AddColumn<DateTime>(
                name: "SubmittedAt",
                table: "Workshops",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CreatedByUserId",
                table: "Events",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReviewNote",
                table: "Events",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReviewStatus",
                table: "Events",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Draft");

            migrationBuilder.AddColumn<DateTime>(
                name: "SubmittedAt",
                table: "Events",
                type: "datetime2",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "CreatedByUserId", "ReviewNote", "SubmittedAt" },
                values: new object[] { null, null, null });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "CreatedByUserId", "ReviewNote", "SubmittedAt" },
                values: new object[] { null, null, null });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "CreatedByUserId", "ReviewNote", "SubmittedAt" },
                values: new object[] { null, null, null });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "CreatedByUserId", "ReviewNote", "SubmittedAt" },
                values: new object[] { null, null, null });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "CreatedByUserId", "ReviewNote", "SubmittedAt" },
                values: new object[] { null, null, null });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "CreatedByUserId", "ReviewNote", "SubmittedAt" },
                values: new object[] { null, null, null });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 7,
                columns: new[] { "CreatedByUserId", "ReviewNote", "SubmittedAt" },
                values: new object[] { null, null, null });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 8,
                columns: new[] { "CreatedByUserId", "ReviewNote", "SubmittedAt" },
                values: new object[] { null, null, null });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 9,
                columns: new[] { "CreatedByUserId", "ReviewNote", "SubmittedAt" },
                values: new object[] { null, null, null });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 10,
                columns: new[] { "CreatedByUserId", "ReviewNote", "SubmittedAt" },
                values: new object[] { null, null, null });

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "CreatedByUserId", "ReviewNote", "SubmittedAt" },
                values: new object[] { null, null, null });

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "CreatedByUserId", "ReviewNote", "SubmittedAt" },
                values: new object[] { null, null, null });

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "CreatedByUserId", "ReviewNote", "SubmittedAt" },
                values: new object[] { null, null, null });

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "CreatedByUserId", "ReviewNote", "SubmittedAt" },
                values: new object[] { null, null, null });

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "CreatedByUserId", "ReviewNote", "SubmittedAt" },
                values: new object[] { null, null, null });

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "CreatedByUserId", "ReviewNote", "SubmittedAt" },
                values: new object[] { null, null, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                table: "Workshops");

            migrationBuilder.DropColumn(
                name: "ReviewNote",
                table: "Workshops");

            migrationBuilder.DropColumn(
                name: "ReviewStatus",
                table: "Workshops");

            migrationBuilder.DropColumn(
                name: "SubmittedAt",
                table: "Workshops");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "ReviewNote",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "ReviewStatus",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "SubmittedAt",
                table: "Events");
        }
    }
}
