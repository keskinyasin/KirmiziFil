/* ==========================================
   TAKVİM (sitede /takvim, panelde /admin/takvim)
   Bir güne tıklayınca/dokununca altta o günün buluşmaları saat sırasıyla açılır
   (bilgisayarda ay görünümünde de). "Tüm ay" seçimi kaldırır.
   JavaScript yoksa: telefonda ve liste görünümünde ayın bütün günleri görünür.
========================================== */

(function () {
    "use strict";

    document.querySelectorAll("[data-calendar]").forEach(function (cal) {
        var agenda = cal.querySelector("[data-cal-agenda]");
        var head = cal.querySelector("[data-cal-agenda-head]");
        var title = cal.querySelector("[data-cal-agenda-title]");
        var showAll = cal.querySelector("[data-cal-show-all]");
        var empty = cal.querySelector("[data-cal-empty]");

        if (!agenda) {
            return;
        }

        function select(date) {
            cal.querySelectorAll("[data-cal-day]").forEach(function (a) {
                var match = a.getAttribute("data-cal-day") === date;
                a.classList.toggle("is-selected", match);
                a.closest(".cal__day").classList.toggle("is-selected", match);
            });

            var shown = null;
            agenda.querySelectorAll("[data-cal-date]").forEach(function (section) {
                var match = section.getAttribute("data-cal-date") === date;
                section.classList.toggle("is-selected", match);
                if (match) {
                    shown = section;
                }
            });

            agenda.classList.toggle("is-filtered", !!date);
            if (head) {
                head.hidden = !date;
            }
            if (empty) {
                empty.hidden = !!date;
            }
            if (title && shown) {
                title.textContent = shown.querySelector(".cal__agenda-date").textContent;
            }
        }

        function open(date) {
            select(date);
            agenda.scrollIntoView({ behavior: "smooth", block: "nearest" });
        }

        cal.querySelectorAll("[data-cal-day]").forEach(function (link) {
            var date = link.getAttribute("data-cal-day");
            var cell = link.closest(".cal__day");

            link.addEventListener("click", function (e) {
                e.preventDefault();
                open(date);
            });

            // Bilgisayarda kutunun boş yerine tıklamak da günü açar (etiketler ve + menüsü kendi işini yapar)
            if (cell) {
                cell.addEventListener("click", function (e) {
                    if (e.target.closest("a, summary, .cal__add")) {
                        return;
                    }
                    open(date);
                });
            }
        });

        if (showAll) {
            showAll.addEventListener("click", function () {
                select(null);
            });
        }
    });
})();

/* Bağlantıyı panoya kopyala (takvim aboneliği) */
(function () {
    "use strict";

    document.querySelectorAll("[data-copy-text]").forEach(function (button) {
        button.addEventListener("click", function () {
            var text = button.getAttribute("data-copy-text");
            var label = button.textContent;
            var done = function () {
                button.textContent = (window.kfT ? window.kfT("Kopyalandı ✓") : "Kopyalandı ✓");
                setTimeout(function () { button.textContent = label; }, 1600);
            };

            if (navigator.clipboard && window.isSecureContext) {
                navigator.clipboard.writeText(text).then(done, function () { window.prompt(window.kfT ? window.kfT("Bağlantıyı kopyala:") : "Bağlantıyı kopyala:", text); });
            } else {
                window.prompt(window.kfT ? window.kfT("Bağlantıyı kopyala:") : "Bağlantıyı kopyala:", text);
            }
        });
    });
})();
