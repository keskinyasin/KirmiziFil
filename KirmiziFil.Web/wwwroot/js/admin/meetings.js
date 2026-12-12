/* Toplantı notları: formda satır ekleme/silme, türe göre alanlar, ekipten kişi ekleme; not sayfasında kopyalama. */
(function () {
    "use strict";

    // ---------- Kopyala ----------
    document.querySelectorAll("[data-copy-target]").forEach(function (button) {
        button.addEventListener("click", function () {
            var field = document.querySelector(button.getAttribute("data-copy-target"));
            if (!field) return;

            var original = button.textContent;
            function done() {
                button.textContent = "Kopyalandı ✓";
                setTimeout(function () { button.textContent = original; }, 1800);
            }

            if (navigator.clipboard && window.isSecureContext) {
                navigator.clipboard.writeText(field.value).then(done, function () { field.select(); document.execCommand("copy"); done(); });
            } else {
                field.select();
                document.execCommand("copy");
                done();
            }
        });
    });

    // ---------- Seçim kutusu değişince süz (yıl, tür, şablon) ----------
    document.querySelectorAll("select[data-autosubmit]").forEach(function (select) {
        select.addEventListener("change", function () {
            if (select.form) select.form.submit();
        });
    });

    var form = document.querySelector("[data-meeting-form]");
    if (!form) return;

    // ---------- Türe göre alanlar ----------
    function currentKind() {
        var checked = form.querySelector("[data-kind-radio]:checked");
        return checked ? checked.value : "Team";
    }

    function applyKind() {
        var kind = currentKind();
        form.querySelectorAll("[data-show-kind]").forEach(function (el) {
            el.hidden = el.getAttribute("data-show-kind") !== kind;
        });
    }

    form.querySelectorAll("[data-kind-radio]").forEach(function (radio) {
        radio.addEventListener("change", applyKind);
    });
    applyKind();

    // ---------- Etkinlik seçince başlık boşsa doldur ----------
    var activity = form.querySelector("[data-activity-select]");
    var title = form.querySelector("[data-title-input]");

    if (activity && title) {
        activity.addEventListener("change", function () {
            var option = activity.options[activity.selectedIndex];
            var name = option && option.getAttribute("data-title");
            if (name && (!title.value.trim() || title.dataset.auto === "1")) {
                title.value = name + " – değerlendirme";
                title.dataset.auto = "1";
            }
        });
        title.addEventListener("input", function () { title.dataset.auto = ""; });
    }

    // ---------- Satırlar ----------
    var counter = 1000;

    function addRow(name) {
        var template = form.querySelector('[data-template="' + name + '"]');
        var list = form.querySelector('[data-rows="' + name + '"]');
        if (!template || !list) return null;

        var key = "n" + (counter++);
        var wrapper = document.createElement("div");
        wrapper.innerHTML = template.innerHTML.replace(/__i__/g, key).trim();
        var row = wrapper.firstElementChild;
        list.appendChild(row);
        return row;
    }

    form.querySelectorAll("[data-add-row]").forEach(function (button) {
        button.addEventListener("click", function () {
            var row = addRow(button.getAttribute("data-add-row"));
            var first = row && row.querySelector("input:not([type=hidden])");
            if (first) first.focus();
        });
    });

    form.addEventListener("click", function (e) {
        var remove = e.target.closest("[data-remove-row]");
        if (!remove) return;
        var row = remove.closest("[data-row]");
        if (row) row.remove();
        refreshPeople();
    });

    // ---------- Ekipten (panel kullanıcısı) ekle ----------
    var personSelect = form.querySelector("[data-add-person]");

    if (personSelect) {
        personSelect.addEventListener("change", function () {
            var option = personSelect.options[personSelect.selectedIndex];
            if (!option || !option.value) return;

            var exists = Array.prototype.some.call(form.querySelectorAll("[data-person-id]"), function (input) {
                return input.value === option.value;
            });

            if (!exists) {
                var row = addRow("participants");
                if (row) {
                    row.querySelector("[data-person-id]").value = option.value;
                    row.querySelector("[data-person-name]").value = option.getAttribute("data-name") || "";
                    var email = row.querySelector("[data-person-email]");
                    if (email) email.value = option.getAttribute("data-email") || "";
                }
            }

            personSelect.selectedIndex = 0;
            refreshPeople();
        });
    }

    // Elle adı değiştirilen satır artık panel kullanıcısına bağlı sayılmasın
    form.addEventListener("input", function (e) {
        if (e.target.matches("[data-person-name]")) {
            var id = e.target.closest("[data-row]").querySelector("[data-person-id]");
            if (id && id.value && e.target.value.trim() === "") id.value = "";
            refreshPeople();
        }
    });

    // ---------- Kararlarda "sorumlu" önerileri: katılımcı adları ----------
    var datalist = document.getElementById("meeting-people");

    function refreshPeople() {
        if (!datalist) return;
        var names = [];
        form.querySelectorAll("[data-person-name]").forEach(function (input) {
            var v = input.value.trim();
            if (v && names.indexOf(v) < 0) names.push(v);
        });
        datalist.innerHTML = "";
        names.forEach(function (n) {
            var o = document.createElement("option");
            o.value = n;
            datalist.appendChild(o);
        });
    }

    refreshPeople();

    // Boş formda birer satır olsun
    if (form.querySelector('[data-rows="decisions"]') && !form.querySelector('[data-rows="decisions"] [data-row]')) addRow("decisions");
    if (form.querySelector('[data-show-kind]') && !form.querySelector('[data-rows="participants"] [data-row]')) addRow("participants");
})();
