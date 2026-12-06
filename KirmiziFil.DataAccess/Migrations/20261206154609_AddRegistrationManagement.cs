using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KirmiziFil.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddRegistrationManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WorkshopRegistrations_WorkshopId_Email",
                table: "WorkshopRegistrations");

            migrationBuilder.DropIndex(
                name: "IX_EventRegistrations_EventId_Email",
                table: "EventRegistrations");

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                table: "WorkshopRegistrations",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150);

            migrationBuilder.AddColumn<bool>(
                name: "Attended",
                table: "WorkshopRegistrations",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Source",
                table: "WorkshopRegistrations",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Site");

            migrationBuilder.AddColumn<DateTime>(
                name: "StatusChangedAt",
                table: "WorkshopRegistrations",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                table: "EventRegistrations",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150);

            migrationBuilder.AddColumn<bool>(
                name: "Attended",
                table: "EventRegistrations",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Source",
                table: "EventRegistrations",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Site");

            migrationBuilder.AddColumn<DateTime>(
                name: "StatusChangedAt",
                table: "EventRegistrations",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkshopRegistrations_WorkshopId_Email",
                table: "WorkshopRegistrations",
                columns: new[] { "WorkshopId", "Email" },
                unique: true,
                filter: "[Status] <> 'Cancelled' AND [Email] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_EventRegistrations_EventId_Email",
                table: "EventRegistrations",
                columns: new[] { "EventId", "Email" },
                unique: true,
                filter: "[Status] <> 'Cancelled' AND [Email] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WorkshopRegistrations_WorkshopId_Email",
                table: "WorkshopRegistrations");

            migrationBuilder.DropIndex(
                name: "IX_EventRegistrations_EventId_Email",
                table: "EventRegistrations");

            migrationBuilder.DropColumn(
                name: "Attended",
                table: "WorkshopRegistrations");

            migrationBuilder.DropColumn(
                name: "Source",
                table: "WorkshopRegistrations");

            migrationBuilder.DropColumn(
                name: "StatusChangedAt",
                table: "WorkshopRegistrations");

            migrationBuilder.DropColumn(
                name: "Attended",
                table: "EventRegistrations");

            migrationBuilder.DropColumn(
                name: "Source",
                table: "EventRegistrations");

            migrationBuilder.DropColumn(
                name: "StatusChangedAt",
                table: "EventRegistrations");

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                table: "WorkshopRegistrations",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                table: "EventRegistrations",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkshopRegistrations_WorkshopId_Email",
                table: "WorkshopRegistrations",
                columns: new[] { "WorkshopId", "Email" },
                unique: true,
                filter: "[Status] <> 'Cancelled'");

            migrationBuilder.CreateIndex(
                name: "IX_EventRegistrations_EventId_Email",
                table: "EventRegistrations",
                columns: new[] { "EventId", "Email" },
                unique: true,
                filter: "[Status] <> 'Cancelled'");
        }
    }
}
