using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KirmiziFil.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class TurkceAdlar : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "BlogPosts",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Category", "Content", "Summary" },
                values: new object[] { "Tamir", "<p>Tamir buluşmalarına en sık gelen eşyaların başında <strong>tost makineleri</strong> geliyor. Çoğu zaman sahipleri cihazın \"bittiğini\" düşünüyor; oysa arızaların büyük kısmı birkaç liralık bir parçayla çözülüyor.</p>\r\n<h2>En sık karşılaştığımız arızalar</h2>\r\n<ul>\r\n<li><strong>Kopmuş ya da ezilmiş kablo:</strong> Fişe yakın kısımda kırılan kablo, cihazın hiç çalışmamasına neden olur.</li>\r\n<li><strong>Termal sigorta:</strong> Aşırı ısınmada kendini koruyan küçük bir parça; değiştirmesi kolaydır.</li>\r\n<li><strong>Gevşemiş bağlantılar:</strong> Isınıp soğumayla zamanla gevşeyen vidalar.</li>\r\n</ul>\r\n<h2>Neden önemli?</h2>\r\n<p>Bir tost makinesini onarmak, yenisini almaya göre hem cebinizi hem de doğayı korur. Elektronik atık, <em>en hızlı büyüyen</em> atık türlerinden biri.</p>\r\n<blockquote>Her onarılan eşya, çöpe gitmeyen bir hikâyedir.</blockquote>\r\n<p style=\"text-align: center;\"><strong>Bir sonraki tamir buluşmasında görüşmek üzere!</strong></p>\r\n<p><small>Not: Elektrikli cihazları onarmadan önce mutlaka fişten çekin; gönüllülerimiz güvenlik kontrolünü birlikte yapar.</small></p>", "Küçük ev aletlerinin çoğu basit bir sigorta ya da kablo arızası yüzünden atılıyor. tamir buluşmalarında neler öğrendik?" });

            migrationBuilder.UpdateData(
                table: "BlogPosts",
                keyColumn: "Id",
                keyValue: 2,
                column: "Content",
                value: "<p>İkinci el alışveriş, hem bütçe hem de gezegen için akıllıca bir tercih. Ama birkaç noktaya dikkat etmek, pişmanlığı önler.</p>\r\n<h2>1. Önce çalıştığını görün</h2>\r\n<p>Elektronik bir eşya alıyorsanız mutlaka <strong>çalışır hâlde</strong> görmek isteyin.</p>\r\n<h2>2. Parçaları eksiksiz mi?</h2>\r\n<p>Şarj aleti, kapak, vida gibi küçük parçalar sonradan bulunması en zor olanlardır.</p>\r\n<h2>3. Onarım payını hesaba katın</h2>\r\n<p>Küçük bir kusur pazarlıkta avantajdır; tamir buluşmalarında birlikte giderebiliriz.</p>\r\n<h2>4. Malzemeye bakın</h2>\r\n<p>Masif ahşap bir mobilya, sunta bir mobilyadan çok daha uzun ömürlüdür ve yenilenebilir.</p>\r\n<h2>5. Hikâyesini sorun</h2>\r\n<p><em>Eşyanın nereden geldiğini bilmek</em>, ona ikinci bir hayat verirken bağ kurmayı da kolaylaştırır.</p>");

            migrationBuilder.UpdateData(
                table: "BlogPosts",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "Category", "Summary" },
                values: new object[] { "Vegan Food", "Vegan Food'daki askıda kahve uygulaması nasıl çalışıyor ve sen de nasıl katkı verebilirsin?" });

            migrationBuilder.UpdateData(
                table: "BlogPosts",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "Category", "Content", "Summary" },
                values: new object[] { "Tamir", "<p>Ayşe Hanım, annesinden kalan masa lambasını bir kasım akşamı tamir buluşmasına getirdi. Lamba yıllardır yanmıyordu ama atmaya da kıyamamıştı.</p>\r\n<h2>Ne bulduk?</h2>\r\n<p>Gönüllümüz Mehmet ile lambayı birlikte açtıklarında sorunun <strong>eskimiş bir kablo</strong> ve <strong>çatlamış bir duy</strong> olduğunu gördüler. Toplam parça maliyeti bir kahve parasından azdı.</p>\r\n<blockquote>\"Annemin masasında yanan ışığı yeniden görmek, sanki onu biraz geri getirdi.\"</blockquote>\r\n<h2>Birlikte onarmak</h2>\r\n<p>Ayşe Hanım kabloyu kendisi bağladı; artık bir sonraki arızada ne yapacağını biliyor. Tamir buluşmalarının amacı da tam olarak bu: <em>onarımı birlikte öğrenmek.</em></p>\r\n<p style=\"text-align: right;\"><small>Fotoğraflar, Ayşe Hanım'ın izniyle yakında eklenecektir.</small></p>", "Annesinden kalan lambayı tamir buluşmasına getiren Ayşe Hanım'ın hikâyesi: yeni bir kablo, bir duy ve bolca sabır." });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Category", "Location", "Summary", "Title" },
                values: new object[] { "Tamir", "Kırmızı Fil", "Bozulan elektronik eşyanı getir, gönüllü tamircilerimizle birlikte onaralım. Kayıt için Tamir sayfasındaki formu kullanabilirsin.", "Tamir Günü: Elektronik Onarım Günü" });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "Category", "Location" },
                values: new object[] { "Tamir", "Kırmızı Fil" });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "Category", "Title" },
                values: new object[] { "Tamir", "Tamir Günü: Mobilya Yenileme Günü" });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "Category", "Location" },
                values: new object[] { "Vegan Food", "Kırmızı Fil" });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "Category", "Title" },
                values: new object[] { "Tamir", "Tamir Günü: Bisiklet Tamir Günü" });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "Category", "Location", "Title" },
                values: new object[] { "Tamir", "Kırmızı Fil", "Tamir Günü: Küçük Ev Aletleri" });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 7,
                column: "Location",
                value: "Kırmızı Fil");

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 8,
                column: "Location",
                value: "Kırmızı Fil");

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 9,
                column: "Location",
                value: "Kırmızı Fil");

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 10,
                column: "Location",
                value: "Kırmızı Fil");

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 3,
                column: "Location",
                value: "Kırmızı Fil");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "BlogPosts",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Category", "Content", "Summary" },
                values: new object[] { "Repair", "<p>Repair Cafe'ye en sık gelen eşyaların başında <strong>tost makineleri</strong> geliyor. Çoğu zaman sahipleri cihazın \"bittiğini\" düşünüyor; oysa arızaların büyük kısmı birkaç liralık bir parçayla çözülüyor.</p>\r\n<h2>En sık karşılaştığımız arızalar</h2>\r\n<ul>\r\n<li><strong>Kopmuş ya da ezilmiş kablo:</strong> Fişe yakın kısımda kırılan kablo, cihazın hiç çalışmamasına neden olur.</li>\r\n<li><strong>Termal sigorta:</strong> Aşırı ısınmada kendini koruyan küçük bir parça; değiştirmesi kolaydır.</li>\r\n<li><strong>Gevşemiş bağlantılar:</strong> Isınıp soğumayla zamanla gevşeyen vidalar.</li>\r\n</ul>\r\n<h2>Neden önemli?</h2>\r\n<p>Bir tost makinesini onarmak, yenisini almaya göre hem cebinizi hem de doğayı korur. Elektronik atık, <em>en hızlı büyüyen</em> atık türlerinden biri.</p>\r\n<blockquote>Her onarılan eşya, çöpe gitmeyen bir hikâyedir.</blockquote>\r\n<p style=\"text-align: center;\"><strong>Bir sonraki Repair Cafe'de görüşmek üzere!</strong></p>\r\n<p><small>Not: Elektrikli cihazları onarmadan önce mutlaka fişten çekin; gönüllülerimiz güvenlik kontrolünü birlikte yapar.</small></p>", "Küçük ev aletlerinin çoğu basit bir sigorta ya da kablo arızası yüzünden atılıyor. Repair Cafe'de neler öğrendik?" });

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
                columns: new[] { "Category", "Summary" },
                values: new object[] { "Kafe", "Kafemizdeki askıda kahve uygulaması nasıl çalışıyor ve sen de nasıl katkı verebilirsin?" });

            migrationBuilder.UpdateData(
                table: "BlogPosts",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "Category", "Content", "Summary" },
                values: new object[] { "Repair", "<p>Ayşe Hanım, annesinden kalan masa lambasını bir kasım akşamı Repair Cafe'ye getirdi. Lamba yıllardır yanmıyordu ama atmaya da kıyamamıştı.</p>\r\n<h2>Ne bulduk?</h2>\r\n<p>Gönüllümüz Mehmet ile lambayı birlikte açtıklarında sorunun <strong>eskimiş bir kablo</strong> ve <strong>çatlamış bir duy</strong> olduğunu gördüler. Toplam parça maliyeti bir kahve parasından azdı.</p>\r\n<blockquote>\"Annemin masasında yanan ışığı yeniden görmek, sanki onu biraz geri getirdi.\"</blockquote>\r\n<h2>Birlikte onarmak</h2>\r\n<p>Ayşe Hanım kabloyu kendisi bağladı; artık bir sonraki arızada ne yapacağını biliyor. Repair Cafe'nin amacı da tam olarak bu: <em>onarımı birlikte öğrenmek.</em></p>\r\n<p style=\"text-align: right;\"><small>Fotoğraflar, Ayşe Hanım'ın izniyle yakında eklenecektir.</small></p>", "Annesinden kalan lambayı Repair Cafe'ye getiren Ayşe Hanım'ın hikâyesi: yeni bir kablo, bir duy ve bolca sabır." });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Category", "Location", "Summary", "Title" },
                values: new object[] { "Repair", "Kırmızı Fil Kafe", "Bozulan elektronik eşyanı getir, gönüllü tamircilerimizle birlikte onaralım. Kayıt için Repair sayfasındaki formu kullanabilirsin.", "Repair Cafe: Elektronik Onarım Günü" });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "Category", "Location" },
                values: new object[] { "Repair", "Kırmızı Fil Kafe" });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "Category", "Title" },
                values: new object[] { "Repair", "Repair Cafe: Mobilya Yenileme Günü" });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "Category", "Location" },
                values: new object[] { "Kafe", "Kırmızı Fil Kafe" });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "Category", "Title" },
                values: new object[] { "Repair", "Repair Cafe: Bisiklet Tamir Günü" });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "Category", "Location", "Title" },
                values: new object[] { "Repair", "Kırmızı Fil Kafe", "Repair Cafe: Küçük Ev Aletleri" });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 7,
                column: "Location",
                value: "Kırmızı Fil Kafe");

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 8,
                column: "Location",
                value: "Kırmızı Fil Kafe");

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 9,
                column: "Location",
                value: "Kırmızı Fil Kafe");

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 10,
                column: "Location",
                value: "Kırmızı Fil Kafe");

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 3,
                column: "Location",
                value: "Kırmızı Fil Kafe");
        }
    }
}
