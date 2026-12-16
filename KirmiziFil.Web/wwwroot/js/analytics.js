/* ==========================================
   ÇEREZSİZ İSTATİSTİK
   Sayfa görüntüleme ve data-track="…" ile işaretli öğelere tıklamaları
   /t/pv ve /t/c adreslerine bildirir. Kişisel veri ya da çerez kullanılmaz.
   Tarayıcıda "İzleme" (Do Not Track / GPC) açıksa hiçbir şey gönderilmez.
========================================== */

(function () {
    "use strict";

    if (navigator.doNotTrack === "1" || window.doNotTrack === "1" || navigator.globalPrivacyControl === true) {
        return;
    }

    // Gövde düz metin (text/plain) olarak gönderilir: bazı tarayıcılar sendBeacon'da
    // application/json'a izin vermiyor. Sunucu gövdeyi JSON olarak kendisi okur.
    function send(url, data) {
        var body = JSON.stringify(data);

        try {
            if (navigator.sendBeacon && navigator.sendBeacon(url, body)) {
                return;
            }
        } catch (e) {
            /* sendBeacon yoksa ya da reddettiyse fetch ile dene */
        }

        try {
            fetch(url, {
                method: "POST",
                body: body,
                headers: { "Content-Type": "text/plain;charset=UTF-8" },
                keepalive: true,
                credentials: "same-origin"
            });
        } catch (e) {
            /* İstatistik hatası sayfayı asla bozmamalı */
        }
    }

    // Düzenleyen sayfalarının adresinde gizli anahtar var: istatistiğe hiç gönderilmez
    if (window.location.pathname.indexOf("/duzenleyen") === 0) {
        return;
    }

    var params = new URLSearchParams(window.location.search);

    send("/t/pv", {
        path: window.location.pathname,
        referrer: document.referrer || null,
        utm: params.get("utm_source")
    });

    document.addEventListener("click", function (event) {
        var target = event.target instanceof Element ? event.target.closest("[data-track]") : null;

        if (!target) {
            return;
        }

        send("/t/c", {
            name: target.getAttribute("data-track"),
            path: window.location.pathname
        });
    }, { capture: true });
})();
