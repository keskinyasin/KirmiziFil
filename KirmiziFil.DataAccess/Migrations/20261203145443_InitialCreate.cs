using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace KirmiziFil.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BlogPosts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Slug = table.Column<string>(type: "nvarchar(220)", maxLength: 220, nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Content = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Category = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Author = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ImageUrl = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    PublishedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsPublished = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BlogPosts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Events",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Slug = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    StartDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Location = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ImageUrl = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    IsPublished = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Events", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "BlogPosts",
                columns: new[] { "Id", "Author", "Category", "Content", "CreatedAt", "ImageUrl", "IsPublished", "PublishedAt", "Slug", "Summary", "Title" },
                values: new object[,]
                {
                    { 1, "Kırmızı Fil", "Repair", "Bu yazının içeriği yakında eklenecek.", new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Unspecified), null, true, new DateTime(2026, 11, 20, 0, 0, 0, 0, DateTimeKind.Unspecified), "bozuk-tost-makinesi-neden-cope-gitmemeli", "Küçük ev aletlerinin çoğu basit bir sigorta ya da kablo arızası yüzünden atılıyor. Repair Cafe'de neler öğrendik?", "Bozuk Tost Makinesi Neden Çöpe Gitmemeli?" },
                    { 2, "Kırmızı Fil", "İkinci El", "Bu yazının içeriği yakında eklenecek.", new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Unspecified), null, true, new DateTime(2026, 11, 27, 0, 0, 0, 0, DateTimeKind.Unspecified), "ikinci-el-alisveriste-dikkat-edilecek-5-sey", "İkinci el bir eşya alırken nelere bakmalı, nasıl pazarlık etmeli ve eşyaya nasıl yeni bir hayat vermeli?", "İkinci El Alışverişte Dikkat Edilecek 5 Şey" },
                    { 3, "Kırmızı Fil", "Kafe", "Bu yazının içeriği yakında eklenecek.", new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Unspecified), null, true, new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), "askida-kahve-bir-fincanla-baslayan-dayanisma", "Kafemizdeki askıda kahve uygulaması nasıl çalışıyor ve sen de nasıl katkı verebilirsin?", "Askıda Kahve: Bir Fincanla Başlayan Dayanışma" }
                });

            migrationBuilder.InsertData(
                table: "Events",
                columns: new[] { "Id", "CreatedAt", "Description", "ImageUrl", "IsPublished", "Location", "Slug", "StartDate", "Title" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Unspecified), null, null, true, null, "elektronik-onarim-atolyesi", new DateTime(2026, 12, 11, 14, 0, 0, 0, DateTimeKind.Unspecified), "Elektronik Onarım Atölyesi" },
                    { 2, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Unspecified), null, null, true, null, "dikis-atolyesi", new DateTime(2026, 12, 19, 13, 0, 0, 0, DateTimeKind.Unspecified), "Dikiş Atölyesi" },
                    { 3, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Unspecified), null, null, true, null, "eski-mobilya-yenileme", new DateTime(2026, 12, 27, 14, 0, 0, 0, DateTimeKind.Unspecified), "Eski Mobilya Yenileme" },
                    { 4, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Unspecified), null, null, true, null, "kahve-demleme-atolyesi", new DateTime(2027, 1, 5, 15, 0, 0, 0, DateTimeKind.Unspecified), "Kahve Demleme Atölyesi" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_BlogPosts_PublishedAt",
                table: "BlogPosts",
                column: "PublishedAt");

            migrationBuilder.CreateIndex(
                name: "IX_BlogPosts_Slug",
                table: "BlogPosts",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Events_Slug",
                table: "Events",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Events_StartDate",
                table: "Events",
                column: "StartDate");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BlogPosts");

            migrationBuilder.DropTable(
                name: "Events");
        }
    }
}
