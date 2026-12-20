/*
   Formlardaki "Türkçeden çevir" düğmesi ([data-translate]).
   Eşleşmeler: İngilizce alanda data-translate-from="#TürkçeAlanınId"; ders satırlarında [data-session-topic] → [data-session-topic-en].
   HTML içerik (blog): alanda data-translate-html. Dolu İngilizce alanların üzerine yazmadan önce sorar.
   Senkron: bir Türkçe alan değişince (alandan çıkınca) İngilizcesi, İngilizce alan değişince Türkçesi yeniden çevrilir.
   Blog içeriği (Quill): biri düzenlendikten birkaç saniye sonra diğeri de güncellenir.
   Kaydederken sunucu da eşitler (Translation/EnglishSync).
*/
(function () {
    "use strict";

    // Blog içeriği Quill editöründe: kapsayıcı div'den editör bulunur
    function editorOf(el) {
        return window.Quill && window.Quill.find ? window.Quill.find(el) : null;
    }

    function read(el) {
        if (!el) return "";
        var quill = editorOf(el);
        if (quill && quill.getSemanticHTML) {
            return quill.getText().trim() === "" && !quill.root.querySelector("img") ? "" : quill.getSemanticHTML().replace(/&nbsp;/g, " ");
        }
        return el.isContentEditable ? el.innerHTML : (el.value || "");
    }

    function write(el, text) {
        var quill = editorOf(el);
        if (quill && quill.clipboard) {
            quill.setContents([], "silent");
            quill.clipboard.dangerouslyPasteHTML(0, text, "user");
            return;
        }
        if (el.isContentEditable) {
            el.innerHTML = text;
        } else if (el instanceof HTMLInputElement) {
            // Tek satırlık kutu: satır başları boşluk olsun (yoksa kelimeler bitişir)
            el.value = String(text).replace(/\s*\r?\n\s*/g, " ");
        } else {
            el.value = text;
        }
        el.dispatchEvent(new Event("input", { bubbles: true }));
        el.dispatchEvent(new Event("change", { bubbles: true }));
    }

    function isEmpty(el) {
        return read(el).replace(/<[^>]*>/g, "").trim() === "";
    }

    function token(form) {
        var input = form.querySelector("input[name=__RequestVerificationToken]") || document.querySelector("input[name=__RequestVerificationToken]");
        return input ? input.value : "";
    }

    function send(form, texts, html) {
        return fetch("/admin/ceviri", {
            method: "POST",
            headers: { "Content-Type": "application/json", "RequestVerificationToken": token(form) },
            body: JSON.stringify({ texts: texts, html: html })
        }).then(function (r) {
            if (!r.ok && r.status !== 200) throw new Error("HTTP " + r.status);
            return r.json();
        }).then(function (data) {
            if (data.error) throw new Error(data.error);
            return data.texts || [];
        });
    }

    document.addEventListener("click", function (e) {
        var button = e.target.closest("[data-translate]");
        if (!button) return;

        var form = button.closest("form");
        var status = (button.parentNode && button.parentNode.querySelector("[data-translate-status]")) || { textContent: "" };
        if (!form) return;

        var pairs = [];

        form.querySelectorAll("[data-translate-from]").forEach(function (target) {
            var source = form.querySelector(target.getAttribute("data-translate-from"));
            if (source) pairs.push({ source: source, target: target, html: target.hasAttribute("data-translate-html") });
        });

        form.querySelectorAll("[data-session-row]").forEach(function (row) {
            var source = row.querySelector("[data-session-topic]");
            var target = row.querySelector("[data-session-topic-en]");
            if (source && target) pairs.push({ source: source, target: target, html: false });
        });

        pairs = pairs.filter(function (p) { return !isEmpty(p.source); });

        if (pairs.length === 0) {
            status.textContent = "Çevrilecek Türkçe metin yok.";
            return;
        }

        var filled = pairs.filter(function (p) { return !isEmpty(p.target); });

        if (filled.length > 0 && !window.confirm(filled.length + " İngilizce alan zaten dolu. Bunların da üzerine yazılsın mı?\n\nTamam: hepsini çevir · İptal: yalnızca boş alanları çevir")) {
            pairs = pairs.filter(function (p) { return isEmpty(p.target); });
        }

        if (pairs.length === 0) {
            status.textContent = "Boş İngilizce alan yok.";
            return;
        }

        var plain = pairs.filter(function (p) { return !p.html; });
        var rich = pairs.filter(function (p) { return p.html; });

        button.disabled = true;
        status.textContent = "Çevriliyor…";

        var jobs = [];
        if (plain.length) jobs.push(send(form, plain.map(function (p) { return read(p.source); }), false).then(function (texts) {
            plain.forEach(function (p, i) { if (texts[i] !== undefined) write(p.target, texts[i]); });
        }));
        if (rich.length) jobs.push(send(form, rich.map(function (p) { return read(p.source); }), true).then(function (texts) {
            rich.forEach(function (p, i) { if (texts[i] !== undefined) write(p.target, texts[i]); });
        }));

        Promise.all(jobs).then(function () {
            // Düğmeyle çevrilenler de "otomatik" sayılır: Türkçe değişirse güncellenir
            plain.forEach(function (p) { p.target.setAttribute("data-auto-from", read(p.source)); });
            status.textContent = "✓ Çevrildi. Kontrol edip kaydetmeyi unutma.";
            var details = button.closest("details");
            if (details) details.open = true;
        }).catch(function (error) {
            status.textContent = error && error.message ? error.message : "Çeviri yapılamadı.";
        }).then(function () {
            button.disabled = false;
        });
    });
    // ---------- Otomatik çeviri (tek alan) ----------

    function targetFor(source, form) {
        var row = source.closest("[data-session-row]");

        if (row && source.matches("[data-session-topic]")) {
            return row.querySelector("[data-session-topic-en]");
        }

        if (!source.id) {
            return null;
        }

        var target = form.querySelector('[data-translate-from="#' + source.id + '"]');
        return target && !target.hasAttribute("data-translate-html") ? target : null;
    }

    function statusOf(form) {
        return form.querySelector("[data-translate-status]") || { textContent: "" };
    }

    // Türkçe → İngilizce ya da İngilizce → Türkçe: karşı alan
    function counterpart(field, form) {
        var row = field.closest("[data-session-row]");

        if (row && field.matches("[data-session-topic]")) {
            return { other: row.querySelector("[data-session-topic-en]"), to: "en" };
        }

        if (row && field.matches("[data-session-topic-en]")) {
            return { other: row.querySelector("[data-session-topic]"), to: "tr" };
        }

        if (field.hasAttribute("data-translate-from")) {
            if (field.hasAttribute("data-translate-html")) return null;
            return { other: form.querySelector(field.getAttribute("data-translate-from")), to: "tr" };
        }

        var target = targetFor(field, form);
        return target ? { other: target, to: "en" } : null;
    }

    function sendTo(form, texts, to) {
        if (to === "en") return send(form, texts, false);

        return fetch("/admin/ceviri", {
            method: "POST",
            headers: { "Content-Type": "application/json", "RequestVerificationToken": token(form) },
            body: JSON.stringify({ texts: texts, html: false, to: "tr" })
        }).then(function (r) {
            if (!r.ok) throw new Error("HTTP " + r.status);
            return r.json();
        }).then(function (data) {
            if (data.error) throw new Error(data.error);
            return data.texts || [];
        });
    }

    // Senkron: Türkçe değişince İngilizcesi, İngilizce değişince Türkçesi kendiliğinden güncellenir.
    // Kaydederken sunucu da aynısını yapar (çeviri yetişmeden kaydedilse bile).
    document.addEventListener("change", function (e) {
        var field = e.target;

        // Yalnız kullanıcının değişikliği (çevirinin yazdığı değer yeniden çevrilmez: döngü olmasın)
        if (!e.isTrusted || !(field instanceof HTMLInputElement || field instanceof HTMLTextAreaElement)) {
            return;
        }

        var form = field.closest("form");

        // Yalnızca English bölümü olan formlarda
        if (!form || !form.querySelector("[data-translate]")) {
            return;
        }

        var pair = counterpart(field, form);

        if (!pair || !pair.other || isEmpty(field)) {
            return;
        }

        var text = read(field);

        // Aynı metin zaten çevrildiyse tekrar gönderme
        if (field.getAttribute("data-synced") === text) {
            return;
        }

        var status = statusOf(form);

        sendTo(form, [text], pair.to).then(function (texts) {
            // Bu arada metin yine değiştiyse bırak (yeni değişiklik kendi çevirisini yapar)
            if (texts[0] === undefined || read(field) !== text) {
                return;
            }

            write(pair.other, texts[0]);
            field.setAttribute("data-synced", text);
            pair.other.setAttribute("data-synced", read(pair.other));
            status.textContent = pair.to === "en" ? "✓ İngilizcesi otomatik güncellendi." : "✓ Türkçesi otomatik güncellendi.";
        }).catch(function () {
            // Çeviri servisi yoksa ya da hata verdiyse sessizce geç; "Türkçeden çevir" düğmesi hatayı gösterir
        });
    });

    // ---------- Listeden seçilen alanlar (örn. seviye): İngilizcesi seçime göre gösterilir ----------

    document.querySelectorAll("[data-en-choice]").forEach(function (box) {
        var select = document.querySelector(box.getAttribute("data-en-choice"));
        var map = {};
        try { map = JSON.parse(box.getAttribute("data-en-map") || "{}"); } catch (e) { /* boş kalır */ }

        if (!select) return;

        function sync() { box.value = map[select.value] || ""; }
        select.addEventListener("change", sync);
        sync();
    });

    // ---------- Blog içeriği (Quill): Türkçe içerik değişince İngilizce içerik de güncellenir ----------

    var RICH_DELAY = 4000;

    function setupRich(target) {
        var source = document.querySelector(target.getAttribute("data-translate-from"));
        var form = target.closest("form");
        var sourceQuill = source && editorOf(source);
        var targetQuill = editorOf(target);

        if (!form || !sourceQuill || !targetQuill || target.hasAttribute("data-rich-ready")) {
            return !!target.hasAttribute("data-rich-ready");
        }

        target.setAttribute("data-rich-ready", "");

        var writing = false;

        // Türkçe içerik değişince İngilizcesi, İngilizce değişince Türkçesi (birkaç saniye sonra)
        function link(fromEl, fromQuill, toEl, to) {
            var timer = null;
            var lastSent = null;

            fromQuill.on("text-change", function (delta, old, origin) {
                if (origin !== "user" || writing) {
                    return;
                }

                clearTimeout(timer);
                timer = setTimeout(function () {
                    var html = read(fromEl);

                    if (html === lastSent || isEmpty(fromEl)) {
                        return;
                    }

                    lastSent = html;
                    fetch("/admin/ceviri", {
                        method: "POST",
                        headers: { "Content-Type": "application/json", "RequestVerificationToken": token(form) },
                        body: JSON.stringify({ texts: [html], html: true, to: to })
                    }).then(function (r) {
                        if (!r.ok) throw new Error("HTTP " + r.status);
                        return r.json();
                    }).then(function (data) {
                        var texts = data.texts || [];

                        if (data.error || texts[0] === undefined || read(fromEl) !== html) {
                            return;
                        }

                        writing = true;
                        try {
                            write(toEl, texts[0]);
                        } finally {
                            writing = false;
                        }
                        statusOf(form).textContent = to === "en" ? "✓ İngilizce içerik otomatik güncellendi." : "✓ Türkçe içerik otomatik güncellendi.";
                    }).catch(function () { lastSent = null; });
                }, RICH_DELAY);
            });
        }

        link(source, sourceQuill, target, "en");
        link(target, targetQuill, source, "tr");
        return true;
    }

    // Editörler blog-editor.js'te kurulur; hazır olana kadar kısa süre bekle
    function setupAllRich(tries) {
        var pending = false;

        document.querySelectorAll("[data-translate-html][data-translate-from]").forEach(function (target) {
            if (!setupRich(target)) pending = true;
        });

        if (pending && tries > 0) {
            setTimeout(function () { setupAllRich(tries - 1); }, 300);
        }
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", function () { setupAllRich(20); });
    } else {
        setupAllRich(20);
    }

})();
