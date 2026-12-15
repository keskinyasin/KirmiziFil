/*
   Kasa formu: seçilen türe (gelir/gider/bahşiş) göre kategori listesini süzer; bahşişte kategori gizlenir.
   Tutar alanında yalnızca rakam, nokta ve virgül.
*/
(function () {
    "use strict";

    document.querySelectorAll("[data-cash-form]").forEach(function (form) {
        var select = form.querySelector("[data-cash-category]");
        var group = form.querySelector("[data-cash-category-group]");
        var amount = form.querySelector(".cash-amount");

        function currentType() {
            var checked = form.querySelector("[data-cash-types] input:checked");
            return checked ? checked.value : "Income";
        }

        function filter() {
            var type = currentType();

            if (group) {
                group.hidden = type === "Tip";
            }

            if (!select) {
                return;
            }

            Array.prototype.forEach.call(select.options, function (option) {
                var optionType = option.getAttribute("data-type");
                var visible = !optionType || optionType === type;
                option.hidden = !visible;
                option.disabled = !visible;

                if (!visible && option.selected) {
                    select.value = "";
                }
            });
        }

        form.addEventListener("change", function (e) {
            if (e.target && e.target.name === "Form.Type") {
                filter();
            }
        });

        if (amount) {
            amount.addEventListener("input", function () {
                var clean = amount.value.replace(/[^0-9.,]/g, "");
                if (clean !== amount.value) {
                    amount.value = clean;
                }
            });
        }

        filter();
    });

    // ---------- Haftalık toplu giriş: satır ekleme ve canlı toplamlar ----------

    var batch = document.querySelector("[data-cash-batch]");

    if (!batch) {
        return;
    }

    var list = batch.querySelector("[data-cash-rows]");
    var totals = batch.querySelector("[data-cash-totals]");

    function parse(text) {
        var s = (text || "").replace(/[^0-9.,]/g, "");
        if (!s) return 0;
        if (s.indexOf(",") >= 0 && s.indexOf(".") >= 0) s = s.replace(/\./g, "").replace(",", ".");
        else if (s.indexOf(",") >= 0) s = s.replace(",", ".");
        else if (/^\d{1,3}(\.\d{3})+$/.test(s)) s = s.replace(/\./g, "");
        var n = parseFloat(s);
        return isNaN(n) ? 0 : n;
    }

    function money(n) {
        return n.toLocaleString("tr-TR", { maximumFractionDigits: 2 }) + " ₺";
    }

    function update() {
        var sum = { Income: 0, Tip: 0, Expense: 0 };
        var count = 0;

        list.querySelectorAll("[data-cash-row]").forEach(function (row) {
            var any = false;
            ["Income", "Tip", "Expense"].forEach(function (key) {
                var input = row.querySelector("input[name$='." + key + "']");
                var value = input ? parse(input.value) : 0;
                if (value > 0) { sum[key] += value; any = true; }
            });
            if (any) count++;
        });

        totals.textContent = count === 0 ? "" :
            count + " satır · gelir " + money(sum.Income) + " · bahşiş " + money(sum.Tip) + " · gider " + money(sum.Expense);
    }

    batch.addEventListener("input", function (e) {
        if (e.target && e.target.getAttribute("inputmode") === "decimal") {
            var clean = e.target.value.replace(/[^0-9.,]/g, "");
            if (clean !== e.target.value) e.target.value = clean;
        }
        update();
    });

    batch.querySelector("[data-cash-more]").addEventListener("click", function () {
        var rows = list.querySelectorAll("[data-cash-row]");
        var template = rows[rows.length - 1];

        for (var k = 0; k < 5; k++) {
            var index = list.querySelectorAll("[data-cash-row]").length;
            var clone = template.cloneNode(true);

            clone.querySelectorAll("[name]").forEach(function (field) {
                field.name = field.name.replace(/rows\[\d+\]/, "rows[" + index + "]");
                if (field.tagName === "SELECT") field.selectedIndex = 0;
                else field.value = "";
            });

            list.appendChild(clone);
        }
    });

    update();
})();
