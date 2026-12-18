/* ==========================================
   GÖRSELLER (panel → Görseller)
   Dosya seçilince önizleme gösterir ve "Kaydet" düğmesini açar.
   - Fotoğraflar: KFImage.prepare ile küçültülür.
   - Logo: saydamlık korunsun diye yalnızca 5 MB'tan büyükse küçültülür.
   - Site simgesi: kare olarak ortadan kırpılır, 16/32/180/192/512 ve maskable boyutları
     tarayıcıda PNG olarak üretilip forma eklenir (sunucuda görsel işleme yok).
========================================== */

(function () {
    "use strict";

    var MAX_BYTES = 5 * 1024 * 1024;
    var ICON_SIZES = ["16", "32", "180", "192", "512"];

    function setFiles(input, files) {
        var dt = new DataTransfer();
        files.forEach(function (f) { dt.items.add(f); });
        input.files = dt.files;
    }

    function loadImage(file) {
        return new Promise(function (resolve, reject) {
            var url = URL.createObjectURL(file);
            var img = new Image();
            img.onload = function () { resolve(img); };
            img.onerror = function () { URL.revokeObjectURL(url); reject(); };
            img.src = url;
        });
    }

    function toPng(canvas, name) {
        return new Promise(function (resolve, reject) {
            canvas.toBlob(function (blob) {
                blob ? resolve(new File([blob], name, { type: "image/png" })) : reject();
            }, "image/png");
        });
    }

    // Ortadan kare kırpar; maskable: güvenli alan için %80'e küçültülüp beyaz zemine oturtulur
    function iconFile(img, size, maskable) {
        var side = Math.min(img.naturalWidth, img.naturalHeight);
        var sx = (img.naturalWidth - side) / 2;
        var sy = (img.naturalHeight - side) / 2;
        var canvas = document.createElement("canvas");
        canvas.width = canvas.height = size;
        var ctx = canvas.getContext("2d");
        ctx.imageSmoothingQuality = "high";

        if (maskable) {
            ctx.fillStyle = "#ffffff";
            ctx.fillRect(0, 0, size, size);
            var inner = Math.round(size * 0.8);
            var offset = Math.round((size - inner) / 2);
            ctx.drawImage(img, sx, sy, side, side, offset, offset, inner, inner);
        } else {
            ctx.drawImage(img, sx, sy, side, side, 0, 0, size, size);
        }

        return toPng(canvas, "icon-" + (maskable ? "maskable-512" : size) + ".png");
    }

    function buildIcons(form, file) {
        return loadImage(file).then(function (img) {
            var jobs = ICON_SIZES.map(function (s) { return iconFile(img, +s, false); });
            jobs.push(iconFile(img, 512, true));

            return Promise.all(jobs).then(function (files) {
                form.querySelectorAll("input[data-icon]").forEach(function (i) { i.remove(); });

                files.forEach(function (f) {
                    var input = document.createElement("input");
                    input.type = "file";
                    input.hidden = true;
                    input.name = f.name.replace(/\.png$/, "");
                    input.setAttribute("data-icon", "");
                    setFiles(input, [f]);
                    form.appendChild(input);
                });

                var warning = img.naturalWidth !== img.naturalHeight ? " Kare olmadığı için ortadan kırpıldı." : "";
                var small = Math.min(img.naturalWidth, img.naturalHeight) < 512 ? " Görsel küçük; simge bulanık görünebilir." : "";
                return { preview: URL.createObjectURL(files[4]), note: (warning + small).trim() };
            });
        });
    }

    function prepare(kind, file) {
        if (kind === "logo" && file.size <= MAX_BYTES) {
            return Promise.resolve(file);
        }
        return window.KFImage ? window.KFImage.prepare(file) : Promise.resolve(file);
    }

    document.querySelectorAll("form[data-site-image]").forEach(function (form) {
        var kind = form.getAttribute("data-site-image");
        var input = form.querySelector("input[type=file][name=file]");
        var save = form.querySelector("[data-save]");
        var status = form.querySelector("[data-status]");
        var card = form.closest(".admin-image");
        var preview = card.querySelector("[data-preview]");

        input.addEventListener("change", function () {
            var file = input.files[0];
            save.hidden = true;
            status.textContent = "";

            if (!file) {
                return;
            }

            if (!/^image\/(jpeg|png|webp)$/.test(file.type)) {
                status.textContent = "Yalnızca JPG, PNG veya WebP seçebilirsin.";
                input.value = "";
                return;
            }

            status.textContent = "Hazırlanıyor…";

            var job = kind === "icon"
                ? buildIcons(form, file).then(function (r) {
                    // Asıl dosya gönderilmez; yalnızca üretilen boyutlar
                    input.required = false;
                    setFiles(input, []);
                    return r;
                })
                : prepare(kind, file).then(function (prepared) {
                    if (prepared !== file) {
                        setFiles(input, [prepared]);
                    }
                    if (prepared.size > MAX_BYTES) {
                        throw new Error("Görsel en fazla 5 MB olabilir.");
                    }
                    return { preview: URL.createObjectURL(prepared), note: "" };
                });

            job.then(function (result) {
                preview.src = result.preview;
                preview.hidden = false;
                card.querySelectorAll(".admin-image__empty, .admin-image__logo").forEach(function (el) { el.hidden = true; });
                status.textContent = result.note || "Önizleme hazır. Kaydet'e bas.";
                save.hidden = false;
                save.focus();
            }).catch(function (e) {
                status.textContent = (e && e.message) || "Görsel okunamadı. Başka bir dosya dene.";
                input.required = true;
                input.value = "";
            });
        });

        form.addEventListener("submit", function () {
            save.disabled = true;
            save.textContent = "Kaydediliyor…";
        });
    });

    document.querySelectorAll("form[data-confirm]").forEach(function (form) {
        form.addEventListener("submit", function (e) {
            if (!window.confirm(form.getAttribute("data-confirm"))) {
                e.preventDefault();
            }
        });
    });
})();
