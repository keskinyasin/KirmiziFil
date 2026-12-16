// Sayfa Metinleri: seçili yazıyı kalın/italik yapan, bağlantı, ara başlık ve liste ekleyen küçük düğme çubuğu.
// Metin düz kalır (**kalın**, *italik*, [metin](/adres), ## başlık, - madde, 1. madde); site bunu biçimli gösterir.
(function () {
    "use strict";

    const toolbars = document.querySelectorAll("[data-text-tools]");
    if (!toolbars.length) return;

    // Geri al (Ctrl+Z) çalışsın diye mümkünse tarayıcının kendi ekleme komutunu kullan
    function replaceRange(area, start, end, text, selStart, selEnd) {
        area.focus();
        area.setSelectionRange(start, end);
        let done = false;
        try { done = document.execCommand("insertText", false, text); } catch { done = false; }
        if (!done || area.value.slice(start, start + text.length) !== text) {
            area.setRangeText(text, start, end, "end");
            area.dispatchEvent(new Event("input", { bubbles: true }));
        }
        area.setSelectionRange(start + selStart, start + selEnd);
    }

    function wrap(area, mark, placeholder) {
        let start = area.selectionStart, end = area.selectionEnd;
        let selected = area.value.slice(start, end);

        // Seçimin başındaki/sonundaki boşlukları işaretin dışında bırak
        while (selected.startsWith(" ")) { start++; selected = selected.slice(1); }
        while (selected.endsWith(" ") || selected.endsWith("\n")) { end--; selected = selected.slice(0, -1); }

        const v = area.value, m = mark.length;

        // Zaten işaretliyse kaldır
        if (selected.length > 2 * m && selected.startsWith(mark) && selected.endsWith(mark)
            && !(m === 1 && (selected.startsWith("**") || selected.endsWith("**")) && !(selected.startsWith("***")))) {
            const inner = selected.slice(m, -m);
            replaceRange(area, start, end, inner, 0, inner.length);
            return;
        }
        if (v.slice(start - m, start) === mark && v.slice(end, end + m) === mark
            && !(m === 1 && (v[start - 2] === "*" || v[end + 1] === "*"))) {
            replaceRange(area, start - m, end + m, selected, 0, selected.length);
            return;
        }

        const inner = selected || placeholder;
        replaceRange(area, start, end, mark + inner + mark, m, m + inner.length);
    }

    function link(area) {
        const start = area.selectionStart, end = area.selectionEnd;
        const selected = area.value.slice(start, end).trim();
        let url = window.prompt("Bağlantı adresi (site içi için /adres, dışarısı için https://...):", "https://");
        if (url === null) return;
        url = url.trim();
        if (!url || url === "https://") return;
        if (!/^(\/|https?:\/\/|mailto:)/i.test(url)) {
            url = url.includes("@") && !url.includes("/") ? "mailto:" + url : "https://" + url;
        }
        const label = selected || window.prompt("Bağlantıda görünecek yazı:", "") || url;
        const text = "[" + label + "](" + url + ")";
        replaceRange(area, start, end, text, 1, 1 + label.length);
    }

    // Seçili satırları (ya da imlecin olduğu satırı) blok olarak dönüştürür; blok boş satırlarla ayrılır
    function block(area, kind) {
        const v = area.value;
        let start = v.lastIndexOf("\n", area.selectionStart - 1) + 1;
        let end = v.indexOf("\n", area.selectionEnd === area.selectionStart ? area.selectionEnd : area.selectionEnd - 1);
        if (end === -1) end = v.length;

        const clean = l => l.replace(/^(#{2}\s+|[-•]\s+|\d+[.)]\s+)/, "");
        let lines = v.slice(start, end).split("\n").map(l => l.trim()).filter(l => l.length);
        if (!lines.length) lines = [kind === "heading" ? "Ara başlık" : "Madde"];

        let body;
        if (kind === "heading") {
            body = "## " + lines.map(clean).join(" ");
        } else if (kind === "bullet") {
            const already = lines.every(l => /^-\s+/.test(l));
            body = lines.map(l => already ? clean(l) : "- " + clean(l)).join("\n");
        } else {
            const already = lines.every(l => /^\d+[.)]\s+/.test(l));
            body = lines.map((l, i) => already ? clean(l) : (i + 1) + ". " + clean(l)).join("\n");
        }

        const before = v.slice(0, start), after = v.slice(end);
        const pre = !before.length || before.endsWith("\n\n") ? "" : before.endsWith("\n") ? "\n" : "\n\n";
        const post = !after.length || after.startsWith("\n\n") ? "" : after.startsWith("\n") ? "\n" : "\n\n";
        const text = pre + body + post;
        replaceRange(area, start, end, text, pre.length, pre.length + body.length);
    }

    function apply(area, format) {
        switch (format) {
            case "bold": wrap(area, "**", "kalın yazı"); break;
            case "italic": wrap(area, "*", "italik yazı"); break;
            case "link": link(area); break;
            case "heading":
            case "bullet":
            case "number": block(area, format); break;
        }
    }

    toolbars.forEach(bar => {
        const area = document.getElementById(bar.dataset.textTools);
        if (!area) return;
        bar.hidden = false;

        bar.addEventListener("mousedown", e => {
            // Düğmeye basınca metin kutusundaki seçim kaybolmasın
            if (e.target.closest("[data-format]")) e.preventDefault();
        });
        bar.addEventListener("click", e => {
            const btn = e.target.closest("[data-format]");
            if (btn) apply(area, btn.dataset.format);
        });

        area.addEventListener("keydown", e => {
            if (!(e.ctrlKey || e.metaKey) || e.altKey || e.shiftKey) return;
            const key = e.key.toLowerCase();
            const format = key === "b" ? "bold" : key === "i" ? "italic" : key === "k" ? "link" : null;
            if (!format) return;
            e.preventDefault();
            apply(area, format);
        });
    });
})();
