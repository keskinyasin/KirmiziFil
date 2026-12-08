/* ==========================================
   PANEL – TELEFON MENÜSÜ
   Alt çubuktaki "Menü" yan menüyü, "Yeni" ise ekleme listesini açar.
========================================== */

(function () {
    "use strict";

    var menu = document.querySelector("[data-admin-menu]");
    var sheet = document.querySelector("[data-admin-newsheet]");
    var backdrop = document.querySelector("[data-admin-backdrop]");
    var openMenuBtn = document.querySelector("[data-admin-menu-open]");
    var newBtn = document.querySelector("[data-admin-new]");

    function closeAll() {
        document.body.classList.remove("is-admin-menu-open");
        if (sheet) {
            sheet.hidden = true;
        }
        if (backdrop) {
            backdrop.hidden = true;
        }
        if (openMenuBtn) {
            openMenuBtn.setAttribute("aria-expanded", "false");
        }
        if (newBtn) {
            newBtn.setAttribute("aria-expanded", "false");
        }
    }

    function openMenu() {
        closeAll();
        document.body.classList.add("is-admin-menu-open");
        backdrop.hidden = false;
        openMenuBtn.setAttribute("aria-expanded", "true");
        var first = menu.querySelector("a, button");
        if (first) {
            first.focus();
        }
    }

    function toggleSheet() {
        var willOpen = sheet.hidden;
        closeAll();
        if (willOpen) {
            sheet.hidden = false;
            backdrop.hidden = false;
            newBtn.setAttribute("aria-expanded", "true");
        }
    }

    if (openMenuBtn && menu && backdrop) {
        openMenuBtn.addEventListener("click", openMenu);
    }

    if (newBtn && sheet && backdrop) {
        newBtn.addEventListener("click", toggleSheet);
    }

    document.querySelectorAll("[data-admin-menu-close], [data-admin-backdrop]").forEach(function (el) {
        el.addEventListener("click", closeAll);
    });

    document.addEventListener("keydown", function (e) {
        if (e.key === "Escape") {
            closeAll();
        }
    });

    // Geniş ekrana geçilirse açık kalmasın
    window.matchMedia("(min-width: 992px)").addEventListener("change", closeAll);
})();
