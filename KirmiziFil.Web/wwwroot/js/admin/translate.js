/*
   Formlardaki "Türkçeden çevir" düğmesi ([data-translate]).
   Eşleşmeler: İngilizce alanda data-translate-from="#TürkçeAlanınId"; ders satırlarında [data-session-topic] → [data-session-topic-en].
   HTML içerik (blog): alanda data-translate-html. Dolu İngilizce alanların üzerine yazmadan önce sorar.
   Otomatik: bir Türkçe alan değişince (alandan çıkınca) karşılığı boşsa ya da daha önce otomatik dolduysa
   yalnızca o alan çevrilir. Elle yazılmış ya da kayıtlı İngilizceye dokunulmaz (data-auto-from yoksa).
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

    document.addEventListener("change", function (e) {
        var source = e.target;

        if (!(source instanceof HTMLInputElement || source instanceof HTMLTextAreaElement) || source.hasAttribute("data-translate-from")) {
            return;
        }

        var form = source.closest("form");

        // Yalnızca English bölümü olan formlarda
        if (!form || !form.querySelector("[data-translate]")) {
            return;
        }

        var target = targetFor(source, form);

        if (!target || isEmpty(source)) {
            return;
        }

        var text = read(source);
        var auto = target.getAttribute("data-auto-from");

        // Elle yazılmış (ya da kayıtlı) İngilizce: dokunma. Aynı metin zaten çevrildiyse: tekrar gönderme.
        if ((!isEmpty(target) && auto === null) || auto === text) {
            return;
        }

        var status = statusOf(form);

        send(form, [text], false).then(function (texts) {
            var stillAuto = isEmpty(target) || target.getAttribute("data-auto-from") !== null;

            // Bu arada Türkçe yine değiştiyse ya da İngilizce elle yazıldıysa bırak
            if (texts[0] === undefined || !stillAuto || read(source) !== text) {
                return;
            }

            write(target, texts[0]);
            target.setAttribute("data-auto-from", text);
            status.textContent = "✓ İngilizcesi otomatik çevrildi.";
        }).catch(function () {
            // Çeviri servisi yoksa ya da hata verdiyse sessizce geç; "Türkçeden çevir" düğmesi hatayı gösterir
        });
    });

    // İngilizce kutuya elle yazılınca artık otomatik güncellenmez
    document.addEventListener("input", function (e) {
        var el = e.target;

        if (el instanceof Element && el.hasAttribute("data-auto-from") && e.isTrusted) {
            el.removeAttribute("data-auto-from");
        }
    });

})();
