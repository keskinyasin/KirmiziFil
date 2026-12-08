/* ==========================================
   PANEL BİLDİRİMLERİ
   Her panel sayfasında service worker'ı kaydeder.
   Bildirimler sayfasında: aç / kapat / test ve bu cihazın durumu.
========================================== */

(function () {
    "use strict";

    if (!("serviceWorker" in navigator)) {
        return;
    }

    var registration = navigator.serviceWorker.register("/admin/sw.js", { scope: "/admin/" });

    var box = document.querySelector("[data-push]");
    if (!box) {
        return;
    }

    var publicKey = box.getAttribute("data-public-key");
    var tokenInput = box.querySelector('input[name="__RequestVerificationToken"]');
    var token = tokenInput ? tokenInput.value : "";

    var statusEl = box.querySelector("[data-push-status]");
    var enableBtn = box.querySelector("[data-push-enable]");
    var disableBtn = box.querySelector("[data-push-disable]");
    var testBtn = box.querySelector("[data-push-test]");
    var iosHelp = box.querySelector("[data-push-ios]");
    var deniedHelp = box.querySelector("[data-push-denied]");

    var isIos = /iPhone|iPad|iPod/.test(navigator.userAgent);
    var isStandalone = window.matchMedia("(display-mode: standalone)").matches || navigator.standalone === true;
    var supported = "PushManager" in window && "Notification" in window;

    function show(el, visible) {
        if (el) {
            el.hidden = !visible;
        }
    }

    function setStatus(text) {
        statusEl.textContent = text;
    }

    function keyToBytes(base64) {
        var padding = "=".repeat((4 - (base64.length % 4)) % 4);
        var raw = atob((base64 + padding).replace(/-/g, "+").replace(/_/g, "/"));
        var bytes = new Uint8Array(raw.length);
        for (var i = 0; i < raw.length; i++) {
            bytes[i] = raw.charCodeAt(i);
        }
        return bytes;
    }

    function sameKey(buffer, bytes) {
        if (!buffer) {
            return true; // tarayıcı söylemiyorsa sorun yok say
        }
        var a = new Uint8Array(buffer);
        if (a.length !== bytes.length) {
            return false;
        }
        for (var i = 0; i < a.length; i++) {
            if (a[i] !== bytes[i]) {
                return false;
            }
        }
        return true;
    }

    function post(url, body) {
        return fetch(url, {
            method: "POST",
            credentials: "same-origin",
            headers: {
                "Content-Type": "application/json",
                "RequestVerificationToken": token
            },
            body: JSON.stringify(body || {})
        }).then(function (response) {
            if (!response.ok) {
                throw new Error("HTTP " + response.status);
            }
            return response.json();
        });
    }

    function save(subscription) {
        var json = subscription.toJSON();
        return post("/admin/bildirimler/abone", {
            endpoint: json.endpoint,
            p256dh: json.keys && json.keys.p256dh,
            auth: json.keys && json.keys.auth,
            userAgent: navigator.userAgent
        });
    }

    function markThisDevice(endpoint) {
        document.querySelectorAll("[data-device-endpoint]").forEach(function (row) {
            show(row.querySelector("[data-this-device]"), row.getAttribute("data-device-endpoint") === endpoint);
        });
    }

    function render(subscription) {
        var permission = Notification.permission;

        show(deniedHelp, permission === "denied");
        show(enableBtn, !subscription && permission !== "denied");
        show(disableBtn, !!subscription);
        show(testBtn, !!subscription);

        if (permission === "denied") {
            setStatus("Bildirimler bu tarayıcıda engellenmiş.");
        } else if (subscription) {
            setStatus("✓ Bu cihazda bildirimler açık.");
        } else {
            setStatus("Bu cihazda bildirimler kapalı.");
        }

        markThisDevice(subscription ? subscription.endpoint : null);
    }

    if (!supported) {
        if (isIos && !isStandalone) {
            setStatus("iPhone'da bildirim için paneli ana ekrana eklemen gerekiyor.");
            show(iosHelp, true);
        } else {
            setStatus("Bu tarayıcı anlık bildirimleri desteklemiyor. Chrome, Edge, Firefox ya da Safari'nin güncel sürümünü dene.");
        }
        return;
    }

    var keyBytes = keyToBytes(publicKey);

    function current() {
        return registration.then(function (reg) {
            return reg.pushManager.getSubscription().then(function (subscription) {
                // Sunucu anahtarı değiştiyse eski abonelik çalışmaz: kaldırıp yenisini iste.
                if (subscription && !sameKey(subscription.options && subscription.options.applicationServerKey, keyBytes)) {
                    return subscription.unsubscribe().then(function () { return null; });
                }
                return subscription;
            });
        });
    }

    function enable() {
        enableBtn.disabled = true;
        setStatus("İzin isteniyor…");

        Notification.requestPermission().then(function (permission) {
            if (permission !== "granted") {
                render(null);
                return null;
            }

            return registration.then(function (reg) {
                return reg.pushManager.subscribe({ userVisibleOnly: true, applicationServerKey: keyBytes });
            }).then(function (subscription) {
                return save(subscription).then(function (result) {
                    if (!result.ok) {
                        throw new Error(result.error || "Kaydedilemedi");
                    }
                    location.reload();
                });
            });
        }).catch(function (error) {
            setStatus("Bildirimler açılamadı: " + error.message);
        }).finally(function () {
            enableBtn.disabled = false;
        });
    }

    function disable() {
        disableBtn.disabled = true;

        current().then(function (subscription) {
            if (!subscription) {
                return null;
            }
            var endpoint = subscription.endpoint;
            return subscription.unsubscribe().then(function () {
                return post("/admin/bildirimler/iptal", { endpoint: endpoint });
            });
        }).then(function () {
            location.reload();
        }).catch(function (error) {
            setStatus("Kapatılamadı: " + error.message);
            disableBtn.disabled = false;
        });
    }

    function test() {
        testBtn.disabled = true;
        setStatus("Gönderiliyor…");

        post("/admin/bildirimler/test").then(function (result) {
            setStatus(result.ok
                ? "✓ Test bildirimi " + result.sent + " cihaza gönderildi. Birkaç saniye içinde gelmeli."
                : "Bildirim gönderilemedi. Bildirimleri kapatıp yeniden açmayı dene.");
        }).catch(function (error) {
            setStatus("Gönderilemedi: " + error.message);
        }).finally(function () {
            testBtn.disabled = false;
        });
    }

    enableBtn.addEventListener("click", enable);
    disableBtn.addEventListener("click", disable);
    testBtn.addEventListener("click", test);

    current().then(function (subscription) {
        render(subscription);

        // Sunucudaki kaydı tazele (başka kullanıcıyla giriş, silinmiş kayıt…)
        if (subscription) {
            save(subscription).catch(function () { /* sessizce geç */ });
        }
    }).catch(function () {
        setStatus("Bildirim durumu okunamadı.");
    });
})();
