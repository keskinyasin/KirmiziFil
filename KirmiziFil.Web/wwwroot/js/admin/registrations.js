/* ==========================================
   KAYITLAR – kapıda hızlı kullanım
   İsimle arama ve sayfa yenilenmeden yoklama (Geldi / Gelmedi).
========================================== */

(function () {
    "use strict";

    // ---------- Arama ----------

    var search = document.querySelector("[data-reg-search]");
    var empty = document.querySelector("[data-reg-search-empty]");
    var rows = Array.prototype.slice.call(document.querySelectorAll("[data-reg-row]"));

    function normalize(text) {
        return (text || "")
            .toLocaleLowerCase("tr-TR")
            .replace(/ı/g, "i").replace(/ğ/g, "g").replace(/ü/g, "u")
            .replace(/ş/g, "s").replace(/ö/g, "o").replace(/ç/g, "c")
            .replace(/\s+/g, " ")
            .trim();
    }

    rows.forEach(function (row) {
        row._search = normalize(row.getAttribute("data-search")) + " " + (row.getAttribute("data-search") || "").replace(/\D/g, "");
    });

    if (search) {
        search.addEventListener("input", function () {
            var q = normalize(search.value);
            var digits = search.value.replace(/\D/g, "");
            var shown = 0;

            rows.forEach(function (row) {
                var match = !q || row._search.indexOf(q) !== -1 || (digits.length >= 3 && row._search.indexOf(digits) !== -1);
                row.hidden = !match;
                if (match) {
                    shown++;
                }
            });

            if (empty) {
                empty.hidden = shown > 0;
            }
        });
    }

    // ---------- Yoklama: sayfa yenilenmeden ----------

    var counter = document.querySelector("[data-attended-count]");

    function updateCounter() {
        if (counter) {
            counter.textContent = document.querySelectorAll("[data-reg-table] .admin-attendance__btn.is-yes").length;
        }
    }

    document.querySelectorAll("[data-attendance]").forEach(function (form) {
        var buttons = form.querySelectorAll("button[name='attended']");
        var yes = buttons[0];
        var no = buttons[1];

        function apply(state) {
            yes.classList.toggle("is-yes", state === true);
            no.classList.toggle("is-no", state === false);
            yes.value = state === true ? "" : "true";
            no.value = state === false ? "" : "false";
        }

        form.addEventListener("submit", function (e) {
            if (!window.fetch || !e.submitter) {
                return; // eski tarayıcı: normal gönderim
            }

            e.preventDefault();

            var data = new FormData(form);
            data.set("attended", e.submitter.value);

            var next = e.submitter.value === "true" ? true : e.submitter.value === "false" ? false : null;
            var previous = yes.classList.contains("is-yes") ? true : no.classList.contains("is-no") ? false : null;

            apply(next); // hemen göster
            updateCounter();
            form.classList.add("is-saving");

            fetch(form.action, { method: "POST", body: data, credentials: "same-origin" })
                .then(function (response) {
                    if (!response.ok) {
                        throw new Error("HTTP " + response.status);
                    }
                })
                .catch(function () {
                    apply(previous);
                    updateCounter();
                    alert("Yoklama kaydedilemedi. İnternet bağlantını kontrol edip tekrar dene.");
                })
                .finally(function () {
                    form.classList.remove("is-saving");
                });
        });
    });
})();
