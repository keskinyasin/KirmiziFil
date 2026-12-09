using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KirmiziFil.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddVisitorApp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ReminderLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IsEvent = table.Column<bool>(type: "bit", nullable: false),
                    RegistrationId = table.Column<int>(type: "int", nullable: false),
                    SessionId = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Channel = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReminderLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "VisitorDevices",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Endpoint = table.Column<string>(type: "nvarchar(800)", maxLength: 800, nullable: false),
                    P256dh = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Auth = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DeviceName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    LastSentAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VisitorDevices", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "VisitorDeviceLinks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VisitorDeviceId = table.Column<int>(type: "int", nullable: false),
                    IsEvent = table.Column<bool>(type: "bit", nullable: false),
                    ActivityId = table.Column<int>(type: "int", nullable: false),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VisitorDeviceLinks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VisitorDeviceLinks_VisitorDevices_VisitorDeviceId",
                        column: x => x.VisitorDeviceId,
                        principalTable: "VisitorDevices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ReminderLogs_IsEvent_RegistrationId_SessionId_Kind",
                table: "ReminderLogs",
                columns: new[] { "IsEvent", "RegistrationId", "SessionId", "Kind" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VisitorDeviceLinks_IsEvent_ActivityId_Email",
                table: "VisitorDeviceLinks",
                columns: new[] { "IsEvent", "ActivityId", "Email" });

            migrationBuilder.CreateIndex(
                name: "IX_VisitorDeviceLinks_VisitorDeviceId_IsEvent_ActivityId",
                table: "VisitorDeviceLinks",
                columns: new[] { "VisitorDeviceId", "IsEvent", "ActivityId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VisitorDevices_Email",
                table: "VisitorDevices",
                column: "Email");

            migrationBuilder.CreateIndex(
                name: "IX_VisitorDevices_Endpoint",
                table: "VisitorDevices",
                column: "Endpoint",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ReminderLogs");

            migrationBuilder.DropTable(
                name: "VisitorDeviceLinks");

            migrationBuilder.DropTable(
                name: "VisitorDevices");
        }
    }
}
