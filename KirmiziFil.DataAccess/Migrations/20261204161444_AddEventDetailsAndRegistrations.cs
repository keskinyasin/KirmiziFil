using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace KirmiziFil.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddEventDetailsAndRegistrations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Capacity",
                table: "Events",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "EndDate",
                table: "Events",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Participation",
                table: "Events",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "Price",
                table: "Events",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "Summary",
                table: "Events",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "EventRegistrations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EventId = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_EventRegistrations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EventRegistrations_Events_EventId",
                        column: x => x.EventId,
                        principalTable: "Events",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Capacity", "EndDate", "Location", "Participation", "Price", "Slug", "Summary", "Title" },
                values: new object[] { null, new DateTime(2026, 12, 11, 17, 0, 0, 0, DateTimeKind.Unspecified), "Kırmızı Fil Kafe", "None", 0m, "repair-cafe-elektronik-onarim-gunu", "Bozulan elektronik eşyanı getir, gönüllü tamircilerimizle birlikte onaralım. Kayıt için Repair sayfasındaki formu kullanabilirsin.", "Repair Cafe: Elektronik Onarım Günü" });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "Capacity", "Category", "EndDate", "Location", "Participation", "Price", "Slug", "StartDate", "Summary", "Title" },
                values: new object[] { null, "Repair", new DateTime(2026, 12, 26, 17, 0, 0, 0, DateTimeKind.Unspecified), "Kırmızı Fil Kafe", "Rsvp", 0m, "dikis-ve-tamir-bulusmasi", new DateTime(2026, 12, 26, 14, 0, 0, 0, DateTimeKind.Unspecified), "Söküğü olan, düğmesi kopmuş kıyafetlerini getir; birlikte onaralım, sohbet edelim, deneyimlerimizi paylaşalım.", "Dikiş ve Tamir Buluşması" });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "Capacity", "EndDate", "Location", "Participation", "Price", "Slug", "Summary", "Title" },
                values: new object[] { null, new DateTime(2026, 12, 27, 17, 0, 0, 0, DateTimeKind.Unspecified), "Kırmızı Fil Atölye", "None", 0m, "repair-cafe-mobilya-yenileme-gunu", "Sallanan sandalyeni, çizilmiş sehpanı getir; gönüllülerimizle birlikte elden geçirelim.", "Repair Cafe: Mobilya Yenileme Günü" });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "Capacity", "EndDate", "Location", "Participation", "Price", "Slug", "StartDate", "Summary", "Title" },
                values: new object[] { 25, new DateTime(2027, 1, 3, 14, 0, 0, 0, DateTimeKind.Unspecified), "Kırmızı Fil Kafe", "Registration", 350m, "vegan-brunch", new DateTime(2027, 1, 3, 11, 0, 0, 0, DateTimeKind.Unspecified), "Mevsim ürünleriyle hazırlanan vegan brunch sofrasında buluşuyoruz. Yer sınırlı, kayıt gerekli.", "Vegan Brunch" });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "Capacity", "EndDate", "Location", "Participation", "Price", "Slug", "Summary", "Title" },
                values: new object[] { null, new DateTime(2027, 1, 16, 15, 0, 0, 0, DateTimeKind.Unspecified), "Kırmızı Fil Bahçe", "None", 0m, "repair-cafe-bisiklet-tamir-gunu", "Patlak lastik, gevşek fren, paslı zincir... Bisikletini getir, birlikte bakımını yapalım.", "Repair Cafe: Bisiklet Tamir Günü" });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "Capacity", "EndDate", "Location", "Participation", "Price", "Slug", "Summary", "Title" },
                values: new object[] { null, new DateTime(2027, 1, 23, 17, 0, 0, 0, DateTimeKind.Unspecified), "Kırmızı Fil Kafe", "None", 0m, "repair-cafe-kucuk-ev-aletleri", "Tost makinesi, saç kurutma makinesi, mikser... Çalışmayan küçük ev aletlerini birlikte onarıyoruz.", "Repair Cafe: Küçük Ev Aletleri" });

            migrationBuilder.InsertData(
                table: "Events",
                columns: new[] { "Id", "Capacity", "Category", "CreatedAt", "Description", "EndDate", "ImageUrl", "IsPublished", "Location", "Participation", "Price", "Slug", "StartDate", "Summary", "Title" },
                values: new object[,]
                {
                    { 7, null, "Kitap Kulübü", new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Unspecified), null, new DateTime(2026, 12, 17, 21, 0, 0, 0, DateTimeKind.Unspecified), null, true, "Kırmızı Fil Kafe", "Rsvp", 0m, "kitap-kulubu-aralik-bulusmasi", new DateTime(2026, 12, 17, 19, 0, 0, 0, DateTimeKind.Unspecified), "Ayın kitabını kahve eşliğinde birlikte konuşuyoruz. Kitabı bitirmemiş olsan da gel.", "Kitap Kulübü: Aralık Buluşması" },
                    { 8, null, "Film", new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Unspecified), null, new DateTime(2026, 12, 20, 22, 0, 0, 0, DateTimeKind.Unspecified), null, true, "Kırmızı Fil Kafe", "None", 0m, "film-gosterimi-onarim-uzerine", new DateTime(2026, 12, 20, 19, 30, 0, 0, DateTimeKind.Unspecified), "Tüketim ve onarım üzerine bir belgesel izliyor, ardından sohbet ediyoruz.", "Film Gösterimi: Onarım Üzerine" },
                    { 9, null, "Söyleşi", new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Unspecified), null, new DateTime(2027, 1, 14, 21, 0, 0, 0, DateTimeKind.Unspecified), null, true, "Kırmızı Fil Kafe", "Rsvp", 0m, "soylesi-dongusel-ekonomi-ve-mahalle", new DateTime(2027, 1, 14, 19, 0, 0, 0, DateTimeKind.Unspecified), "Mahallede onarım, paylaşım ve yeniden kullanım nasıl yaygınlaşır? Konuklarımızla birlikte tartışıyoruz.", "Söyleşi: Döngüsel Ekonomi ve Mahalle" },
                    { 10, null, "Takas", new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Unspecified), null, new DateTime(2027, 1, 24, 17, 0, 0, 0, DateTimeKind.Unspecified), null, true, "Kırmızı Fil Kafe", "None", 0m, "takas-gunu", new DateTime(2027, 1, 24, 12, 0, 0, 0, DateTimeKind.Unspecified), "Kullanmadığın kıyafet, kitap ve eşyaları getir, ihtiyacın olanı al. Para yok, paylaşım var.", "Takas Günü" }
                });

            migrationBuilder.UpdateData(
                table: "WorkshopSessions",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "EndDate", "StartDate" },
                values: new object[] { new DateTime(2026, 12, 16, 21, 30, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 12, 16, 19, 0, 0, 0, DateTimeKind.Unspecified) });

            migrationBuilder.UpdateData(
                table: "WorkshopSessions",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "EndDate", "StartDate" },
                values: new object[] { new DateTime(2026, 12, 20, 16, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 12, 20, 13, 0, 0, 0, DateTimeKind.Unspecified) });

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Capacity", "Location", "Price", "Slug", "Summary", "Title" },
                values: new object[] { 12, "Kırmızı Fil Atölye", 100m, "fanzin-hazirlama-atolyesi", "Kes, yapıştır, yaz, çoğalt! Kendi fanzinini baştan sona hazırlıyoruz; malzemeler bizden.", "Fanzin Hazırlama Atölyesi" });

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "Capacity", "Price", "Slug", "Summary", "Title" },
                values: new object[] { 10, 350m, "vegan-peynir-yapim-atolyesi", "Kaju ve fermantasyonla evde vegan peynir yapmayı öğreniyoruz; yaptığın peyniri evine götürüyorsun.", "Vegan Peynir Yapım Atölyesi" });

            migrationBuilder.InsertData(
                table: "Workshops",
                columns: new[] { "Id", "Capacity", "CreatedAt", "Description", "ImageUrl", "Instructor", "IsPublished", "Location", "Price", "Slug", "Summary", "Title" },
                values: new object[] { 6, 10, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Unspecified), "Bu atölyenin detaylı açıklaması yakında eklenecek.", null, null, true, "Kırmızı Fil Atölye", 300m, "linol-baski-atolyesi", "Linol kalıbını oy, mürekkeple, kendi baskılarını çıkar. Başlangıç seviyesine uygundur.", "Linol Baskı Atölyesi" });

            migrationBuilder.InsertData(
                table: "WorkshopSessions",
                columns: new[] { "Id", "EndDate", "StartDate", "WorkshopId" },
                values: new object[] { 9, new DateTime(2027, 1, 17, 17, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2027, 1, 17, 14, 0, 0, 0, DateTimeKind.Unspecified), 6 });

            migrationBuilder.CreateIndex(
                name: "IX_EventRegistrations_EventId_Email",
                table: "EventRegistrations",
                columns: new[] { "EventId", "Email" },
                unique: true,
                filter: "[Status] <> 'Cancelled'");

            migrationBuilder.CreateIndex(
                name: "IX_EventRegistrations_Status",
                table: "EventRegistrations",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EventRegistrations");

            migrationBuilder.DeleteData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 10);

            migrationBuilder.DeleteData(
                table: "WorkshopSessions",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DropColumn(
                name: "Capacity",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "EndDate",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "Participation",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "Price",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "Summary",
                table: "Events");

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Location", "Slug", "Title" },
                values: new object[] { null, "elektronik-onarim-atolyesi", "Elektronik Onarım Atölyesi" });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "Category", "Location", "Slug", "StartDate", "Title" },
                values: new object[] { "Workshop", null, "dikis-atolyesi", new DateTime(2026, 12, 19, 13, 0, 0, 0, DateTimeKind.Unspecified), "Dikiş Atölyesi" });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "Location", "Slug", "Title" },
                values: new object[] { null, "eski-mobilya-yenileme", "Eski Mobilya Yenileme" });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "Location", "Slug", "StartDate", "Title" },
                values: new object[] { null, "kahve-demleme-atolyesi", new DateTime(2027, 1, 5, 15, 0, 0, 0, DateTimeKind.Unspecified), "Kahve Demleme Atölyesi" });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "Location", "Slug", "Title" },
                values: new object[] { null, "bisiklet-tamir-gunu", "Bisiklet Tamir Günü" });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "Location", "Slug", "Title" },
                values: new object[] { null, "kucuk-ev-aletleri-onarimi", "Küçük Ev Aletleri Onarımı" });

            migrationBuilder.UpdateData(
                table: "WorkshopSessions",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "EndDate", "StartDate" },
                values: new object[] { new DateTime(2026, 12, 17, 21, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 12, 17, 19, 0, 0, 0, DateTimeKind.Unspecified) });

            migrationBuilder.UpdateData(
                table: "WorkshopSessions",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "EndDate", "StartDate" },
                values: new object[] { new DateTime(2026, 12, 20, 22, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 12, 20, 19, 30, 0, 0, DateTimeKind.Unspecified) });

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Capacity", "Location", "Price", "Slug", "Summary", "Title" },
                values: new object[] { 20, "Kırmızı Fil Kafe", 0m, "kitap-kulubu-aralik-bulusmasi", "Ayın kitabını kahve eşliğinde birlikte konuşuyoruz. Kitabı bitirmemiş olsan da gel.", "Kitap Kulübü: Aralık Buluşması" });

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "Capacity", "Price", "Slug", "Summary", "Title" },
                values: new object[] { 30, 0m, "film-gecesi-onarim-uzerine", "Tüketim ve onarım üzerine bir belgesel izliyor, ardından sohbet ediyoruz.", "Film Gecesi: Onarım Üzerine" });
        }
    }
}
