/* ==========================================
   BLOG'A YAZI GÖNDER (/blog/yaz)
   Karakter ve kelime sayacı; büyük fotoğrafı yüklemeden önce küçültür.
========================================== */

(function () {
    "use strict";

    var form = document.querySelector("form[data-blog-write]");

    if (!form) {
        return;
    }

    var text = form.querySelector("textarea[data-count]");
    var output = form.querySelector("[data-count-output]");

    function format(template, a, b) {
        return template.replace("{0}", a).replace("{1}", b);
    }

    function update() {
        var value = text.value.trim();
        var chars = value.length;
        var words = value ? value.split(/\s+/).length : 0;
        var min = parseInt(output.getAttribute("data-min"), 10) || 0;

        output.textContent = chars < min
            ? format(output.getAttribute("data-short"), min, chars)
            : format(output.getAttribute("data-template"), chars.toLocaleString(), words.toLocaleString());
        output.classList.toggle("is-short", chars > 0 && chars < min);
    }

    if (text && output) {
        text.addEventListener("input", update);
        update();
    }

    // Telefon fotoğrafları 5 MB'ı aşabilir: tarayıcıda küçült (en fazla 2400 px, JPEG)
    var photo = form.querySelector("input[type=file][name=photo]");

    if (!photo || !window.createImageBitmap || !window.DataTransfer) {
        return;
    }

    var MAX_SIDE = 2400;
    var MAX_BYTES = 1.5 * 1024 * 1024;

    photo.addEventListener("change", function () {
        var file = photo.files[0];

        if (!file || !/^image\/(jpeg|png|webp)$/.test(file.type)) {
            return;
        }

        createImageBitmap(file, { imageOrientation: "from-image" }).then(function (image) {
            var scale = Math.min(1, MAX_SIDE / Math.max(image.width, image.height));

            if (scale === 1 && file.size <= MAX_BYTES) {
                return;
            }

            var canvas = document.createElement("canvas");
            canvas.width = Math.round(image.width * scale);
            canvas.height = Math.round(image.height * scale);
            var ctx = canvas.getContext("2d");
            ctx.fillStyle = "#ffffff";
            ctx.fillRect(0, 0, canvas.width, canvas.height);
            ctx.drawImage(image, 0, 0, canvas.width, canvas.height);

            canvas.toBlob(function (blob) {
                if (!blob) {
                    return;
                }
                var dt = new DataTransfer();
                dt.items.add(new File([blob], file.name.replace(/\.[^.]+$/, "") + ".jpg", { type: "image/jpeg" }));
                photo.files = dt.files;
            }, "image/jpeg", 0.86);
        }).catch(function () { /* olduğu gibi gönderilir; sunucu açıklayıcı hata döner */ });
    });
})();
