/* ==========================================
   KURS YOKLAMASI – ders ders
   Ders seçilir, her katılımcı için Geldi / Gelmedi işaretlenir (sayfa yenilenmeden).
   Aynı butona yeniden basmak işareti kaldırır. Devam tablosu anında güncellenir.
========================================== */

(function () {
    "use strict";

    var page = document.querySelector("[data-attendance-page]");
    var dataEl = document.getElementById("attendance-data");

    if (!page || !dataEl) {
        return;
    }

    var data = JSON.parse(dataEl.textContent);
    var marks = data.marks || {};
    var token = page.querySelector('input[name="__RequestVerificationToken"]').value;
    var current = null;

    var lessonButtons = page.querySelectorAll("[data-lesson]");
    var countEl = page.querySelector("[data-lesson-count]");
    var people = page.querySelectorAll("[data-person]");

    function markOf(regId, lessonId) {
        var own = marks[regId];
        if (!own || !(lessonId in own)) {
            return null;
        }
        return own[lessonId];
    }

    function setMark(regId, lessonId, value) {
        marks[regId] = marks[regId] || {};
        if (value === null) {
            delete marks[regId][lessonId];
        } else {
            marks[regId][lessonId] = value;
        }
    }

    function renderPerson(row) {
        var regId = row.getAttribute("data-person");
        var value = markOf(regId, current);
        row.querySelector('[data-mark="true"]').classList.toggle("is-yes", value === true);
        row.querySelector('[data-mark="false"]').classList.toggle("is-no", value === false);
    }

    function renderCount() {
        var n = 0;
        people.forEach(function (row) {
            if (markOf(row.getAttribute("data-person"), current) === true) {
                n++;
            }
        });
        countEl.textContent = n;
    }

    function renderSummary(regId) {
        var row = document.querySelector('[data-summary="' + regId + '"]');
        if (!row) {
            return;
        }

        var attended = 0;
        row.querySelectorAll("[data-dot]").forEach(function (dot) {
            var value = markOf(regId, dot.getAttribute("data-dot"));
            dot.classList.toggle("is-yes", value === true);
            dot.classList.toggle("is-no", value === false);
            if (value === true) {
                attended++;
            }
        });

        row.querySelector("[data-summary-count]").textContent = attended;
        row.querySelector("[data-summary-percent]").textContent = data.total ? Math.round(attended * 100 / data.total) : 0;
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

        page.querySelectorAll("[data-lesson-info]").forEach(function (info) {
            info.hidden = info.getAttribute("data-lesson-info") !== current;
        });

        people.forEach(renderPerson);
        renderCount();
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
                renderPerson(row);
                renderCount();
                renderSummary(regId);
                row.classList.add("is-saving");

                var body = new FormData();
                body.append("registrationId", regId);
                body.append("sessionId", lessonId);
                body.append("attended", next === null ? "" : String(next));
                body.append("__RequestVerificationToken", token);

                fetch(data.markUrl, { method: "POST", body: body, credentials: "same-origin" })
                    .then(function (response) {
                        if (!response.ok) {
                            throw new Error("HTTP " + response.status);
                        }
                        return response.json();
                    })
                    .then(function (result) {
                        if (!result.ok) {
                            throw new Error(result.error || "Kaydedilemedi");
                        }
                    })
                    .catch(function (error) {
                        setMark(regId, lessonId, previous);
                        if (current === lessonId) {
                            renderPerson(row);
                            renderCount();
                        }
                        renderSummary(regId);
                        alert("Yoklama kaydedilemedi: " + error.message);
                    })
                    .finally(function () {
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
