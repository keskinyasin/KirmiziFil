/* ==========================================
   ATÖLYE / ETKİNLİK FORMU
   Kapak görseli yükleme, oturum ekleme/kaldırma, katılım türüne göre kontenjan alanı,
   Enter ile yanlışlıkla gönderimi engelleme ve kaydetmeden çıkma uyarısı.
========================================== */

(function () {
    "use strict";

    var form = document.querySelector("form[data-content-form]");

    if (!form) {
        return;
    }

    var tokenInput = form.querySelector('input[name="__RequestVerificationToken"]');
    var token = tokenInput ? tokenInput.value : "";
    var dirty = false;

    // ---------- Tarih yardımcıları (datetime-local: "yyyy-MM-ddTHH:mm") ----------

    function parseLocal(value) {
        if (!value) {
            return null;
        }

        var date = new Date(value);
        return isNaN(date.getTime()) ? null : date;
    }

    function formatLocal(date) {
        function pad(n) { return (n < 10 ? "0" : "") + n; }

        return date.getFullYear() + "-" + pad(date.getMonth() + 1) + "-" + pad(date.getDate()) +
            "T" + pad(date.getHours()) + ":" + pad(date.getMinutes());
    }

    function addHours(date, hours) {
        return new Date(date.getTime() + hours * 3600 * 1000);
    }

    // Başlangıç değişince bitiş boşsa ya da önceyse, aynı süreyi (yoksa 2 saat) koruyarak kaydır.
    function linkStartEnd(container) {
        var start = container.querySelector("[data-session-start]");
        var end = container.querySelector("[data-session-end]");

        if (!start || !end) {
            return;
        }

        // Önceki başlangıç alanın üzerinde tutulur: başka kod (haftalık kaydırma) değeri değiştirince de doğru kalsın
        start.dataset.prev = start.value;

        start.addEventListener("change", function () {
            var newStart = parseLocal(start.value);
            var currentEnd = parseLocal(end.value);
            var previousStart = parseLocal(start.dataset.prev);

            if (!newStart) {
                return;
            }

            var duration = previousStart && currentEnd && currentEnd > previousStart
                ? (currentEnd - previousStart) / 3600000
                : 2;

            if (!currentEnd || currentEnd <= newStart || previousStart) {
                end.value = formatLocal(addHours(newStart, duration));
            }

            start.dataset.prev = start.value;
        });
    }

    // ---------- Oturumlar ----------

    var sessions = form.querySelector("[data-sessions]");
    var template = form.querySelector("template[data-session-template]");
    var addButton = form.querySelector("[data-session-add]");

    function renumber() {
        if (!sessions) {
            return;
        }

        var rows = sessions.querySelectorAll("[data-session-row]");

        rows.forEach(function (row, i) {
            row.querySelector("[data-session-number]").textContent = i + 1;
            row.querySelector("[data-session-start]").name = "Form.Sessions[" + i + "].StartDate";
            row.querySelector("[data-session-end]").name = "Form.Sessions[" + i + "].EndDate";

            var idInput = row.querySelector("[data-session-id]");
            if (idInput) {
                idInput.name = "Form.Sessions[" + i + "].Id";
            }

            var topic = row.querySelector("[data-session-topic]");
            if (topic) {
                topic.name = "Form.Sessions[" + i + "].Topic";
            }

            var topicEn = row.querySelector("[data-session-topic-en]");
            if (topicEn) {
                topicEn.name = "Form.Sessions[" + i + "].TopicEn";
            }

            // En az sayıda (kursta 2, atölyede 1) oturum kaldıysa silinemesin
            row.querySelector("[data-session-remove]").hidden = rows.length <= minSessions;
        });
    }

    // ---------- Haftalık program ----------
    // İlk oturumun tarihi/saati değişince sonrakiler her hafta aynı gün ve saate, aynı süreyle kayar.
    // Elle değiştirilen oturum artık izlemez (data-follow kalkar).

    var minSessions = sessions ? parseInt(sessions.getAttribute("data-min-sessions") || "1", 10) : 1;
    var week = 24 * 7;

    function sessionRows() {
        return sessions.querySelectorAll("[data-session-row]");
    }

    function valueOf(row, selector) {
        return parseLocal(row.querySelector(selector).value);
    }

    function markFollowers() {
        var rows = sessionRows();
        var s0 = rows[0] ? valueOf(rows[0], "[data-session-start]") : null;
        var e0 = rows[0] ? valueOf(rows[0], "[data-session-end]") : null;

        rows.forEach(function (row, i) {
            if (i === 0) {
                return;
            }

            var s = valueOf(row, "[data-session-start]");
            var e = valueOf(row, "[data-session-end]");
            var onSchedule = s0 && s && Math.abs(s - addHours(s0, week * i)) < 60000;
            var sameLength = !e || !e0 || Math.abs((e - s) - (e0 - s0)) < 60000;

            row.toggleAttribute("data-follow", !s || (onSchedule && sameLength));
        });
    }

    function applyWeekly() {
        var rows = sessionRows();
        var s0 = rows[0] ? valueOf(rows[0], "[data-session-start]") : null;

        if (!s0) {
            return;
        }

        var e0 = valueOf(rows[0], "[data-session-end]");
        var hours = e0 && e0 > s0 ? (e0 - s0) / 3600000 : 2;

        rows.forEach(function (row, i) {
            if (i === 0 || !row.hasAttribute("data-follow")) {
                return;
            }

            var start = row.querySelector("[data-session-start]");
            var s = addHours(s0, week * i);
            start.value = formatLocal(s);
            start.dataset.prev = start.value;
            row.querySelector("[data-session-end]").value = formatLocal(addHours(s, hours));
        });
    }

    if (sessions && template && addButton) {
        sessions.querySelectorAll("[data-session-row]").forEach(linkStartEnd);

        addButton.addEventListener("click", function () {
            var rows = sessions.querySelectorAll("[data-session-row]");
            var last = rows[rows.length - 1];
            var row = template.content.firstElementChild.cloneNode(true);

            // Bir önceki oturumun bir hafta sonrası
            if (last) {
                var lastStart = parseLocal(last.querySelector("[data-session-start]").value);
                var lastEnd = parseLocal(last.querySelector("[data-session-end]").value);

                if (lastStart) {
                    row.querySelector("[data-session-start]").value = formatLocal(addHours(lastStart, 24 * 7));
                }

                if (lastEnd) {
                    row.querySelector("[data-session-end]").value = formatLocal(addHours(lastEnd, 24 * 7));
                }
            }

            sessions.appendChild(row);
            linkStartEnd(row);
            renumber();
            markFollowers();
            dirty = true;
            row.querySelector("[data-session-start]").focus();
        });

        // İlk oturum değişince sonrakiler kayar; başka bir oturum elle değişince o oturum artık izlemez
        sessions.addEventListener("change", function (event) {
            if (!event.target.matches("[data-session-start], [data-session-end]")) {
                return;
            }

            var row = event.target.closest("[data-session-row]");

            if (row === sessionRows()[0]) {
                applyWeekly();
            } else if (row) {
                row.removeAttribute("data-follow");
            }
        });

        sessions.addEventListener("click", function (event) {
            var button = event.target.closest("[data-session-remove]");

            if (!button) {
                return;
            }

            button.closest("[data-session-row]").remove();
            renumber();
            dirty = true;
        });

        renumber();
        markFollowers();
    } else {
        // Etkinlik: tek başlangıç/bitiş
        linkStartEnd(form);
    }

    // ---------- Kayıt alınsın mı? (etkinlik) ----------

    var registrationOnly = form.querySelectorAll("[data-registration-only]");
    var registrationToggles = form.querySelectorAll("[data-registration-toggle]");

    function toggleRegistration() {
        var checked = form.querySelector("[data-registration-toggle]:checked");
        var requires = checked ? checked.value === "true" : true;

        registrationOnly.forEach(function (el) { el.classList.toggle("is-hidden", !requires); });
    }

    if (registrationToggles.length) {
        registrationToggles.forEach(function (r) { r.addEventListener("change", toggleRegistration); });
        toggleRegistration();
    }

    // ---------- Kontenjan: sınırsız ----------

    form.querySelectorAll("[data-capacity]").forEach(function (box) {
        var input = box.querySelector("[data-capacity-input]");
        var unlimited = box.querySelector("[data-capacity-unlimited]");
        var hint = box.querySelector("[data-capacity-hint]");

        function update() {
            input.disabled = unlimited.checked;

            if (!unlimited.checked && !input.value) {
                input.value = "12";
            }

            if (hint) {
                hint.textContent = unlimited.checked ? hint.getAttribute("data-unlimited") : hint.getAttribute("data-limited");
            }
        }

        unlimited.addEventListener("change", update);
        update();
    });

    // ---------- Kategori: listeden seç ya da "Diğer…" ----------

    form.querySelectorAll("[data-category]").forEach(function (box) {
        var select = box.querySelector("[data-category-select]");
        var otherBox = box.querySelector("[data-category-other]");
        var input = box.querySelector("[data-category-input]");

        function update(focus) {
            var isOther = select.value === "__other";

            otherBox.classList.toggle("is-hidden", !isOther);
            input.required = isOther;

            if (isOther) {
                if (focus) {
                    input.value = "";
                    input.focus();
                }
            } else {
                input.value = select.value;
            }
        }

        select.addEventListener("change", function () { update(true); });
        update(false);
    });

    // ---------- Kapak görseli: yükleme, doldur / tam sığdır, odak noktası ----------

    form.querySelectorAll("[data-cover]").forEach(function (box) {
        var urlInput = box.querySelector("[data-cover-input]");
        var containInput = box.querySelector("[data-cover-contain]");
        var focusInput = box.querySelector("[data-cover-focus]");
        var frame = box.querySelector("[data-cover-frame]");
        var preview = box.querySelector("[data-cover-preview]");
        var bg = box.querySelector("[data-cover-bg]");
        var fileInputs = box.querySelectorAll("[data-cover-file]");
        var status = box.querySelector("[data-cover-status]");
        var hint = box.querySelector("[data-cover-fit-hint]");
        var fitButtons = box.querySelectorAll("[data-cover-fit]");

        var focus = parseFocus(focusInput.value);

        function parseFocus(value) {
            var match = /^\s*(\d+(?:\.\d+)?)%\s+(\d+(?:\.\d+)?)%\s*$/.exec(value || "");
            return match ? { x: +match[1], y: +match[2] } : { x: 50, y: 50 };
        }

        function applyFocus() {
            var x = Math.round(focus.x), y = Math.round(focus.y);
            preview.style.objectPosition = x + "% " + y + "%";
            focusInput.value = x === 50 && y === 50 ? "" : x + "% " + y + "%";
        }

        function isContain() {
            return containInput.value === "true";
        }

        function setFit(contain) {
            containInput.value = contain ? "true" : "false";
            box.classList.toggle("is-contain", contain);

            fitButtons.forEach(function (b) {
                b.classList.toggle("is-active", (b.getAttribute("data-cover-fit") === "contain") === contain);
            });

            hint.textContent = contain
                ? "Görselin tamamı görünür; boşluk görselin bulanık hâliyle dolar."
                : "Görseli sürükleyerek kartlarda görünecek bölümü seç.";
        }

        function setImage(url) {
            urlInput.value = url || "";
            box.classList.toggle("is-empty", !url);

            if (url) {
                preview.src = url;
                bg.src = url;
            } else {
                preview.removeAttribute("src");
                bg.removeAttribute("src");
            }

            focus = { x: 50, y: 50 };
            applyFocus();
            dirty = true;
        }

        fitButtons.forEach(function (b) {
            b.addEventListener("click", function () {
                setFit(b.getAttribute("data-cover-fit") === "contain");
                dirty = true;
            });
        });

        box.querySelector("[data-cover-center]").addEventListener("click", function () {
            focus = { x: 50, y: 50 };
            applyFocus();
            dirty = true;
        });

        // Sürükleme: görsel parmağı/fareyi takip eder (sola çekince sağ taraf görünür).
        var drag = null;

        frame.addEventListener("pointerdown", function (event) {
            if (isContain() || !urlInput.value) {
                return;
            }

            drag = { x: event.clientX, y: event.clientY, fx: focus.x, fy: focus.y };
            frame.setPointerCapture(event.pointerId);
            frame.classList.add("is-dragging");
        });

        frame.addEventListener("pointermove", function (event) {
            if (!drag) {
                return;
            }

            var dx = (event.clientX - drag.x) / frame.clientWidth * 100;
            var dy = (event.clientY - drag.y) / frame.clientHeight * 100;

            focus = {
                x: Math.max(0, Math.min(100, drag.fx - dx * 1.5)),
                y: Math.max(0, Math.min(100, drag.fy - dy * 1.5))
            };

            applyFocus();
        });

        function endDrag() {
            if (drag) {
                drag = null;
                frame.classList.remove("is-dragging");
                dirty = true;
            }
        }

        frame.addEventListener("pointerup", endDrag);
        frame.addEventListener("pointercancel", endDrag);

        function uploadCover(file) {
            status.textContent = "Hazırlanıyor…";

            // Telefon fotoğrafları büyükse yüklemeden önce küçültülür
            var prepared = window.KFImage ? window.KFImage.prepare(file.files[0]) : Promise.resolve(file.files[0]);

            prepared.then(function (picked) {
                var data = new FormData();
                data.append("file", picked, picked.name || "foto.jpg");
                data.append("klasor", box.getAttribute("data-folder"));
                status.textContent = "Yükleniyor…";

                return fetch(box.getAttribute("data-upload-url"), {
                    method: "POST",
                    body: data,
                    headers: { "RequestVerificationToken": token },
                    credentials: "same-origin"
                });
            })
                .then(function (response) {
                    return response.json().catch(function () { return {}; }).then(function (json) {
                        if (!response.ok || !json.url) {
                            throw new Error(json.error || "Görsel yüklenemedi.");
                        }

                        return json.url;
                    });
                })
                .then(function (url) {
                    setImage(url);
                    status.textContent = "Görsel yüklendi. Kaydetmeyi unutma.";
                })
                .catch(function (error) {
                    status.textContent = error.message;
                })
                .finally(function () {
                    file.value = "";
                });
        }

        fileInputs.forEach(function (input) {
            input.addEventListener("change", function () {
                if (input.files && input.files.length) {
                    uploadCover(input);
                }
            });
        });

        box.querySelector("[data-cover-remove]").addEventListener("click", function () {
            setImage(null);
            setFit(false);
            status.textContent = "";
        });

        applyFocus();
    });

    // ---------- Gönderim ----------

    // Metin kutularında Enter formu göndermesin (yanlışlıkla yayından kaldırma vb. olmasın).
    form.addEventListener("keydown", function (event) {
        if (event.key === "Enter" && event.target instanceof HTMLInputElement) {
            event.preventDefault();
        }
    });

    form.addEventListener("input", function () { dirty = true; });

    // Takvim çakışması yüzünden kaydedilmediyse: uyarıya kaydır; "Yine de kaydet" kutuyu işaretleyip gönderir
    var blockingConflict = form.querySelector(".admin-conflicts.is-blocking");

    if (blockingConflict) {
        blockingConflict.scrollIntoView({ block: "start" });
    }

    form.querySelectorAll("[data-conflict-save]").forEach(function (button) {
        button.addEventListener("click", function () {
            var ack = form.querySelector("[data-conflict-ack]");

            if (ack) {
                ack.checked = true;
            }
        });
    });

    form.addEventListener("submit", function () {
        renumber();
        dirty = false;
    });

    window.addEventListener("beforeunload", function (event) {
        if (dirty) {
            event.preventDefault();
            event.returnValue = "";
        }
    });
    // Sayı kutuları (ücret, kontenjan, taksit…): içindeki "0" yazmaya başlayınca kaybolsun (03900 olmasın)
    document.addEventListener("focusin", function (event) {
        var input = event.target;

        if (input instanceof HTMLInputElement && input.type === "number" && input.value === "0" && !input.readOnly) {
            // type=number'da select() her tarayıcıda çalışmıyor: kutuyu boşalt, çıkarken boş kalırsa 0'a dön
            input.value = "";
            input.setAttribute("data-was-zero", "");
        }
    });

    document.addEventListener("focusout", function (event) {
        var input = event.target;

        if (input instanceof HTMLInputElement && input.hasAttribute("data-was-zero")) {
            input.removeAttribute("data-was-zero");

            if (input.value === "") {
                input.value = "0";
            }
        }
    });

    // Başta kalan sıfırları at ("03900" → "3900")
    document.addEventListener("input", function (event) {
        var input = event.target;

        if (input instanceof HTMLInputElement && input.type === "number" && /^0\d/.test(input.value)) {
            input.value = String(Number(input.value));
        }
    });

})();
