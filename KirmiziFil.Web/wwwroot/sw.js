/* ==========================================
   KIRMIZI FİL – SERVICE WORKER (ZİYARETÇİ)
   Siteyi telefona "uygulama" olarak yüklenebilir yapar ve hatırlatma bildirimlerini gösterir.
   Sayfaları önbelleğe almaz (içerik hep güncel kalsın).
   Yönetim paneli kendi service worker'ını kullanır (/admin/sw.js, kapsam /admin/).
========================================== */

self.addEventListener("install", function () {
    self.skipWaiting();
});

self.addEventListener("activate", function (event) {
    event.waitUntil(self.clients.claim());
});

self.addEventListener("push", function (event) {
    var data = {};

    try {
        data = event.data ? event.data.json() : {};
    } catch (e) {
        data = { body: event.data ? event.data.text() : "" };
    }

    var options = {
        body: data.body || "",
        icon: "/icons/icon-192.png",
        badge: "/icons/badge-96.png",
        lang: "tr",
        data: { url: data.url || "/kayitlarim" }
    };

    if (data.tag) {
        options.tag = data.tag;
        options.renotify = true;
    }

    event.waitUntil(self.registration.showNotification(data.title || "Kırmızı Fil", options));
});

self.addEventListener("notificationclick", function (event) {
    event.notification.close();

    var target = new URL((event.notification.data && event.notification.data.url) || "/", self.location.origin).href;

    event.waitUntil(
        self.clients.matchAll({ type: "window", includeUncontrolled: true }).then(function (windows) {
            for (var i = 0; i < windows.length; i++) {
                var client = windows[i];

                // Panel pencereleri değil, sitenin açık bir penceresi varsa onu kullan
                if (client.url.indexOf(self.location.origin + "/admin") !== 0 && "focus" in client) {
                    return client.focus().then(function (focused) {
                        return focused && "navigate" in focused ? focused.navigate(target) : self.clients.openWindow(target);
                    }).catch(function () {
                        return self.clients.openWindow(target);
                    });
                }
            }

            return self.clients.openWindow(target);
        })
    );
});
