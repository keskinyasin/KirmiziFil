/* ==========================================
   GÖRSEL HAZIRLAMA
   Telefon fotoğrafları çoğu zaman 5 MB'tan büyüktür. Yüklemeden önce
   uzun kenarı en fazla 2400 px olacak şekilde küçültür ve JPEG'e çevirir.
   Küçük görsellere dokunmaz. Kullanım: KFImage.prepare(file).then(function (f) { … })
========================================== */

(function () {
    "use strict";

    var MAX_SIDE = 2400;
    var MAX_BYTES = 1.5 * 1024 * 1024;
    var QUALITY = 0.86;

    function load(file) {
        if (window.createImageBitmap) {
            // from-image: telefon fotoğraflarındaki döndürme bilgisini uygular
            return createImageBitmap(file, { imageOrientation: "from-image" }).catch(function () {
                return loadWithImg(file);
            });
        }
        return loadWithImg(file);
    }

    function loadWithImg(file) {
        return new Promise(function (resolve, reject) {
            var url = URL.createObjectURL(file);
            var img = new Image();
            img.onload = function () {
                URL.revokeObjectURL(url);
                resolve(img);
            };
            img.onerror = function () {
                URL.revokeObjectURL(url);
                reject(new Error("Görsel okunamadı"));
            };
            img.src = url;
        });
    }

    function baseName(name) {
        return (name || "foto").replace(/\.[^.]+$/, "");
    }

    function prepare(file) {
        if (!file || !/^image\//.test(file.type) || file.type === "image/gif" || file.type === "image/svg+xml") {
            return Promise.resolve(file);
        }

        return load(file).then(function (image) {
            var w = image.width;
            var h = image.height;
            var scale = Math.min(1, MAX_SIDE / Math.max(w, h));
            var supported = /^image\/(jpeg|png|webp)$/.test(file.type);

            // Küçük ve desteklenen biçimdeyse olduğu gibi gönder (PNG saydamlığı korunur)
            if (scale === 1 && file.size <= MAX_BYTES && supported) {
                return file;
            }

            var canvas = document.createElement("canvas");
            canvas.width = Math.round(w * scale);
            canvas.height = Math.round(h * scale);
            var ctx = canvas.getContext("2d");
            ctx.fillStyle = "#ffffff";
            ctx.fillRect(0, 0, canvas.width, canvas.height);
            ctx.drawImage(image, 0, 0, canvas.width, canvas.height);

            if (image.close) {
                image.close();
            }

            return new Promise(function (resolve) {
                canvas.toBlob(function (blob) {
                    if (!blob) {
                        resolve(file);
                        return;
                    }
                    resolve(new File([blob], baseName(file.name) + ".jpg", { type: "image/jpeg" }));
                }, "image/jpeg", QUALITY);
            });
        }).catch(function () {
            // Okunamayan biçim (örn. bilgisayarda HEIC): olduğu gibi gönder, sunucu açıklayıcı hata döner
            return file;
        });
    }

    window.KFImage = { prepare: prepare };
})();
