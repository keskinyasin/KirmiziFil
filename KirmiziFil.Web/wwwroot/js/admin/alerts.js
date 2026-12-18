/* ==========================================
   PANEL UYARILARI (tüm panel sayfaları)
   Kaydedilemeyen formlar, alan hataları, hata bildirimleri ve kaydetmeyi durduran takvim çakışması
   sayfa açılınca ekranın ortasında bir pencerede listelenir; maddeye basınca ilgili alana gidilir.
   Başarılı işlem bildirimleri sağ üstte birkaç saniye görünen küçük bir kutuda gösterilir.
========================================== */

(function () {
    "use strict";

    var main = document.querySelector(".admin-main") || document.body;

    function text(el) {
        return (el.textContent || "").replace(/\s+/g, " ").trim();
    }

    function cssId(name) {
        return name.replace(/[.\[\]]/g, "_");
    }

    // Hatanın ait olduğu alan: data-valmsg-for="Form.Title" → #Form_Title ya da [name="Form.Title"]
    function fieldFor(span) {
        var name = span.getAttribute("data-valmsg-for");

        if (name) {
            var byId = document.getElementById(cssId(name));
            if (byId) return byId;

            var byName = document.querySelector('[name="' + name + '"]');
            if (byName) return byName;
        }

        var group = span.closest(".form__group, .admin-field, .form__row, label");
        return group ? group.querySelector("input:not([type=hidden]), select, textarea") : null;
    }

    function labelFor(field, span) {
        if (field && field.id) {
            var label = document.querySelector('label[for="' + field.id + '"]');
            if (label) return text(label).replace(/\s*\*$/, "");
        }

        var group = (field || span).closest(".form__group, .admin-field");
        var anyLabel = group ? group.querySelector(".form__label, label") : null;
        return anyLabel ? text(anyLabel).replace(/\s*\*$/, "") : "";
    }

    // ---------- Toplama ----------

    var problems = [];
    var seen = {};

    // Aynı mesaj iki kez listelenmesin (özet alan hatasını tekrarlayabilir)
    function add(message, target, label) {
        if (!message || seen[message]) return;
        seen[message] = true;
        problems.push({ message: message, target: target, label: label });
    }

    // Alan hataları (önce: alana gidilebilsin)
    main.querySelectorAll(".field-validation-error, [data-valmsg-for]").forEach(function (span) {
        var message = text(span);
        if (!message) return;

        var field = fieldFor(span);
        add(message, field || span, labelFor(field, span));
    });

    // Sayfanın üstündeki genel hatalar (ModelState "")
    main.querySelectorAll(".validation-summary-errors li").forEach(function (li) {
        add(text(li), li.closest(".validation-summary-errors"), null);
    });

    // Hata bildirimi (yönlendirmeden sonra)
    // Yalnızca işlemden sonra gelen bildirim (_Flash); sayfadaki kalıcı uyarılar (ör. "Bu atölye iptal edildi") değil
    var errorFlash = main.querySelector("[data-flash].form-alert--error");
    if (errorFlash) {
        add(text(errorFlash), errorFlash, null);
    }

    var conflict = main.querySelector(".admin-conflicts.is-blocking");

    // ---------- Başarı bildirimi: küçük kutu ----------

    var successFlash = main.querySelector("[data-flash].form-alert--success");

    if (successFlash && text(successFlash)) {
        var toast = document.createElement("div");
        toast.className = "admin-toast";
        toast.setAttribute("role", "status");
        toast.innerHTML = '<span class="admin-toast__icon" aria-hidden="true">✓</span><span class="admin-toast__text"></span>' +
            '<button type="button" class="admin-toast__close" aria-label="Kapat">×</button>';
        toast.querySelector(".admin-toast__text").textContent = text(successFlash);
        document.body.appendChild(toast);
        successFlash.hidden = true;

        var hide = function () {
            toast.classList.add("is-hiding");
            setTimeout(function () { toast.remove(); }, 300);
        };

        toast.querySelector(".admin-toast__close").addEventListener("click", hide);
        setTimeout(hide, 5000);
    }

    if (problems.length === 0 && !conflict) {
        return;
    }

    // ---------- Pencere ----------

    var dialog = document.createElement("dialog");
    dialog.className = "admin-alert";
    dialog.setAttribute("aria-labelledby", "admin-alert-title");

    var title = conflict && problems.length === 0
        ? "Kaydedilmedi: takvimde çakışma var"
        : problems.length === 1 ? "Kaydedilmedi: bir şeyi düzeltmen gerekiyor" : "Kaydedilmedi: " + problems.length + " şeyi düzeltmen gerekiyor";

    if (errorFlash && problems.length === 1 && !main.querySelector(".validation-summary-errors li, .field-validation-error")) {
        title = "Dikkat";
    }

    dialog.innerHTML =
        '<div class="admin-alert__head"><span class="admin-alert__icon" aria-hidden="true">!</span>' +
        '<h2 class="admin-alert__title" id="admin-alert-title"></h2></div>' +
        '<ul class="admin-alert__list"></ul>' +
        '<div class="admin-alert__conflict" hidden></div>' +
        '<div class="admin-alert__actions"></div>';

    dialog.querySelector(".admin-alert__title").textContent = title;

    var list = dialog.querySelector(".admin-alert__list");

    function goTo(target) {
        if (!target) return;

        // Kapalı bölümdeyse (ör. English) aç
        var details = target.closest("details");
        if (details && !details.open) details.open = true;

        target.scrollIntoView({ block: "center", behavior: "smooth" });

        var flag = target.closest(".form__group, .admin-field, .admin-session, .admin-conflicts") || target;
        flag.classList.add("is-flagged");
        setTimeout(function () { flag.classList.remove("is-flagged"); }, 3500);

        if (target.matches("input, select, textarea")) {
            setTimeout(function () { target.focus({ preventScroll: true }); }, 350);
        }
    }

    function close() {
        if (dialog.open) dialog.close();
    }

    problems.forEach(function (p) {
        var li = document.createElement("li");
        var button = document.createElement("button");
        button.type = "button";
        button.className = "admin-alert__item";

        if (p.label) {
            var strong = document.createElement("strong");
            strong.textContent = p.label + ": ";
            button.appendChild(strong);
        }

        button.appendChild(document.createTextNode(p.message));
        button.addEventListener("click", function () {
            close();
            goTo(p.target);
        });

        li.appendChild(button);
        list.appendChild(li);
    });

    if (problems.length === 0) {
        list.hidden = true;
    }

    var actions = dialog.querySelector(".admin-alert__actions");

    function action(label, className, handler) {
        var b = document.createElement("button");
        b.type = "button";
        b.className = "btn btn--sm " + className;
        b.textContent = label;
        b.addEventListener("click", handler);
        actions.appendChild(b);
        return b;
    }

    if (conflict) {
        var box = dialog.querySelector(".admin-alert__conflict");
        box.hidden = false;

        var intro = document.createElement("p");
        intro.textContent = "Aynı saatte başka buluşma var. Farklı katlardaysanız sorun değil; değilse tarihleri değiştir.";
        box.appendChild(intro);

        var items = document.createElement("ul");
        conflict.querySelectorAll(".admin-conflicts__list li").forEach(function (li) {
            var item = document.createElement("li");
            item.textContent = text(li);
            items.appendChild(item);
        });
        box.appendChild(items);

        var save = conflict.querySelector("[data-conflict-save]");

        if (save && problems.length === 0) {
            action("Yine de kaydet", "btn--primary", function () {
                close();
                save.click();
            });
        }

        action("Tarihleri değiştir", "btn--outline", function () {
            close();
            goTo(main.querySelector("[data-sessions], [data-session-start]") || conflict);
        });
    } else {
        var first = problems[0];
        action(first.label || first.target !== errorFlash ? "Düzeltmeye git" : "Tamam", "btn--primary", function () {
            close();
            if (first.target !== errorFlash) goTo(first.target);
        });
    }

    if (problems.length > 0 && !conflict) {
        action("Kapat", "btn--text", close);
    } else if (conflict) {
        action("Kapat", "btn--text", close);
    }

    // Pencerenin dışına tıklayınca kapansın
    dialog.addEventListener("click", function (e) {
        if (e.target === dialog) close();
    });

    document.body.appendChild(dialog);

    if (typeof dialog.showModal === "function") {
        dialog.showModal();
        var primary = actions.querySelector(".btn--primary");
        if (primary) primary.focus();
    } else {
        // Çok eski tarayıcı: pencere yerine sayfanın üstündeki uyarılar kalır
        dialog.remove();
    }
})();
