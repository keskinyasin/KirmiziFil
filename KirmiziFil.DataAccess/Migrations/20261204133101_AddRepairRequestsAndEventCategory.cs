using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace KirmiziFil.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddRepairRequestsAndEventCategory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Category",
                table: "Events",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "RepairRequests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FullName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ItemCategory = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    ItemName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ProblemDescription = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    EventId = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ConsentGivenAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RepairRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RepairRequests_Events_EventId",
                        column: x => x.EventId,
                        principalTable: "Events",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.InsertData(
                table: "BlogPosts",
                columns: new[] { "Id", "Author", "Category", "Content", "CreatedAt", "ImageUrl", "IsPublished", "PublishedAt", "Slug", "Summary", "Title" },
                values: new object[] { 4, "Kırmızı Fil", "Repair", "Bu yazının içeriği yakında eklenecek.", new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Unspecified), null, true, new DateTime(2026, 10, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), "bir-masa-lambasinin-ikinci-hayati", "Annesinden kalan lambayı Repair Cafe'ye getiren Ayşe Hanım'ın hikâyesi: yeni bir kablo, bir duy ve bolca sabır.", "Bir Masa Lambasının İkinci Hayatı" });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 1,
                column: "Category",
                value: "Repair");

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 2,
                column: "Category",
                value: "Workshop");

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 3,
                column: "Category",
                value: "Repair");

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 4,
                column: "Category",
                value: "Kafe");

            migrationBuilder.InsertData(
                table: "Events",
                columns: new[] { "Id", "Category", "CreatedAt", "Description", "ImageUrl", "IsPublished", "Location", "Slug", "StartDate", "Title" },
                values: new object[,]
                {
                    { 5, "Repair", new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Unspecified), null, null, true, null, "bisiklet-tamir-gunu", new DateTime(2027, 1, 16, 11, 0, 0, 0, DateTimeKind.Unspecified), "Bisiklet Tamir Günü" },
                    { 6, "Repair", new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Unspecified), null, null, true, null, "kucuk-ev-aletleri-onarimi", new DateTime(2027, 1, 23, 14, 0, 0, 0, DateTimeKind.Unspecified), "Küçük Ev Aletleri Onarımı" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Events_Category",
                table: "Events",
                column: "Category");

            migrationBuilder.CreateIndex(
                name: "IX_RepairRequests_CreatedAt",
                table: "RepairRequests",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_RepairRequests_EventId",
                table: "RepairRequests",
                column: "EventId");

            migrationBuilder.CreateIndex(
                name: "IX_RepairRequests_Status",
                table: "RepairRequests",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RepairRequests");

            migrationBuilder.DropIndex(
                name: "IX_Events_Category",
                table: "Events");

            migrationBuilder.DeleteData(
                table: "BlogPosts",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DropColumn(
                name: "Category",
                table: "Events");
        }
    }
}
