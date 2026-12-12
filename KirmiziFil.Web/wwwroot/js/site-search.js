/* Site içi arama kutusu: navbardaki büyüteç, "/" ya da Ctrl+K ile açılır; yazdıkça öneriler gelir. */
(function () {
    "use strict";

    var root = document.querySelector("[data-search]");
    if (!root) return;

    var input = root.querySelector("[data-search-input]");
    var form = root.querySelector("[data-search-form]");
    var list = root.querySelector("[data-search-list]");
    var status = root.querySelector("[data-search-status]");
    var quick = root.querySelector("[data-search-quick]");
    var openers = document.querySelectorAll("[data-search-open]");

    function text(name, value) {
        var t = root.getAttribute("data-text-" + name) || "";
        return value === undefined ? t : t.replace("{0}", value);
    }

    var timer = null;
    var controller = null;
    var active = -1;
    var lastFocus = null;

    function open() {
        if (!root.hidden) return;
        lastFocus = document.activeElement;
        root.hidden = false;
        document.body.classList.add("has-search-open");
        openers.forEach(function (b) { b.setAttribute("aria-expanded", "true"); });
        input.focus();
        input.select();
    }

    function close() {
        if (root.hidden) return;
        root.hidden = true;
        document.body.classList.remove("has-search-open");
        openers.forEach(function (b) { b.setAttribute("aria-expanded", "false"); });
        if (lastFocus && lastFocus.focus) lastFocus.focus();
    }

    openers.forEach(function (button) {
        button.setAttribute("aria-expanded", "false");
        button.addEventListener("click", open);
    });

    root.querySelectorAll("[data-search-close]").forEach(function (el) {
        el.addEventListener("click", close);
    });

    document.addEventListener("keydown", function (e) {
        var target = e.target;
        var typing = target && (target.isContentEditable || /^(input|textarea|select)$/i.test(target.tagName));

        if ((e.key === "/" && !typing) || ((e.ctrlKey || e.metaKey) && (e.key === "k" || e.key === "K"))) {
            e.preventDefault();
            open();
        } else if (e.key === "Escape" && !root.hidden) {
            e.preventDefault();
            close();
        }
    });

    // ---------- Öneriler ----------
    function items() {
        return list.querySelectorAll("[role=option]");
    }

    function setActive(index) {
        var options = items();
        active = options.length === 0 ? -1 : (index + options.length) % options.length;
        options.forEach(function (o, i) {
            o.setAttribute("aria-selected", i === active ? "true" : "false");
            if (i === active) {
                input.setAttribute("aria-activedescendant", o.id);
                o.scrollIntoView({ block: "nearest" });
            }
        });
        if (active < 0) input.removeAttribute("aria-activedescendant");
    }

    function render(results, query) {
        list.innerHTML = "";
        active = -1;

        results.forEach(function (r, i) {
            var li = document.createElement("li");
            li.setAttribute("role", "option");
            li.id = "site-search-option-" + i;
            li.setAttribute("aria-selected", "false");

            var a = document.createElement("a");
            a.href = r.url;
            a.className = "site-search__item";

            var kind = document.createElement("span");
            kind.className = "site-search__kind";
            kind.textContent = r.kind;

            var title = document.createElement("span");
            title.className = "site-search__title";
            title.textContent = r.title;

            a.appendChild(kind);
            a.appendChild(title);

            if (r.meta) {
                var meta = document.createElement("span");
                meta.className = "site-search__meta";
                meta.textContent = r.meta;
                a.appendChild(meta);
            }

            li.appendChild(a);
            list.appendChild(li);
        });

        if (query) {
            var all = document.createElement("li");
            all.setAttribute("role", "option");
            all.id = "site-search-option-all";
            all.setAttribute("aria-selected", "false");
            var link = document.createElement("a");
            link.href = "/ara?q=" + encodeURIComponent(query);
            link.className = "site-search__item site-search__item--all";
            link.textContent = results.length ? text("all") : text("none", query);
            all.appendChild(link);
            list.appendChild(all);
        }

        input.setAttribute("aria-expanded", list.children.length ? "true" : "false");
        quick.hidden = !!query;
        status.textContent = query ? (results.length ? text("count", results.length) : text("empty")) : "";
    }

    function load(query) {
        if (controller) controller.abort();

        if (query.length < 2) {
            render([], "");
            return;
        }

        controller = window.AbortController ? new AbortController() : null;

        fetch("/ara/oneri?q=" + encodeURIComponent(query), {
            headers: { "Accept": "application/json" },
            signal: controller ? controller.signal : undefined
        })
            .then(function (r) { return r.ok ? r.json() : []; })
            .then(function (data) {
                if (input.value.trim() === query) render(data || [], query);
            })
            .catch(function (err) {
                if (err && err.name === "AbortError") return;
                status.textContent = "";
            });
    }

    input.addEventListener("input", function () {
        clearTimeout(timer);
        var query = input.value.trim();
        timer = setTimeout(function () { load(query); }, 180);
    });

    input.addEventListener("keydown", function (e) {
        if (e.key === "ArrowDown") {
            e.preventDefault();
            setActive(active + 1);
        } else if (e.key === "ArrowUp") {
            e.preventDefault();
            setActive(active - 1);
        } else if (e.key === "Enter" && active >= 0) {
            var link = items()[active].querySelector("a");
            if (link) {
                e.preventDefault();
                window.location.href = link.href;
            }
        }
    });

    form.addEventListener("submit", function (e) {
        if (input.value.trim().length < 2) {
            e.preventDefault();
            input.focus();
        }
    });
})();
