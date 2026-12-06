using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KirmiziFil.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddMinimumParticipantsAndCancellation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CancellationMessage",
                table: "Workshops",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CancelledAt",
                table: "Workshops",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DecisionHoursBefore",
                table: "Workshops",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DecisionNotifiedAt",
                table: "Workshops",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "GoAheadAt",
                table: "Workshops",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MinParticipants",
                table: "Workshops",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CancellationMessage",
                table: "Events",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CancelledAt",
                table: "Events",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DecisionHoursBefore",
                table: "Events",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DecisionNotifiedAt",
                table: "Events",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "GoAheadAt",
                table: "Events",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MinParticipants",
                table: "Events",
                type: "int",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "CancellationMessage", "CancelledAt", "DecisionHoursBefore", "DecisionNotifiedAt", "GoAheadAt", "MinParticipants" },
                values: new object[] { null, null, null, null, null, null });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "CancellationMessage", "CancelledAt", "DecisionHoursBefore", "DecisionNotifiedAt", "GoAheadAt", "MinParticipants" },
                values: new object[] { null, null, null, null, null, null });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "CancellationMessage", "CancelledAt", "DecisionHoursBefore", "DecisionNotifiedAt", "GoAheadAt", "MinParticipants" },
                values: new object[] { null, null, null, null, null, null });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "CancellationMessage", "CancelledAt", "DecisionHoursBefore", "DecisionNotifiedAt", "GoAheadAt", "MinParticipants" },
                values: new object[] { null, null, null, null, null, null });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "CancellationMessage", "CancelledAt", "DecisionHoursBefore", "DecisionNotifiedAt", "GoAheadAt", "MinParticipants" },
                values: new object[] { null, null, null, null, null, null });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "CancellationMessage", "CancelledAt", "DecisionHoursBefore", "DecisionNotifiedAt", "GoAheadAt", "MinParticipants" },
                values: new object[] { null, null, null, null, null, null });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 7,
                columns: new[] { "CancellationMessage", "CancelledAt", "DecisionHoursBefore", "DecisionNotifiedAt", "GoAheadAt", "MinParticipants" },
                values: new object[] { null, null, null, null, null, null });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 8,
                columns: new[] { "CancellationMessage", "CancelledAt", "DecisionHoursBefore", "DecisionNotifiedAt", "GoAheadAt", "MinParticipants" },
                values: new object[] { null, null, null, null, null, null });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 9,
                columns: new[] { "CancellationMessage", "CancelledAt", "DecisionHoursBefore", "DecisionNotifiedAt", "GoAheadAt", "MinParticipants" },
                values: new object[] { null, null, null, null, null, null });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 10,
                columns: new[] { "CancellationMessage", "CancelledAt", "DecisionHoursBefore", "DecisionNotifiedAt", "GoAheadAt", "MinParticipants" },
                values: new object[] { null, null, null, null, null, null });

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "CancellationMessage", "CancelledAt", "DecisionHoursBefore", "DecisionNotifiedAt", "GoAheadAt", "MinParticipants" },
                values: new object[] { null, null, null, null, null, null });

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "CancellationMessage", "CancelledAt", "DecisionHoursBefore", "DecisionNotifiedAt", "GoAheadAt", "MinParticipants" },
                values: new object[] { null, null, null, null, null, null });

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "CancellationMessage", "CancelledAt", "DecisionHoursBefore", "DecisionNotifiedAt", "GoAheadAt", "MinParticipants" },
                values: new object[] { null, null, null, null, null, null });

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "CancellationMessage", "CancelledAt", "DecisionHoursBefore", "DecisionNotifiedAt", "GoAheadAt", "MinParticipants" },
                values: new object[] { null, null, null, null, null, null });

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "CancellationMessage", "CancelledAt", "DecisionHoursBefore", "DecisionNotifiedAt", "GoAheadAt", "MinParticipants" },
                values: new object[] { null, null, null, null, null, null });

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "CancellationMessage", "CancelledAt", "DecisionHoursBefore", "DecisionNotifiedAt", "GoAheadAt", "MinParticipants" },
                values: new object[] { null, null, null, null, null, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CancellationMessage",
                table: "Workshops");

            migrationBuilder.DropColumn(
                name: "CancelledAt",
                table: "Workshops");

            migrationBuilder.DropColumn(
                name: "DecisionHoursBefore",
                table: "Workshops");

            migrationBuilder.DropColumn(
                name: "DecisionNotifiedAt",
                table: "Workshops");

            migrationBuilder.DropColumn(
                name: "GoAheadAt",
                table: "Workshops");

            migrationBuilder.DropColumn(
                name: "MinParticipants",
                table: "Workshops");

            migrationBuilder.DropColumn(
                name: "CancellationMessage",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "CancelledAt",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "DecisionHoursBefore",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "DecisionNotifiedAt",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "GoAheadAt",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "MinParticipants",
                table: "Events");
        }
    }
}
