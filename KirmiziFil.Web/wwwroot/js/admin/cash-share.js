/*
   "Excel'i paylaş": telefonun paylaşım menüsünü (WhatsApp, e-posta…) Excel dosyası ekli olarak açar.
   Dosya sayfa açılınca arka planda hazırlanır; Safari paylaşımı yalnızca dokunuşun hemen ardından izin verdiği için.
   Dosya paylaşımını desteklemeyen tarayıcıda (çoğu bilgisayar) düğme görünmez; "Excel" düğmesiyle indirilir.
*/
(function () {
    "use strict";

    var button = document.querySelector("[data-cash-share]");

    if (!button || !navigator.canShare || !navigator.share || typeof File === "undefined") {
        return;
    }

    var url = button.getAttribute("data-cash-share");
    var title = button.getAttribute("data-cash-share-title") || "Kasa";
    var label = button.textContent;
    var file = null;
    var loading = null;

    // Excel'in tür bilgisi bazı telefonlarda paylaşıma izin verilmeyebilir; denenecek sırayla
    var types = ["application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "application/octet-stream"];

    function fileName(response) {
        var header = response.headers.get("Content-Disposition") || "";
        var star = /filename\*=UTF-8''([^;]+)/i.exec(header);
        var plain = /filename="?([^";]+)"?/i.exec(header);
        return star ? decodeURIComponent(star[1]) : plain ? plain[1] : "kasa.xlsx";
    }

    function prepare() {
        if (!loading) {
            loading = fetch(url, { credentials: "same-origin" })
                .then(function (response) {
                    if (!response.ok) throw new Error("HTTP " + response.status);
                    var name = fileName(response);
                    return response.blob().then(function (blob) {
                        for (var i = 0; i < types.length; i++) {
                            var candidate = new File([blob], name, { type: types[i] });
                            if (navigator.canShare({ files: [candidate] })) {
                                return candidate;
                            }
                        }
                        return null;
                    });
                })
                .then(function (ready) {
                    file = ready;
                    button.hidden = !ready;
                    return ready;
                })
                .catch(function () {
                    button.hidden = true;
                    return null;
                });
        }

        return loading;
    }

    function share() {
        return navigator.share({ files: [file], title: title, text: title });
    }

    button.addEventListener("click", function () {
        if (file) {
            share().then(function () {
                button.textContent = label;
            }).catch(function (error) {
                if (error && error.name === "AbortError") return; // kullanıcı vazgeçti
                window.location.href = url; // paylaşılamadı: indir
            });
            return;
        }

        button.disabled = true;
        button.textContent = "Hazırlanıyor…";

        prepare().then(function (ready) {
            button.disabled = false;

            if (!ready) {
                window.location.href = url;
                return;
            }

            share().then(function () {
                button.textContent = label;
            }).catch(function (error) {
                // Safari: bekleme uzun sürdüyse yeni bir dokunuş ister
                button.textContent = error && error.name === "NotAllowedError" ? "Hazır, paylaşmak için dokun" : label;
            });
        });
    });

    prepare();
})();
