/* ==========================================
   ZİYARETÇİ UYGULAMASI VE HATIRLATMA BİLDİRİMLERİ
   • Her sayfada service worker'ı kaydeder (siteyi telefona yükleme ve bildirimler için).
   • [data-visitor-push] kutusu: bildirim izni ister, aboneliği sunucuya kaydeder.
     data-token: kayıt sonrası belirteç (yalnızca o kayıt); boşsa Kayıtlarım girişi kullanılır.
   • [data-install]: "Uygulamayı yükle" düğmesi (tarayıcı destekliyorsa).
========================================== */

(function () {
    "use strict";

    function T(text) { return window.kfT ? window.kfT(text) : text; }

    if (!("serviceWorker" in navigator) || location.pathname.indexOf("/admin") === 0) {
        return;
    }

    var registration = navigator.serviceWorker.register("/sw.js", { scope: "/" });

    // ---------------- Uygulamayı yükle ----------------

    var installBox = document.querySelector("[data-install]");
    var installEvent = null;

    window.addEventListener("beforeinstallprompt", function (e) {
        e.preventDefault();
        installEvent = e;
        if (installBox) {
            installBox.hidden = false;
        }
    });

    if (installBox) {
        installBox.querySelector("[data-install-button]").addEventListener("click", function () {
            if (!installEvent) {
                return;
            }
            installEvent.prompt();
            installEvent.userChoice.finally(function () {
                installEvent = null;
                installBox.hidden = true;
            });
        });
    }

    // ---------------- Hatırlatma bildirimleri ----------------

    var boxes = document.querySelectorAll("[data-visitor-push]");
    if (!boxes.length) {
        return;
    }

    var isIos = /iPhone|iPad|iPod/.test(navigator.userAgent) || (navigator.platform === "MacIntel" && navigator.maxTouchPoints > 1);
    var isStandalone = window.matchMedia("(display-mode: standalone)").matches || navigator.standalone === true;
    var supported = "PushManager" in window && "Notification" in window;

    function keyToBytes(base64) {
        var padding = "=".repeat((4 - (base64.length % 4)) % 4);
        var raw = atob((base64 + padding).replace(/-/g, "+").replace(/_/g, "/"));
        var bytes = new Uint8Array(raw.length);
        for (var i = 0; i < raw.length; i++) {
            bytes[i] = raw.charCodeAt(i);
        }
        return bytes;
    }

    boxes.forEach(function (box) {
        var token = box.getAttribute("data-token") || "";
        var publicKey = box.getAttribute("data-public-key");
        var tokenInput = box.querySelector('input[name="__RequestVerificationToken"]');
        var antiforgery = tokenInput ? tokenInput.value : "";
        var enableBtn = box.querySelector("[data-visitor-push-enable]");
        var disableBtn = box.querySelector("[data-visitor-push-disable]");
        var statusEl = box.querySelector("[data-visitor-push-status]");
        var iosHelp = box.querySelector("[data-visitor-push-ios]");
        // Kayıtlarım'da (belirteç yok) cihaz kapatılabilir; kayıt sonrasında yalnızca açma
        var canDisable = !token;

        function show(el, visible) {
            if (el) {
                el.hidden = !visible;
            }
        }

        function setStatus(text) {
            statusEl.textContent = text;
        }

        function post(url, body) {
            return fetch(url, {
                method: "POST",
                credentials: "same-origin",
                headers: { "Content-Type": "application/json", "RequestVerificationToken": antiforgery },
                body: JSON.stringify(body)
            }).then(function (response) {
                if (!response.ok) {
                    throw new Error("HTTP " + response.status);
                }
                return response.json();
            });
        }

        function save(subscription) {
            var json = subscription.toJSON();
            return post("/bildirim/abone", {
                endpoint: json.endpoint,
                p256dh: json.keys && json.keys.p256dh,
                auth: json.keys && json.keys.auth,
                userAgent: navigator.userAgent,
                token: token
            }).then(function (result) {
                if (!result.ok) {
                    throw new Error(result.error || "Kaydedilemedi");
                }
            });
        }

        function done() {
            show(enableBtn, false);
            show(disableBtn, canDisable);
            setStatus(T("✓ Hatırlatmalar bu cihaza bildirim olarak gelecek."));
        }

        box.hidden = false;

        if (!supported) {
            show(enableBtn, false);
            if (isIos && !isStandalone) {
                show(iosHelp, true);
            } else {
                setStatus(T("Bu tarayıcı bildirimleri desteklemiyor; hatırlatmalar e-postayla gelecek."));
            }
            return;
        }

        if (Notification.permission === "denied") {
            show(enableBtn, false);
            setStatus(T("Bu tarayıcıda bildirimler engellenmiş; hatırlatmalar e-postayla gelecek. İstersen tarayıcı ayarlarından izin verebilirsin."));
            return;
        }

        // Bu cihaz zaten abone ve izin verilmişse: sessizce bu kayda da bağla
        registration.then(function (reg) {
            return reg.pushManager.getSubscription();
        }).then(function (subscription) {
            if (subscription && Notification.permission === "granted") {
                return save(subscription).then(done);
            }
        }).catch(function () { /* düğme yine de çalışır */ });

        enableBtn.addEventListener("click", function () {
            enableBtn.disabled = true;
            setStatus(T("İzin isteniyor…"));

            Notification.requestPermission().then(function (permission) {
                if (permission !== "granted") {
                    throw new Error("denied");
                }
                return registration;
            }).then(function (reg) {
                return reg.pushManager.getSubscription().then(function (existing) {
                    return existing || reg.pushManager.subscribe({
                        userVisibleOnly: true,
                        applicationServerKey: keyToBytes(publicKey)
                    });
                });
            }).then(save).then(done).catch(function (error) {
                enableBtn.disabled = false;
                setStatus(error && error.message === "denied"
                    ? T("İzin verilmedi; hatırlatmalar e-postayla gelecek.")
                    : T("Bildirim açılamadı ({0}). Hatırlatmalar e-postayla gelecek.").replace("{0}", error && error.message));
            });
        });

        if (disableBtn) {
            disableBtn.addEventListener("click", function () {
                disableBtn.disabled = true;
                registration.then(function (reg) {
                    return reg.pushManager.getSubscription();
                }).then(function (subscription) {
                    if (!subscription) {
                        return;
                    }
                    return post("/bildirim/birak", { endpoint: subscription.endpoint }).then(function () {
                        return subscription.unsubscribe();
                    });
                }).then(function () {
                    disableBtn.disabled = false;
                    show(disableBtn, false);
                    show(enableBtn, true);
                    enableBtn.disabled = false;
                    setStatus(T("Bu cihazda bildirimler kapatıldı; hatırlatmalar e-postayla gelecek."));
                }).catch(function () {
                    disableBtn.disabled = false;
                    setStatus(T("Kapatılamadı, tekrar dene."));
                });
            });
        }
    });
})();
