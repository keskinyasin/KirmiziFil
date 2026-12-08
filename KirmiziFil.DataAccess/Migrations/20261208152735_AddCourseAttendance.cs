using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KirmiziFil.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddCourseAttendance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "CertificateEnabled",
                table: "Workshops",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "CertificateMinAttendance",
                table: "Workshops",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SessionAttendances",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SessionId = table.Column<int>(type: "int", nullable: false),
                    RegistrationId = table.Column<int>(type: "int", nullable: false),
                    Attended = table.Column<bool>(type: "bit", nullable: false),
                    MarkedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SessionAttendances", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SessionAttendances_WorkshopRegistrations_RegistrationId",
                        column: x => x.RegistrationId,
                        principalTable: "WorkshopRegistrations",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SessionAttendances_WorkshopSessions_SessionId",
                        column: x => x.SessionId,
                        principalTable: "WorkshopSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "CertificateEnabled", "CertificateMinAttendance" },
                values: new object[] { false, null });

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "CertificateEnabled", "CertificateMinAttendance" },
                values: new object[] { false, null });

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "CertificateEnabled", "CertificateMinAttendance" },
                values: new object[] { false, null });

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "CertificateEnabled", "CertificateMinAttendance" },
                values: new object[] { false, null });

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "CertificateEnabled", "CertificateMinAttendance" },
                values: new object[] { false, null });

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "CertificateEnabled", "CertificateMinAttendance" },
                values: new object[] { false, null });

            migrationBuilder.CreateIndex(
                name: "IX_SessionAttendances_RegistrationId",
                table: "SessionAttendances",
                column: "RegistrationId");

            migrationBuilder.CreateIndex(
                name: "IX_SessionAttendances_SessionId_RegistrationId",
                table: "SessionAttendances",
                columns: new[] { "SessionId", "RegistrationId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SessionAttendances");

            migrationBuilder.DropColumn(
                name: "CertificateEnabled",
                table: "Workshops");

            migrationBuilder.DropColumn(
                name: "CertificateMinAttendance",
                table: "Workshops");
        }
    }
}
