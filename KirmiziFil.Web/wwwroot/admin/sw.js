/* ==========================================
   KIRMIZI FİL PANEL – SERVICE WORKER
   Anlık bildirimleri gösterir; dokununca ilgili panel sayfasını açar.
   Kapsam: /admin/ (yalnızca yönetim paneli)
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
        icon: "/admin/icon-192.png",
        badge: "/admin/badge-96.png",
        lang: "tr",
        data: { url: data.url || "/admin/" }
    };

    // Aynı içerik için gelen yeni bildirim eskisinin yerine geçer.
    if (data.tag) {
        options.tag = data.tag;
        options.renotify = true;
    }

    event.waitUntil(self.registration.showNotification(data.title || "Kırmızı Fil", options));
});

self.addEventListener("notificationclick", function (event) {
    event.notification.close();

    var target = new URL((event.notification.data && event.notification.data.url) || "/admin/", self.location.origin).href;

    event.waitUntil(
        self.clients.matchAll({ type: "window", includeUncontrolled: true }).then(function (windows) {
            for (var i = 0; i < windows.length; i++) {
                var client = windows[i];

                if (client.url.indexOf(self.location.origin + "/admin") === 0 && "focus" in client) {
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
