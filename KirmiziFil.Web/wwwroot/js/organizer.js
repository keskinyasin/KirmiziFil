/* ==========================================
   DÜZENLEYEN SAYFASI
   Yoklama (sayfa yenilenmeden), kurslarda ders ders yoklama,
   telefon numaralarını kopyalama ve bir kişiye e-posta yazmak için formu doldurma.
========================================== */

(function () {
    "use strict";

    var page = document.querySelector("[data-organizer]");
    if (!page) {
        return;
    }

    var base = page.getAttribute("data-base");
    var tokenInput = page.querySelector('input[name="__RequestVerificationToken"]');
    var antiforgery = tokenInput ? tokenInput.value : "";

    function post(url, fields) {
        var body = new FormData();
        Object.keys(fields).forEach(function (key) {
            body.append(key, fields[key]);
        });
        body.append("__RequestVerificationToken", antiforgery);

        return fetch(url, {
            method: "POST",
            body: body,
            credentials: "same-origin",
            headers: { "X-Requested-With": "fetch" }
        }).then(function (response) {
            if (!response.ok) {
                throw new Error("HTTP " + response.status);
            }
            return response.json();
        }).then(function (result) {
            if (!result.ok) {
                throw new Error(result.error || "?");
            }
        });
    }

    // ---- Telefon numaralarını kopyala
    page.querySelectorAll("[data-copy]").forEach(function (button) {
        button.addEventListener("click", function () {
            var text = button.getAttribute("data-copy");
            var label = button.textContent;

            function done() {
                button.textContent = button.getAttribute("data-copied") || "✓";
                setTimeout(function () { button.textContent = label; }, 2000);
            }

            if (navigator.clipboard && window.isSecureContext) {
                navigator.clipboard.writeText(text).then(done, fallback);
            } else {
                fallback();
            }

            function fallback() {
                var area = document.createElement("textarea");
                area.value = text;
                area.setAttribute("readonly", "");
                area.style.position = "fixed";
                area.style.opacity = "0";
                document.body.appendChild(area);
                area.select();
                try { document.execCommand("copy"); done(); } catch (e) { /* kopyalanamadı */ }
                document.body.removeChild(area);
            }
        });
    });

    // ---- Bir kişiye e-posta: formda o kişiyi seç
    var select = page.querySelector("[data-message-select]");
    page.querySelectorAll("[data-message-to]").forEach(function (link) {
        link.addEventListener("click", function () {
            if (!select) {
                return;
            }
            select.value = link.getAttribute("data-message-to");
            setTimeout(function () {
                var subject = document.getElementById("message-subject");
                if (subject) {
                    subject.focus({ preventScroll: true });
                }
            }, 300);
        });
    });

    // ---- Atölye ve etkinliklerde tek yoklama
    var attendedCount = page.querySelector("[data-attended-count]");

    function recount() {
        if (attendedCount) {
            attendedCount.textContent = page.querySelectorAll("[data-attendance] .is-yes").length;
        }
    }

    page.querySelectorAll("[data-attendance]").forEach(function (form) {
        var buttons = form.querySelectorAll("button[name='attended']");
        var yes = buttons[0];
        var no = buttons[1];

        function apply(state) {
            yes.classList.toggle("is-yes", state === true);
            no.classList.toggle("is-no", state === false);
            yes.value = state === true ? "" : "true";
            no.value = state === false ? "" : "false";
            recount();
        }

        form.addEventListener("submit", function (e) {
            if (!window.fetch || !e.submitter) {
                return; // eski tarayıcı: normal gönderim
            }
            e.preventDefault();

            var value = e.submitter.value;
            var next = value === "true" ? true : value === "false" ? false : null;
            var previous = yes.classList.contains("is-yes") ? true : no.classList.contains("is-no") ? false : null;

            apply(next);
            form.classList.add("is-saving");

            post(base + "/yoklama", {
                registrationId: form.querySelector("[name='registrationId']").value,
                attended: value
            }).catch(function (error) {
                apply(previous);
                alert(error.message);
            }).finally(function () {
                form.classList.remove("is-saving");
            });
        });
    });

    // ---- Kurslarda ders ders yoklama
    var lessonsBox = page.querySelector("[data-lessons]");
    var dataEl = document.getElementById("organizer-lessons");

    if (!lessonsBox || !dataEl) {
        return;
    }

    var data = JSON.parse(dataEl.textContent);
    var marks = data.marks || {};
    var current = null;
    var lessonButtons = lessonsBox.querySelectorAll("[data-lesson]");
    var people = lessonsBox.querySelectorAll("[data-person]");
    var countEl = lessonsBox.querySelector("[data-lesson-count]");

    function markOf(regId, lessonId) {
        var own = marks[regId];
        return own && lessonId in own ? own[lessonId] : null;
    }

    function setMark(regId, lessonId, value) {
        marks[regId] = marks[regId] || {};
        if (value === null) {
            delete marks[regId][lessonId];
        } else {
            marks[regId][lessonId] = value;
        }
    }

    function render() {
        var n = 0;
        people.forEach(function (row) {
            var value = markOf(row.getAttribute("data-person"), current);
            row.querySelector('[data-mark="true"]').classList.toggle("is-yes", value === true);
            row.querySelector('[data-mark="false"]').classList.toggle("is-no", value === false);
            if (value === true) {
                n++;
            }
        });
        countEl.textContent = n;
    }

    function selectLesson(lessonId) {
        current = String(lessonId);
        lessonButtons.forEach(function (button) {
            var active = button.getAttribute("data-lesson") === current;
            button.classList.toggle("is-active", active);
            button.setAttribute("aria-selected", active ? "true" : "false");
            if (active && button.scrollIntoView) {
                button.scrollIntoView({ block: "nearest", inline: "center" });
            }
        });
        lessonsBox.querySelectorAll("[data-lesson-info]").forEach(function (info) {
            info.hidden = info.getAttribute("data-lesson-info") !== current;
        });
        render();
    }

    lessonButtons.forEach(function (button) {
        button.addEventListener("click", function () {
            selectLesson(button.getAttribute("data-lesson"));
        });
    });

    people.forEach(function (row) {
        var regId = row.getAttribute("data-person");

        row.querySelectorAll("[data-mark]").forEach(function (button) {
            button.addEventListener("click", function () {
                var pressed = button.getAttribute("data-mark") === "true";
                var previous = markOf(regId, current);
                var next = previous === pressed ? null : pressed; // aynı butona yeniden basmak işareti kaldırır
                var lessonId = current;

                setMark(regId, lessonId, next);
                render();
                row.classList.add("is-saving");

                post(base + "/ders-yoklama", {
                    registrationId: regId,
                    sessionId: lessonId,
                    attended: next === null ? "" : String(next)
                }).catch(function (error) {
                    setMark(regId, lessonId, previous);
                    if (current === lessonId) {
                        render();
                    }
                    alert(error.message);
                }).finally(function () {
                    row.classList.remove("is-saving");
                });
            });
        });
    });

    var first = data.defaultLesson || (lessonButtons[0] && lessonButtons[0].getAttribute("data-lesson"));
    if (first) {
        selectLesson(first);
    }
})();
