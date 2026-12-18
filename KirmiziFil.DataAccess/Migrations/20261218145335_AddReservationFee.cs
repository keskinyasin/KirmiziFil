using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KirmiziFil.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddReservationFee : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "DepositAmount",
                table: "Workshops",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DepositAmount",
                table: "WorkshopRegistrations",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DepositTermsAcceptedAt",
                table: "WorkshopRegistrations",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PaidAt",
                table: "WorkshopRegistrations",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PaymentDueAt",
                table: "WorkshopRegistrations",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DepositAmount",
                table: "Events",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DepositAmount",
                table: "EventRegistrations",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DepositTermsAcceptedAt",
                table: "EventRegistrations",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PaidAt",
                table: "EventRegistrations",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PaymentDueAt",
                table: "EventRegistrations",
                type: "datetime2",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 1,
                column: "DepositAmount",
                value: null);

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 2,
                column: "DepositAmount",
                value: null);

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 3,
                column: "DepositAmount",
                value: null);

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 4,
                column: "DepositAmount",
                value: null);

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 5,
                column: "DepositAmount",
                value: null);

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 6,
                column: "DepositAmount",
                value: null);

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 7,
                column: "DepositAmount",
                value: null);

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 8,
                column: "DepositAmount",
                value: null);

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 9,
                column: "DepositAmount",
                value: null);

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 10,
                column: "DepositAmount",
                value: null);

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 1,
                column: "DepositAmount",
                value: null);

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 2,
                column: "DepositAmount",
                value: null);

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 3,
                column: "DepositAmount",
                value: null);

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 4,
                column: "DepositAmount",
                value: null);

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 5,
                column: "DepositAmount",
                value: null);

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 6,
                column: "DepositAmount",
                value: null);

            migrationBuilder.CreateIndex(
                name: "IX_WorkshopRegistrations_Status_PaymentDueAt",
                table: "WorkshopRegistrations",
                columns: new[] { "Status", "PaymentDueAt" });

            migrationBuilder.CreateIndex(
                name: "IX_EventRegistrations_Status_PaymentDueAt",
                table: "EventRegistrations",
                columns: new[] { "Status", "PaymentDueAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WorkshopRegistrations_Status_PaymentDueAt",
                table: "WorkshopRegistrations");

            migrationBuilder.DropIndex(
                name: "IX_EventRegistrations_Status_PaymentDueAt",
                table: "EventRegistrations");

            migrationBuilder.DropColumn(
                name: "DepositAmount",
                table: "Workshops");

            migrationBuilder.DropColumn(
                name: "DepositAmount",
                table: "WorkshopRegistrations");

            migrationBuilder.DropColumn(
                name: "DepositTermsAcceptedAt",
                table: "WorkshopRegistrations");

            migrationBuilder.DropColumn(
                name: "PaidAt",
                table: "WorkshopRegistrations");

            migrationBuilder.DropColumn(
                name: "PaymentDueAt",
                table: "WorkshopRegistrations");

            migrationBuilder.DropColumn(
                name: "DepositAmount",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "DepositAmount",
                table: "EventRegistrations");

            migrationBuilder.DropColumn(
                name: "DepositTermsAcceptedAt",
                table: "EventRegistrations");

            migrationBuilder.DropColumn(
                name: "PaidAt",
                table: "EventRegistrations");

            migrationBuilder.DropColumn(
                name: "PaymentDueAt",
                table: "EventRegistrations");
        }
    }
}
