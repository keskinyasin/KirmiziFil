/* ==========================================
   PAYLAŞIMA HAZIRLA
   Instagram gönderi (1080×1350) ve hikâye (1080×1920) görsellerini canvas ile çizer,
   metin kopyalama, X karakter sayacı ve paylaşım bağlantılarını yönetir.
========================================== */

(function () {
    "use strict";

    var dataEl = document.getElementById("share-kit-data");
    if (!dataEl) {
        return;
    }

    var data = JSON.parse(dataEl.textContent);
    var errorEl = document.querySelector("[data-share-error]");

    var PALETTE = {
        red: { band: "#C94F3D", deep: "#8E3326", text: "#FFFFFF", soft: "rgba(255,255,255,0.82)" },
        green: { band: "#4F8065", deep: "#2F5240", text: "#FFFFFF", soft: "rgba(255,255,255,0.82)" },
        yellow: { band: "#C9971F", deep: "#8A6510", text: "#1C1B18", soft: "rgba(28,27,24,0.78)" },
        blue: { band: "#3D6BA3", deep: "#264673", text: "#FFFFFF", soft: "rgba(255,255,255,0.82)" }
    };
    var colors = PALETTE[data.color] || PALETTE.red;

    var HEADING = '"League Spartan", "Inter", sans-serif';
    var BODY = '"Inter", sans-serif';

    // ---------------- Yardımcılar ----------------

    function showError(message) {
        if (errorEl) {
            errorEl.textContent = message;
            errorEl.hidden = false;
        }
    }

    function loadImage(src) {
        return new Promise(function (resolve) {
            if (!src) {
                resolve(null);
                return;
            }
            var img = new Image();
            // Başka sitedeki görseller canvas'ı "kirletir"; aynı sitedekiler sorunsuz.
            if (/^https?:\/\//i.test(src) && src.indexOf(location.origin) !== 0) {
                img.crossOrigin = "anonymous";
            }
            img.onload = function () { resolve(img); };
            img.onerror = function () { resolve(null); };
            img.src = src;
        });
    }

    function parseFocus(focus) {
        var m = /(-?[\d.]+)%\s+(-?[\d.]+)%/.exec(focus || "");
        return m ? { x: +m[1] / 100, y: +m[2] / 100 } : { x: 0.5, y: 0.5 };
    }

    /** Görseli kutuyu dolduracak şekilde, odak noktasına göre kırparak çizer. */
    function drawCover(ctx, img, x, y, w, h, focus) {
        var s = Math.max(w / img.naturalWidth, h / img.naturalHeight);
        var dw = img.naturalWidth * s;
        var dh = img.naturalHeight * s;
        ctx.drawImage(img, x + (w - dw) * focus.x, y + (h - dh) * focus.y, dw, dh);
    }

    /** Görselin tamamını gösterir; boşluğu aynı görselin bulanık hâliyle doldurur. */
    function drawContain(ctx, img, x, y, w, h) {
        ctx.save();
        ctx.beginPath();
        ctx.rect(x, y, w, h);
        ctx.clip();
        ctx.filter = "blur(40px) brightness(0.85)";
        drawCover(ctx, img, x - 60, y - 60, w + 120, h + 120, { x: 0.5, y: 0.5 });
        ctx.filter = "none";
        ctx.restore();

        var s = Math.min(w / img.naturalWidth, h / img.naturalHeight);
        var dw = img.naturalWidth * s;
        var dh = img.naturalHeight * s;
        ctx.drawImage(img, x + (w - dw) / 2, y + (h - dh) / 2, dw, dh);
    }

    /** Görsel yoksa: koyu renk zemin ve ortada fil. */
    function drawPlaceholder(ctx, logo, x, y, w, h) {
        ctx.fillStyle = colors.deep;
        ctx.fillRect(x, y, w, h);
        if (logo) {
            var lw = Math.min(w * 0.55, 600);
            var lh = lw * logo.naturalHeight / logo.naturalWidth;
            ctx.globalAlpha = 0.9;
            ctx.drawImage(logo, x + (w - lw) / 2, y + (h - lh) / 2, lw, lh);
            ctx.globalAlpha = 1;
        }
    }

    /** Metni verilen genişliğe sığacak satırlara böler. */
    function wrap(ctx, text, maxWidth) {
        var words = String(text || "").split(/\s+/).filter(Boolean);
        var lines = [];
        var line = "";
        words.forEach(function (word) {
            var test = line ? line + " " + word : word;
            if (ctx.measureText(test).width <= maxWidth || !line) {
                line = test;
            } else {
                lines.push(line);
                line = word;
            }
        });
        if (line) {
            lines.push(line);
        }
        return lines;
    }

    /** En fazla maxLines satır; sığmazsa son satırı "…" ile keser. */
    function clamp(ctx, lines, maxLines, maxWidth) {
        if (lines.length <= maxLines) {
            return lines;
        }
        var kept = lines.slice(0, maxLines);
        var last = kept[maxLines - 1];
        while (last.length > 1 && ctx.measureText(last + "…").width > maxWidth) {
            last = last.slice(0, -1);
        }
        kept[maxLines - 1] = last.trimEnd() + "…";
        return kept;
    }

    /** Başlığı büyükten küçüğe dener; maxLines satıra sığan ilk boyutu seçer. */
    function fitTitle(ctx, text, maxWidth, maxLines, sizes) {
        for (var i = 0; i < sizes.length; i++) {
            ctx.font = "700 " + sizes[i] + "px " + HEADING;
            var lines = wrap(ctx, text, maxWidth);
            if (lines.length <= maxLines) {
                return { size: sizes[i], lines: lines };
            }
        }
        var size = sizes[sizes.length - 1];
        ctx.font = "700 " + size + "px " + HEADING;
        return { size: size, lines: clamp(ctx, wrap(ctx, text, maxWidth), maxLines, maxWidth) };
    }

    function letterSpaced(ctx, text, x, y, spacing) {
        if ("letterSpacing" in ctx) {
            ctx.letterSpacing = spacing + "px";
            ctx.fillText(text, x, y);
            ctx.letterSpacing = "0px";
            return;
        }
        ctx.fillText(text, x, y);
    }

    function drawCancelledRibbon(ctx, width) {
        ctx.save();
        ctx.translate(width - 230, 200);
        ctx.rotate(Math.PI / 4);
        ctx.fillStyle = "#1C1B18";
        ctx.fillRect(-420, -50, 840, 100);
        ctx.fillStyle = "#FFFFFF";
        ctx.font = "700 52px " + HEADING;
        ctx.textAlign = "center";
        ctx.textBaseline = "middle";
        ctx.fillText("İPTAL EDİLDİ", 0, 6);
        ctx.restore();
    }

    // ---------------- Çizim ----------------

    function draw(canvas, kind, cover, logo) {
        var ctx = canvas.getContext("2d");
        var W = canvas.width;
        var H = canvas.height;
        var isStory = kind === "story";
        var pad = 80;
        var imageH = isStory ? 900 : 720;
        var textWidth = W - pad * 2;

        ctx.clearRect(0, 0, W, H);
        ctx.textBaseline = "alphabetic";
        ctx.textAlign = "left";

        // Görsel alanı
        if (cover) {
            if (data.contain) {
                drawContain(ctx, cover, 0, 0, W, imageH);
            } else {
                drawCover(ctx, cover, 0, 0, W, imageH, parseFocus(data.focus));
            }
        } else {
            drawPlaceholder(ctx, logo, 0, 0, W, imageH);
        }

        // Renkli bant
        ctx.fillStyle = colors.band;
        ctx.fillRect(0, imageH, W, H - imageH);

        // Gönderide fil rozeti görselle bandın birleştiği yerde, sağda
        if (!isStory && logo) {
            var r = 74;
            var cx = W - pad - r;
            ctx.fillStyle = "#EFD19B";
            ctx.beginPath();
            ctx.arc(cx, imageH, r, 0, Math.PI * 2);
            ctx.fill();
            var bw = r * 1.45;
            var bh = bw * logo.naturalHeight / logo.naturalWidth;
            ctx.drawImage(logo, cx - bw / 2, imageH - bh / 2 + 4, bw, bh);
        }

        var y = imageH + (isStory ? 110 : 100);

        // Üst etiket (ATÖLYE · …)
        ctx.fillStyle = colors.soft;
        ctx.font = "600 " + (isStory ? 34 : 30) + "px " + BODY;
        letterSpaced(ctx, (data.label || "").toLocaleUpperCase("tr-TR"), pad, y, 4);
        y += isStory ? 40 : 30;

        // Başlık
        var title = fitTitle(ctx, data.title, textWidth, 3, isStory ? [104, 92, 82, 72, 64] : [92, 82, 72, 64, 56]);
        ctx.fillStyle = colors.text;
        ctx.font = "700 " + title.size + "px " + HEADING;
        var lineH = Math.round(title.size * 1.05);
        title.lines.forEach(function (line) {
            y += lineH;
            ctx.fillText(line, pad, y);
        });

        // Tarih, yer, ücret
        var details = [data.dateLine, data.location].filter(Boolean);
        var extras = data.extras;
        var detailSize = isStory ? 40 : 34;
        y += isStory ? 50 : 34;

        ctx.font = "600 " + detailSize + "px " + BODY;
        ctx.fillStyle = colors.text;
        details.forEach(function (line) {
            y += Math.round(detailSize * 1.35);
            ctx.fillText(clamp(ctx, wrap(ctx, line, textWidth), 1, textWidth)[0], pad, y);
        });

        if (extras) {
            ctx.font = "500 " + detailSize + "px " + BODY;
            ctx.fillStyle = colors.soft;
            y += Math.round(detailSize * 1.35);
            ctx.fillText(clamp(ctx, wrap(ctx, extras, textWidth), 1, textWidth)[0], pad, y);
        }

        // Yer kaldıysa özet (özellikle blogda tarih yok, alan boş kalmasın)
        var footerTop = isStory ? H - 210 : H + 20;
        if (data.summary) {
            var sumSize = isStory ? 38 : 32;
            ctx.font = "400 " + sumSize + "px " + BODY;
            var sumLineH = Math.round(sumSize * 1.4);
            var gap = isStory ? 50 : 36;
            var room = Math.floor((footerTop - 60 - (y + gap)) / sumLineH);
            if (room >= 2) {
                ctx.fillStyle = colors.soft;
                y += gap;
                clamp(ctx, wrap(ctx, data.summary, textWidth), Math.min(room, 5), textWidth).forEach(function (line) {
                    y += sumLineH;
                    ctx.fillText(line, pad, y);
                });
            }
        }

        // Alt kısım (yalnız hikâyede): bağlantı ipucu, fil, ad ve alan adı
        if (isStory) {
            ctx.font = "600 36px " + BODY;
            var hint = data.fileName.indexOf("blog") === 0 ? "Yazının tamamı → bağlantıya dokun" : "Detaylar ve kayıt → bağlantıya dokun";
            var hw = ctx.measureText(hint).width + 64;
            var hy = footerTop - 30;
            ctx.fillStyle = colors.text;
            ctx.globalAlpha = 0.14;
            roundRect(ctx, pad, hy - 56, hw, 84, 42);
            ctx.fill();
            ctx.globalAlpha = 1;
            ctx.fillStyle = colors.text;
            ctx.fillText(hint, pad + 32, hy);
        }

        if (!isStory) {
            if (data.cancelled) {
                drawCancelledRibbon(ctx, W);
            }
            return;
        }

        var logoH = 84;
        var baseY = H - 90;
        var textX = pad;
        if (logo) {
            var logoW = logoH * logo.naturalWidth / logo.naturalHeight;
            // Fil kırmızı; kırmızı bantta görünsün diye arkasına açık bir daire
            ctx.fillStyle = "#EFD19B";
            ctx.beginPath();
            ctx.arc(pad + logoH / 2 + 6, baseY - logoH / 2 + 4, logoH / 2 + 16, 0, Math.PI * 2);
            ctx.fill();
            ctx.drawImage(logo, pad + 6 + logoH / 2 - logoW / 2, baseY - logoH + 4, logoW, logoH);
            textX = pad + logoH + 52;
        }
        ctx.fillStyle = colors.text;
        ctx.font = "700 44px " + HEADING;
        ctx.fillText("Kırmızı Fil", textX, baseY - 22);
        ctx.fillStyle = colors.soft;
        ctx.font = "500 30px " + BODY;
        ctx.fillText(data.domain || "", textX, baseY + 22);

        if (data.cancelled) {
            drawCancelledRibbon(ctx, W);
        }
    }

    function roundRect(ctx, x, y, w, h, r) {
        ctx.beginPath();
        ctx.moveTo(x + r, y);
        ctx.arcTo(x + w, y, x + w, y + h, r);
        ctx.arcTo(x + w, y + h, x, y + h, r);
        ctx.arcTo(x, y + h, x, y, r);
        ctx.arcTo(x, y, x + w, y, r);
        ctx.closePath();
    }

    function loadFonts() {
        if (!document.fonts || !document.fonts.load) {
            return Promise.resolve();
        }
        return Promise.all([
            document.fonts.load('700 80px "League Spartan"', "İĞŞÇÖÜığşçöü"),
            document.fonts.load('600 30px "Inter"', "İĞŞÇÖÜığşçöü"),
            document.fonts.load('500 30px "Inter"', "İĞŞÇÖÜığşçöü"),
            document.fonts.load('400 30px "Inter"', "İĞŞÇÖÜığşçöü")
        ]).catch(function () { /* yazı tipi yüklenemezse yedek yazı tipiyle çizer */ });
    }

    var canvases = document.querySelectorAll("[data-share-canvas]");
    var loaded = null;

    function redraw() {
        if (!loaded) {
            return;
        }
        canvases.forEach(function (canvas) {
            draw(canvas, canvas.getAttribute("data-share-canvas"), loaded.cover, loaded.logo);
        });
        cacheFiles();
    }

    // ---------------- Telefonda paylaş (Web Share) ----------------
    // Telefonun paylaşım menüsü açılır (Instagram, WhatsApp…). Tarayıcı paylaşımı dokunuşun hemen
    // ardından ister; bu yüzden görseller önceden dosyaya çevrilip hazır tutulur.

    var nativeButtons = document.querySelectorAll("[data-share-native]");
    var files = {};
    var cacheTimer = 0;
    var canShareFiles = (function () {
        try {
            return !!(navigator.canShare && navigator.canShare({ files: [new File(["x"], "x.png", { type: "image/png" })] }));
        } catch (e) {
            return false;
        }
    })();

    function cacheFiles() {
        if (!canShareFiles || !nativeButtons.length) {
            return;
        }
        clearTimeout(cacheTimer);
        cacheTimer = setTimeout(function () {
            canvases.forEach(function (canvas) {
                var kind = canvas.getAttribute("data-share-canvas");
                try {
                    canvas.toBlob(function (blob) {
                        if (blob) {
                            files[kind] = new File([blob], "kirmizifil-" + data.fileName + "-" + (kind === "story" ? "hikaye" : "gonderi") + ".png", { type: "image/png" });
                        }
                    }, "image/png");
                } catch (e) {
                    files[kind] = null; // başka siteden gelen görsel: indirme gibi paylaşım da olmaz
                }
            });
        }, 250);
    }

    var infoEl = document.querySelector("[data-share-info]");

    function showInfo(message) {
        if (infoEl) {
            infoEl.textContent = message;
            infoEl.hidden = false;
        }
    }

    nativeButtons.forEach(function (button) {
        if (!canShareFiles) {
            return;
        }

        button.hidden = false;

        button.addEventListener("click", function () {
            var kind = button.getAttribute("data-share-native");
            var file = files[kind];

            if (!file) {
                showError("Görsel henüz hazır değil; bir saniye sonra tekrar dene.");
                return;
            }

            // Instagram açıklamayı paylaşımdan almaz: metni panoya kopyala, orada yapıştırılır.
            var caption = document.getElementById("share-ig");
            if (caption && navigator.clipboard) {
                navigator.clipboard.writeText(caption.value).catch(function () { /* izin yoksa geç */ });
            }

            navigator.share({ files: [file] }).then(function () {
                showInfo("Instagram metni panoya kopyalandı; açıklama alanına basılı tutup yapıştır.");
            }).catch(function (error) {
                if (error && error.name !== "AbortError") {
                    showError("Paylaşım açılamadı: " + error.message + ". İndir'i kullanabilirsin.");
                }
            });
        });
    });

    Promise.all([loadFonts(), loadImage(data.image), loadImage(data.logo)]).then(function (results) {
        loaded = { cover: results[1], logo: results[2] };

        if (data.image && !loaded.cover) {
            showError("Kapak görseli yüklenemedi; görseller renkli zeminle hazırlandı.");
        }

        redraw();
    });

    // ---------------- Görseldeki yazılar (yalnız görseli değiştirir, kayda dokunmaz) ----------------

    var frame = 0;
    var dirty = false;
    document.querySelectorAll("[data-share-field]").forEach(function (field) {
        var key = field.getAttribute("data-share-field");
        data[key] = field.value;
        field.addEventListener("input", function () {
            data[key] = field.value;
            cancelAnimationFrame(frame);
            frame = requestAnimationFrame(redraw);
        });
    });

    var resetButton = document.querySelector("[data-share-reset]");
    if (resetButton) {
        var original = JSON.parse(JSON.stringify(data));
        resetButton.addEventListener("click", function () {
            document.querySelectorAll("[data-share-field]").forEach(function (field) {
                var key = field.getAttribute("data-share-field");
                data[key] = original[key];
                field.value = original[key] || "";
            });
            redraw();
        });
    }

    // ---------------- İndirme ----------------

    document.querySelectorAll("[data-share-download]").forEach(function (button) {
        button.addEventListener("click", function () {
            var kind = button.getAttribute("data-share-download");
            var canvas = document.querySelector('[data-share-canvas="' + kind + '"]');

            try {
                canvas.toBlob(function (blob) {
                    if (!blob) {
                        showError("Görsel oluşturulamadı.");
                        return;
                    }
                    var a = document.createElement("a");
                    a.href = URL.createObjectURL(blob);
                    a.download = "kirmizifil-" + data.fileName + "-" + (kind === "story" ? "hikaye" : "gonderi") + ".png";
                    document.body.appendChild(a);
                    a.click();
                    setTimeout(function () {
                        URL.revokeObjectURL(a.href);
                        a.remove();
                    }, 1000);
                }, "image/png");
            } catch (e) {
                showError("Kapak görseli başka bir siteden geldiği için tarayıcı indirmeye izin vermiyor. Görseli panele yükleyip tekrar dene.");
            }
        });
    });

    // ---------------- Kaydetmeden çıkma uyarısı ----------------

    var form = document.querySelector("[data-share-form]");
    if (form) {
        form.addEventListener("input", function () { dirty = true; });
        form.addEventListener("submit", function () { dirty = false; });
        window.addEventListener("beforeunload", function (e) {
            if (dirty) {
                e.preventDefault();
                e.returnValue = "";
            }
        });
    }

    // ---------------- Kopyalama ----------------

    function copyText(field, button) {
        var text = field.value;
        var done = function () {
            var original = button.textContent;
            button.textContent = "Kopyalandı ✓";
            setTimeout(function () { button.textContent = original; }, 1600);
        };

        if (navigator.clipboard && window.isSecureContext) {
            navigator.clipboard.writeText(text).then(done, function () {
                field.select();
                document.execCommand("copy");
                done();
            });
        } else {
            field.select();
            document.execCommand("copy");
            done();
        }
    }

    document.querySelectorAll("[data-copy]").forEach(function (button) {
        button.addEventListener("click", function () {
            var field = document.querySelector(button.getAttribute("data-copy"));
            if (field) {
                copyText(field, button);
            }
        });
    });

    // ---------------- X sayacı ve paylaşım bağlantıları ----------------

    var xText = document.querySelector("[data-x-text]");
    var xCounter = document.querySelector("[data-x-counter]");
    var xIntent = document.querySelector("[data-x-intent]");

    function xLength(text) {
        // X bağlantıları 23 karakter sayar
        return Array.from(text.replace(/https?:\/\/\S+/g, "xxxxxxxxxxxxxxxxxxxxxxx")).length;
    }

    function updateX() {
        if (!xText) {
            return;
        }
        var n = xLength(xText.value);
        xCounter.textContent = n + " / 280";
        xCounter.classList.toggle("is-over", n > 280);
        if (xIntent) {
            xIntent.href = "https://x.com/intent/post?text=" + encodeURIComponent(xText.value);
        }
    }

    if (xText) {
        xText.addEventListener("input", updateX);
        updateX();
    }

    var waText = document.querySelector("[data-wa-text]");
    var waIntent = document.querySelector("[data-wa-intent]");

    function updateWa() {
        waIntent.href = "https://wa.me/?text=" + encodeURIComponent(waText.value);
    }

    if (waText && waIntent) {
        waText.addEventListener("input", updateWa);
        updateWa();
    }
})();
