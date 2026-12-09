/* ==========================================
   TAKVİM (sitede /program, panelde /admin/takvim)
   Telefonda ay görünümünde bir güne dokununca altındaki listede yalnızca o gün görünür.
   JavaScript yoksa liste ayın bütün günlerini gösterir; gün bağlantıları o güne kaydırır.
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

        // Liste yalnızca görünür olduğunda (telefonda ay görünümü ya da liste görünümü) gün seçimi çalışır
        function agendaVisible() {
            return agenda.offsetParent !== null;
        }

        function select(date) {
            cal.querySelectorAll("[data-cal-day]").forEach(function (a) {
                a.classList.toggle("is-selected", a.getAttribute("data-cal-day") === date);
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

        cal.querySelectorAll("[data-cal-day]").forEach(function (link) {
            link.addEventListener("click", function (e) {
                if (!agendaVisible()) {
                    return; // bilgisayarda ay görünümü: etiketler zaten kutuda
                }
                e.preventDefault();
                select(link.getAttribute("data-cal-day"));
                agenda.scrollIntoView({ behavior: "smooth", block: "nearest" });
            });
        });

        if (showAll) {
            showAll.addEventListener("click", function () {
                select(null);
            });
        }
    });
})();
