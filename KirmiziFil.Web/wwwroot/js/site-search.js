/* Site içi arama: navbardaki büyüteç /ara sayfasını açar.
   Kısayol: "/" ya da Ctrl+K → arama sayfası (arama sayfasındaysan kutuya odaklanır). */
(function () {
    "use strict";

    function isTyping(target) {
        return target instanceof Element && (target.closest("input, textarea, select, [contenteditable='true']") !== null);
    }

    document.addEventListener("keydown", function (e) {
        var slash = e.key === "/" && !e.ctrlKey && !e.metaKey && !e.altKey;
        var ctrlK = (e.ctrlKey || e.metaKey) && (e.key === "k" || e.key === "K");

        if (!slash && !ctrlK) return;
        if (slash && isTyping(e.target)) return;

        e.preventDefault();

        var pageInput = document.getElementById("search-page-q");
        if (pageInput) {
            pageInput.focus();
            pageInput.select();
        } else {
            window.location.href = "/ara";
        }
    });
})();
