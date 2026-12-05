using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KirmiziFil.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddBlogContentAndNewsletter : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "NewsletterSubscribers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Source = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    ConsentGivenAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NewsletterSubscribers", x => x.Id);
                });

            migrationBuilder.UpdateData(
                table: "BlogPosts",
                keyColumn: "Id",
                keyValue: 1,
                column: "Content",
                value: "<p>Repair Cafe'ye en sık gelen eşyaların başında <strong>tost makineleri</strong> geliyor. Çoğu zaman sahipleri cihazın \"bittiğini\" düşünüyor; oysa arızaların büyük kısmı birkaç liralık bir parçayla çözülüyor.</p>\r\n<h2>En sık karşılaştığımız arızalar</h2>\r\n<ul>\r\n<li><strong>Kopmuş ya da ezilmiş kablo:</strong> Fişe yakın kısımda kırılan kablo, cihazın hiç çalışmamasına neden olur.</li>\r\n<li><strong>Termal sigorta:</strong> Aşırı ısınmada kendini koruyan küçük bir parça; değiştirmesi kolaydır.</li>\r\n<li><strong>Gevşemiş bağlantılar:</strong> Isınıp soğumayla zamanla gevşeyen vidalar.</li>\r\n</ul>\r\n<h2>Neden önemli?</h2>\r\n<p>Bir tost makinesini onarmak, yenisini almaya göre hem cebinizi hem de doğayı korur. Elektronik atık, <em>en hızlı büyüyen</em> atık türlerinden biri.</p>\r\n<blockquote>Her onarılan eşya, çöpe gitmeyen bir hikâyedir.</blockquote>\r\n<p style=\"text-align: center;\"><strong>Bir sonraki Repair Cafe'de görüşmek üzere!</strong></p>\r\n<p><small>Not: Elektrikli cihazları onarmadan önce mutlaka fişten çekin; gönüllülerimiz güvenlik kontrolünü birlikte yapar.</small></p>");

            migrationBuilder.UpdateData(
                table: "BlogPosts",
                keyColumn: "Id",
                keyValue: 2,
                column: "Content",
                value: "<p>İkinci el alışveriş, hem bütçe hem de gezegen için akıllıca bir tercih. Ama birkaç noktaya dikkat etmek, pişmanlığı önler.</p>\r\n<h2>1. Önce çalıştığını görün</h2>\r\n<p>Elektronik bir eşya alıyorsanız mutlaka <strong>çalışır hâlde</strong> görmek isteyin.</p>\r\n<h2>2. Parçaları eksiksiz mi?</h2>\r\n<p>Şarj aleti, kapak, vida gibi küçük parçalar sonradan bulunması en zor olanlardır.</p>\r\n<h2>3. Onarım payını hesaba katın</h2>\r\n<p>Küçük bir kusur pazarlıkta avantajdır; Repair Cafe'de birlikte giderebiliriz.</p>\r\n<h2>4. Malzemeye bakın</h2>\r\n<p>Masif ahşap bir mobilya, sunta bir mobilyadan çok daha uzun ömürlüdür ve yenilenebilir.</p>\r\n<h2>5. Hikâyesini sorun</h2>\r\n<p><em>Eşyanın nereden geldiğini bilmek</em>, ona ikinci bir hayat verirken bağ kurmayı da kolaylaştırır.</p>");

            migrationBuilder.UpdateData(
                table: "BlogPosts",
                keyColumn: "Id",
                keyValue: 3,
                column: "Content",
                value: "<p>Askıda kahve, Napoli'den dünyaya yayılmış bir dayanışma geleneği: Bir kahve içerken bir tane de \"askıya\" bırakırsınız; ihtiyacı olan biri gelip onu içer.</p>\r\n<h2>Kırmızı Fil'de nasıl işliyor?</h2>\r\n<ol>\r\n<li>Kasada <strong>askıda kahve</strong> için ödeme yaparsınız.</li>\r\n<li>Askıdaki kahve sayısı panoya işlenir.</li>\r\n<li>İhtiyacı olan herkes, soru sorulmadan kahvesini alabilir.</li>\r\n</ol>\r\n<blockquote>Bir fincan kahve küçük bir şey; ama paylaşıldığında bir mahalleyi ısıtabilir.</blockquote>\r\n<p>Kahvenin yanında <em>askıda kitap</em> ve <em>askıda yemek</em> uygulamalarımızı da yakında başlatıyoruz.</p>");

            migrationBuilder.UpdateData(
                table: "BlogPosts",
                keyColumn: "Id",
                keyValue: 4,
                column: "Content",
                value: "<p>Ayşe Hanım, annesinden kalan masa lambasını bir kasım akşamı Repair Cafe'ye getirdi. Lamba yıllardır yanmıyordu ama atmaya da kıyamamıştı.</p>\r\n<h2>Ne bulduk?</h2>\r\n<p>Gönüllümüz Mehmet ile lambayı birlikte açtıklarında sorunun <strong>eskimiş bir kablo</strong> ve <strong>çatlamış bir duy</strong> olduğunu gördüler. Toplam parça maliyeti bir kahve parasından azdı.</p>\r\n<blockquote>\"Annemin masasında yanan ışığı yeniden görmek, sanki onu biraz geri getirdi.\"</blockquote>\r\n<h2>Birlikte onarmak</h2>\r\n<p>Ayşe Hanım kabloyu kendisi bağladı; artık bir sonraki arızada ne yapacağını biliyor. Repair Cafe'nin amacı da tam olarak bu: <em>onarımı birlikte öğrenmek.</em></p>\r\n<p style=\"text-align: right;\"><small>Fotoğraflar, Ayşe Hanım'ın izniyle yakında eklenecektir.</small></p>");

            migrationBuilder.CreateIndex(
                name: "IX_NewsletterSubscribers_Email",
                table: "NewsletterSubscribers",
                column: "Email",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "NewsletterSubscribers");

            migrationBuilder.UpdateData(
                table: "BlogPosts",
                keyColumn: "Id",
                keyValue: 1,
                column: "Content",
                value: "Bu yazının içeriği yakında eklenecek.");

            migrationBuilder.UpdateData(
                table: "BlogPosts",
                keyColumn: "Id",
                keyValue: 2,
                column: "Content",
                value: "Bu yazının içeriği yakında eklenecek.");

            migrationBuilder.UpdateData(
                table: "BlogPosts",
                keyColumn: "Id",
                keyValue: 3,
                column: "Content",
                value: "Bu yazının içeriği yakında eklenecek.");

            migrationBuilder.UpdateData(
                table: "BlogPosts",
                keyColumn: "Id",
                keyValue: 4,
                column: "Content",
                value: "Bu yazının içeriği yakında eklenecek.");
        }
    }
}
