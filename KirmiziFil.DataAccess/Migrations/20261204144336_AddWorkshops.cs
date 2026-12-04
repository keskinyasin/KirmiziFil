using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace KirmiziFil.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkshops : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Workshops",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Slug = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Instructor = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Location = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Price = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    Capacity = table.Column<int>(type: "int", nullable: false),
                    ImageUrl = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    IsPublished = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Workshops", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WorkshopRegistrations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkshopId = table.Column<int>(type: "int", nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ConsentGivenAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkshopRegistrations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorkshopRegistrations_Workshops_WorkshopId",
                        column: x => x.WorkshopId,
                        principalTable: "Workshops",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WorkshopSessions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkshopId = table.Column<int>(type: "int", nullable: false),
                    StartDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndDate = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkshopSessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorkshopSessions_Workshops_WorkshopId",
                        column: x => x.WorkshopId,
                        principalTable: "Workshops",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Workshops",
                columns: new[] { "Id", "Capacity", "CreatedAt", "Description", "ImageUrl", "Instructor", "IsPublished", "Location", "Price", "Slug", "Summary", "Title" },
                values: new object[,]
                {
                    { 1, 20, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Unspecified), "Bu atölyenin detaylı açıklaması yakında eklenecek.", null, null, true, "Kırmızı Fil Kafe", 0m, "kitap-kulubu-aralik-bulusmasi", "Ayın kitabını kahve eşliğinde birlikte konuşuyoruz. Kitabı bitirmemiş olsan da gel.", "Kitap Kulübü: Aralık Buluşması" },
                    { 2, 10, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Unspecified), "Bu atölyenin detaylı açıklaması yakında eklenecek.", null, null, true, "Kırmızı Fil Atölye", 150m, "sokuklere-son-temel-dikis", "Düğme dikmekten paça kısaltmaya, günlük hayatta işine yarayacak temel dikiş teknikleri.", "Söküklere Son: Temel Dikiş" },
                    { 3, 30, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Unspecified), "Bu atölyenin detaylı açıklaması yakında eklenecek.", null, null, true, "Kırmızı Fil Kafe", 0m, "film-gecesi-onarim-uzerine", "Tüketim ve onarım üzerine bir belgesel izliyor, ardından sohbet ediyoruz.", "Film Gecesi: Onarım Üzerine" },
                    { 4, 8, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Unspecified), "Bu atölyenin detaylı açıklaması yakında eklenecek.", null, null, true, "Kırmızı Fil Atölye", 1200m, "seramige-giris-4-hafta", "Dört hafta boyunca elde şekillendirme, tornaya giriş ve sırlama. Kendi kupanı yapıp evine götür.", "Seramiğe Giriş (4 Hafta)" },
                    { 5, 6, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Unspecified), "Bu atölyenin detaylı açıklaması yakında eklenecek.", null, null, true, "Kırmızı Fil Atölye", 400m, "ahsap-kasik-oyma", "Bir parça ahşaptan, el aletleriyle kendi kaşığını oy. Malzemeler dahildir.", "Ahşap Kaşık Oyma" }
                });

            migrationBuilder.InsertData(
                table: "WorkshopSessions",
                columns: new[] { "Id", "EndDate", "StartDate", "WorkshopId" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 12, 17, 21, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 12, 17, 19, 0, 0, 0, DateTimeKind.Unspecified), 1 },
                    { 2, new DateTime(2026, 12, 19, 16, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 12, 19, 13, 0, 0, 0, DateTimeKind.Unspecified), 2 },
                    { 3, new DateTime(2026, 12, 20, 22, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 12, 20, 19, 30, 0, 0, DateTimeKind.Unspecified), 3 },
                    { 4, new DateTime(2027, 1, 9, 17, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2027, 1, 9, 14, 0, 0, 0, DateTimeKind.Unspecified), 4 },
                    { 5, new DateTime(2027, 1, 16, 17, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2027, 1, 16, 14, 0, 0, 0, DateTimeKind.Unspecified), 4 },
                    { 6, new DateTime(2027, 1, 23, 17, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2027, 1, 23, 14, 0, 0, 0, DateTimeKind.Unspecified), 4 },
                    { 7, new DateTime(2027, 1, 30, 17, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2027, 1, 30, 14, 0, 0, 0, DateTimeKind.Unspecified), 4 },
                    { 8, new DateTime(2027, 1, 10, 15, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2027, 1, 10, 11, 0, 0, 0, DateTimeKind.Unspecified), 5 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_WorkshopRegistrations_Status",
                table: "WorkshopRegistrations",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_WorkshopRegistrations_WorkshopId_Email",
                table: "WorkshopRegistrations",
                columns: new[] { "WorkshopId", "Email" },
                unique: true,
                filter: "[Status] <> 'Cancelled'");

            migrationBuilder.CreateIndex(
                name: "IX_Workshops_Slug",
                table: "Workshops",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkshopSessions_StartDate",
                table: "WorkshopSessions",
                column: "StartDate");

            migrationBuilder.CreateIndex(
                name: "IX_WorkshopSessions_WorkshopId",
                table: "WorkshopSessions",
                column: "WorkshopId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WorkshopRegistrations");

            migrationBuilder.DropTable(
                name: "WorkshopSessions");

            migrationBuilder.DropTable(
                name: "Workshops");
        }
    }
}
