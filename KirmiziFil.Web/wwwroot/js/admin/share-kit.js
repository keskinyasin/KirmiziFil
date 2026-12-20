/* ==========================================
   PAYLAŞIMA HAZIRLA
   Instagram gönderi (1080×1350) ve hikâye (1080×1920) görsellerini canvas ile çizer.
   Düzenleyici: fotoğrafla renkli bant arasındaki sınır sürüklenir (başta kare), fotoğraf
   kaydırılır ve yakınlaştırılır, bant rengi marka paletinden seçilir, başlık boyutu ve hizası ayarlanır.
   Metin kopyalama, X karakter sayacı ve paylaşım bağlantılarını da yönetir.
========================================== */

(function () {
    "use strict";

    var dataEl = document.getElementById("share-kit-data");
    if (!dataEl) {
        return;
    }

    var data = JSON.parse(dataEl.textContent);
    var errorEl = document.querySelector("[data-share-error]");

    var CREAM = "#EFD19B";
    var PALETTE = {
        red: { band: "#C94F3D", deep: "#8E3326", text: "#FFFFFF", soft: "rgba(255,255,255,0.82)" },
        green: { band: "#4F8065", deep: "#2F5240", text: "#FFFFFF", soft: "rgba(255,255,255,0.82)" },
        yellow: { band: "#C9971F", deep: "#8A6510", text: "#1C1B18", soft: "rgba(28,27,24,0.78)" },
        blue: { band: "#3D6BA3", deep: "#264673", text: "#FFFFFF", soft: "rgba(255,255,255,0.82)" },
        petrol: { band: "#1C403D", deep: "#0D1F1D", text: "#FFFFFF", soft: "rgba(255,255,255,0.8)" },
        cream: { band: CREAM, deep: "#8A6510", text: "#1C1B18", soft: "rgba(28,27,24,0.75)" }
    };

    var HEADING = '"League Spartan", "Inter", sans-serif';
    var BODY = '"Inter", sans-serif';

    var SIZE = { post: { w: 1080, h: 1350 }, story: { w: 1080, h: 1920 } };
    var SQUARE = 1080;
    var MIN_SPLIT = 360;
    var MIN_BAND = 200;

    // Düzen (sunucudan gelen değerler: kayıtlı taslak ya da otomatik)
    var state = {
        color: PALETTE[data.color] ? data.color : "red",
        postSplit: data.postSplit || SQUARE,
        storySplit: data.storySplit || null, // boşsa gönderiyle aynı
        zoom: (data.zoom || 100) / 100,
        fx: (data.focusX == null ? 50 : data.focusX) / 100,
        fy: (data.focusY == null ? 50 : data.focusY) / 100,
        scale: (data.titleScale || 100) / 100,
        align: data.align === "center" ? "center" : "left"
    };

    function colors() {
        return PALETTE[state.color] || PALETTE.red;
    }

    function clampSplit(kind, value) {
        return Math.round(Math.min(SIZE[kind].h - MIN_BAND, Math.max(MIN_SPLIT, value)));
    }

    function splitOf(kind) {
        if (kind === "story" && state.storySplit != null) {
            return clampSplit("story", state.storySplit);
        }
        return clampSplit(kind, state.postSplit);
    }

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

    /** Fotoğrafın çizim ölçüsü: "tam sığdır" görsellerde kutunun içine, diğerlerinde kutuyu dolduracak kadar; üstüne yakınlaştırma. */
    function photoBox(img, w, h) {
        var fit = data.contain
            ? Math.min(w / img.naturalWidth, h / img.naturalHeight)
            : Math.max(w / img.naturalWidth, h / img.naturalHeight);
        var s = fit * state.zoom;
        return { w: img.naturalWidth * s, h: img.naturalHeight * s };
    }

    function drawPhoto(ctx, img, w, h) {
        var box = photoBox(img, w, h);

        ctx.save();
        ctx.beginPath();
        ctx.rect(0, 0, w, h);
        ctx.clip();

        // Fotoğraf alanı tam dolmuyorsa boşluğu aynı görselin bulanık hâliyle doldur
        if (box.w < w - 1 || box.h < h - 1) {
            var s = Math.max((w + 120) / img.naturalWidth, (h + 120) / img.naturalHeight);
            ctx.filter = "blur(40px) brightness(0.85)";
            ctx.drawImage(img, (w - img.naturalWidth * s) / 2, (h - img.naturalHeight * s) / 2, img.naturalWidth * s, img.naturalHeight * s);
            ctx.filter = "none";
        }

        ctx.drawImage(img, (w - box.w) * state.fx, (h - box.h) * state.fy, box.w, box.h);
        ctx.restore();
    }

    /** Görsel yoksa: koyu renk zemin ve ortada fil. */
    function drawPlaceholder(ctx, logo, w, h) {
        ctx.fillStyle = colors().deep;
        ctx.fillRect(0, 0, w, h);
        if (logo) {
            var lw = Math.min(w * 0.5, h * 0.8 * logo.naturalWidth / logo.naturalHeight, 600);
            var lh = lw * logo.naturalHeight / logo.naturalWidth;
            ctx.globalAlpha = 0.9;
            ctx.drawImage(logo, (w - lw) / 2, (h - lh) / 2, lw, lh);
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

    // Başlık satırları: kutuda Enter'a basılan yerden (eski kayıtlarda "|") alt satıra geçilir.
    // Satır başı yoksa ve başlıkta ":" varsa (örn. "Marangozluğa İlk Adım: 4 Haftalık Başlangıç Kursu") iki nokta üst üsteden sonra
    // alt satıra geçilir; böylesi 3 satırı aşarsa normal kırılır.
    var LINE_BREAK = /\s*(?:\r?\n|\|)\s*/;

    function splitTitle(ctx, title, maxWidth) {
        var text = String(title || "").trim();

        if (LINE_BREAK.test(text)) {
            return text.split(LINE_BREAK).filter(Boolean).reduce(function (all, part) {
                return all.concat(wrap(ctx, part, maxWidth));
            }, []);
        }

        var colon = text.match(/^(.{4,}?:)\s+(.{4,})$/);

        if (colon) {
            var lines = wrap(ctx, colon[1], maxWidth).concat(wrap(ctx, colon[2], maxWidth));
            if (lines.length <= 3) {
                return lines;
            }
        }

        return wrap(ctx, text, maxWidth);
    }

    function oneLine(ctx, text, maxWidth) {
        return clamp(ctx, wrap(ctx, text, maxWidth), 1, maxWidth)[0] || "";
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

    function roundRect(ctx, x, y, w, h, r) {
        ctx.beginPath();
        ctx.moveTo(x + r, y);
        ctx.arcTo(x + w, y, x + w, y + h, r);
        ctx.arcTo(x + w, y + h, x, y + h, r);
        ctx.arcTo(x, y + h, x, y, r);
        ctx.arcTo(x, y, x + w, y, r);
        ctx.closePath();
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

    // ---------------- Yazıların yerleşimi ----------------
    // Bant küçüldükçe sırayla: hikâyenin alt kısmı sadeleşir, başlık küçülür,
    // sonra ücret, yer ve tarih satırları gizlenir. Özet yalnızca yer kalırsa görünür.

    function layout(ctx, isStory, W, H, split) {
        var pad = 80;
        var maxW = W - pad * 2;
        var band = H - split;
        var label = (data.label || "").trim();
        var labelSize = isStory ? 34 : 30;
        var labelGap = isStory ? 40 : 30;
        var base = (isStory ? 104 : 92) * state.scale;
        var ds = isStory ? 40 : 34;
        var dLine = Math.round(ds * 1.35);
        var dGap = isStory ? 44 : 30;
        var top = split + (band < 420 ? (isStory ? 84 : 72) : (isStory ? 110 : 96));
        var raw = [
            { text: data.dateLine, weight: 600, soft: false },
            { text: data.location, weight: 600, soft: false },
            { text: data.extras, weight: 500, soft: true }
        ].filter(function (d) { return d.text && String(d.text).trim(); });

        // " | " satır başı (örn. günler | saat); uzun satır (adres) en fazla iki satıra kırılır
        var details = [];
        raw.forEach(function (d) {
            ctx.font = d.weight + " " + ds + "px " + BODY;
            String(d.text).split(LINE_BREAK).forEach(function (part) {
                if (!part.trim()) return;
                clamp(ctx, wrap(ctx, part.trim(), maxW), 2, maxW).forEach(function (line) {
                    details.push({ text: line, weight: d.weight, soft: d.soft });
                });
            });
        });

        var levels = isStory
            ? [{ hint: true, name: true, bottom: H - 300 }, { hint: false, name: true, bottom: H - 175 }, { hint: false, name: false, bottom: H - 60 }]
            : [{ hint: false, name: false, bottom: H - 50 }];

        function measure(size, count, bottom) {
            ctx.font = "700 " + size + "px " + HEADING;
            var lines = splitTitle(ctx, data.title, maxW);
            var lineH = Math.round(size * 1.05);
            var y = label ? top + labelGap : top - labelSize;
            y += Math.min(lines.length, 3) * lineH;
            if (count) {
                y += dGap + count * dLine;
            }
            return { size: size, lines: lines, lineH: lineH, count: count, end: y, fits: y <= bottom && lines.length <= 3 };
        }

        var found = null;
        var level = levels[levels.length - 1];
        var size;
        var m;

        // 1) Bütün satırlar, başlık en fazla biraz küçülerek; hikâyenin alt kısmı gerekirse sadeleşir
        for (var l = 0; l < levels.length && !found; l++) {
            for (size = base; size >= base * 0.78 && !found; size *= 0.95) {
                m = measure(size, details.length, levels[l].bottom);
                if (m.fits) {
                    found = m;
                    level = levels[l];
                }
            }
        }

        // 2) Başlık daha da küçülür, sonra alttan satırlar gizlenir
        for (var count = details.length; count >= 0 && !found; count--) {
            for (size = base; size >= base * 0.62 && !found; size *= 0.95) {
                m = measure(size, count, level.bottom);
                if (m.fits) {
                    found = m;
                }
            }
        }

        if (!found) {
            found = measure(base * 0.62, 0, level.bottom);
        }

        ctx.font = "700 " + found.size + "px " + HEADING;
        var titleLines = clamp(ctx, found.lines, 3, maxW);

        // Özet: yer kalırsa (en az iki satır)
        var summary = [];
        var sumSize = isStory ? 38 : 32;
        var sumLineH = Math.round(sumSize * 1.4);
        var sumGap = isStory ? 44 : 30;
        if (data.summary && String(data.summary).trim()) {
            var room = Math.floor((level.bottom - found.end - sumGap) / sumLineH);
            if (room >= 2) {
                ctx.font = "400 " + sumSize + "px " + BODY;
                summary = clamp(ctx, wrap(ctx, data.summary, maxW), Math.min(room, 5), maxW);
            }
        }

        return {
            pad: pad, maxW: maxW, top: top, label: label, labelSize: labelSize, labelGap: labelGap,
            size: found.size, lineH: found.lineH, title: titleLines, titleCut: found.lines.length > 3,
            details: details.slice(0, found.count), hidden: details.length - found.count,
            ds: ds, dLine: dLine, dGap: dGap,
            summary: summary, sumSize: sumSize, sumLineH: sumLineH, sumGap: sumGap,
            level: level
        };
    }

    // ---------------- Çizim ----------------

    function draw(canvas, kind, cover, logo) {
        var ctx = canvas.getContext("2d");
        var W = canvas.width;
        var H = canvas.height;
        var split = splitOf(kind);
        var c = colors();

        ctx.clearRect(0, 0, W, H);
        ctx.textBaseline = "alphabetic";
        ctx.textAlign = "left";

        // Fotoğraf alanı
        if (cover) {
            drawPhoto(ctx, cover, W, split);
        } else {
            drawPlaceholder(ctx, logo, W, split);
        }

        // Renkli bant
        ctx.fillStyle = c.band;
        ctx.fillRect(0, split, W, H - split);

        // Fil rozeti: fotoğrafla bandın birleştiği yerde, sağda
        if (logo) {
            var r = 74;
            var cx = W - 80 - r;
            ctx.fillStyle = state.color === "cream" ? "#FFFFFF" : CREAM;
            ctx.beginPath();
            ctx.arc(cx, split, r, 0, Math.PI * 2);
            ctx.fill();
            var bw = r * 1.45;
            var bh = bw * logo.naturalHeight / logo.naturalWidth;
            ctx.drawImage(logo, cx - bw / 2, split - bh / 2 + 4, bw, bh);
        }

        var L = layout(ctx, kind === "story", W, H, split);
        var center = state.align === "center";
        var x = center ? W / 2 : L.pad;
        ctx.textAlign = center ? "center" : "left";

        var y;
        if (L.label) {
            ctx.fillStyle = c.soft;
            // Rozetin altına taşmasın: uzun etiket ("KURS · 4 DERS · BAŞLANGIÇ SEVİYESİ") kesilmesin, yazı küçülsün
            var labelText = L.label.toLocaleUpperCase("tr-TR");
            var labelMax = center ? L.maxW - 340 : L.maxW - 190;
            var labelSize = L.labelSize;
            ctx.font = "600 " + labelSize + "px " + BODY;
            while (labelSize > 20 && ctx.measureText(labelText).width + labelText.length * 4 > labelMax) {
                labelSize -= 1;
                ctx.font = "600 " + labelSize + "px " + BODY;
            }
            letterSpaced(ctx, oneLine(ctx, labelText, labelMax), x, L.top, 4);
            y = L.top + L.labelGap;
        } else {
            y = L.top - L.labelSize;
        }

        ctx.fillStyle = c.text;
        ctx.font = "700 " + L.size + "px " + HEADING;
        L.title.forEach(function (line) {
            y += L.lineH;
            ctx.fillText(line, x, y);
        });

        if (L.details.length) {
            y += L.dGap;
            L.details.forEach(function (d) {
                ctx.font = d.weight + " " + L.ds + "px " + BODY;
                ctx.fillStyle = d.soft ? c.soft : c.text;
                y += L.dLine;
                ctx.fillText(oneLine(ctx, d.text, L.maxW), x, y);
            });
        }

        if (L.summary.length) {
            ctx.font = "400 " + L.sumSize + "px " + BODY;
            ctx.fillStyle = c.soft;
            y += L.sumGap;
            L.summary.forEach(function (line) {
                y += L.sumLineH;
                ctx.fillText(line, x, y);
            });
        }

        // Hikâyenin alt kısmı: bağlantı ipucu, ad ve alan adı (yer varsa)
        if (L.level.hint) {
            ctx.font = "600 36px " + BODY;
            var blog = data.fileName.indexOf("blog") === 0;
            var hint = data.english
                ? (blog ? "Read the full post → tap the link" : "Details & sign-up → tap the link")
                : (blog ? "Yazının tamamı → bağlantıya dokun" : "Detaylar ve kayıt → bağlantıya dokun");
            var hw = ctx.measureText(hint).width + 64;
            var hx = center ? (W - hw) / 2 : L.pad;
            var hy = H - 200;
            ctx.fillStyle = c.text;
            ctx.globalAlpha = 0.14;
            roundRect(ctx, hx, hy - 56, hw, 84, 42);
            ctx.fill();
            ctx.globalAlpha = 1;
            ctx.textAlign = "left";
            ctx.fillText(hint, hx + 32, hy);
            ctx.textAlign = center ? "center" : "left";
        }

        if (L.level.name) {
            ctx.fillStyle = c.text;
            ctx.font = "700 44px " + HEADING;
            ctx.fillText("Kırmızı Fil", x, H - 108);
            ctx.fillStyle = c.soft;
            ctx.font = "500 30px " + BODY;
            ctx.fillText(data.domain || "", x, H - 66);
        }

        ctx.textAlign = "left";

        if (data.cancelled) {
            drawCancelledRibbon(ctx, W);
        }

        report(kind, split, H, L);
    }

    /** Görselin altında: fotoğraf alanının oranı ve sığmayan satırlar. */
    function report(kind, split, H, L) {
        var el = document.querySelector('[data-share-fit="' + kind + '"]');
        if (!el) {
            return;
        }
        var warn = [];
        if (L.hidden) {
            warn.push(L.hidden + " satır sığmadı");
        }
        if (L.titleCut) {
            warn.push("başlık kısaldı");
        }
        el.textContent = "Fotoğraf %" + Math.round(split / H * 100) + (split === SQUARE ? " (kare)" : "");
        if (warn.length) {
            var w = document.createElement("span");
            w.className = "share-kit__warn";
            w.textContent = " · " + warn.join(", ");
            el.appendChild(w);
        }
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
    var frame = 0;
    var handles = [];

    function placeHandles() {
        handles.forEach(function (h) {
            var split = splitOf(h.kind);
            h.el.style.top = (split / SIZE[h.kind].h * 100) + "%";
            h.el.setAttribute("aria-valuenow", String(split));
        });
    }

    function redraw() {
        if (!loaded) {
            return;
        }
        canvases.forEach(function (canvas) {
            draw(canvas, canvas.getAttribute("data-share-canvas"), loaded.cover, loaded.logo);
        });
        placeHandles();
        cacheFiles();
    }

    function scheduleRedraw() {
        cancelAnimationFrame(frame);
        frame = requestAnimationFrame(redraw);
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
        }, 400);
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

    // ---------------- Düzenleyici ----------------

    var dirty = false;
    var form = document.querySelector("[data-share-form]");
    var separate = document.querySelector("[data-share-separate]");
    var zoomInput = document.querySelector("[data-share-zoom]");
    var scaleInput = document.querySelector("[data-share-scale]");

    /** Formdaki gizli alanlar: kaydedilince sunucuya gider. */
    function syncInputs() {
        var values = {
            ImageColor: state.color,
            PostSplit: state.postSplit,
            StorySplit: state.storySplit == null ? "" : state.storySplit,
            ImageZoom: Math.round(state.zoom * 100),
            ImageFocusX: Math.round(state.fx * 100),
            ImageFocusY: Math.round(state.fy * 100),
            TitleScale: Math.round(state.scale * 100),
            TextAlign: state.align
        };
        Object.keys(values).forEach(function (name) {
            var input = form && form.querySelector('input[type="hidden"][name="' + name + '"]');
            if (input) {
                input.value = values[name];
            }
        });
    }

    function setOutput(input, value) {
        var label = input.closest("label");
        var output = label && label.querySelector("output");
        if (output) {
            output.textContent = "%" + Math.round(value * 100);
        }
    }

    /** Kontrolleri duruma göre işaretler (yüklemede ve geri alınca). */
    function syncControls() {
        document.querySelectorAll("[data-share-color]").forEach(function (b) {
            b.setAttribute("aria-pressed", String(b.getAttribute("data-share-color") === state.color));
        });
        document.querySelectorAll("[data-share-align]").forEach(function (b) {
            b.setAttribute("aria-pressed", String(b.getAttribute("data-share-align") === state.align));
        });
        if (separate) {
            separate.checked = state.storySplit != null;
        }
        if (zoomInput) {
            zoomInput.value = state.zoom;
            setOutput(zoomInput, state.zoom);
        }
        if (scaleInput) {
            scaleInput.value = state.scale;
            setOutput(scaleInput, state.scale);
        }
    }

    function change() {
        syncInputs();
        dirty = true;
        scheduleRedraw();
    }

    function setSplit(kind, value) {
        if (separate && separate.checked) {
            if (kind === "story") {
                state.storySplit = clampSplit("story", value);
            } else {
                state.postSplit = clampSplit("post", value);
            }
        } else {
            // Ayrı değilse iki görselde fotoğraf alanı aynı yükseklikte (aynı kırpım)
            state.postSplit = clampSplit("post", value);
            state.storySplit = null;
        }
        change();
    }

    if (data.canEdit) {
        document.querySelectorAll("[data-share-frame]").forEach(function (frameEl) {
            var kind = frameEl.getAttribute("data-share-frame");
            var canvas = frameEl.querySelector("canvas");
            var handle = frameEl.querySelector("[data-share-split]");

            function toCanvas(e) {
                var r = canvas.getBoundingClientRect();
                return { x: (e.clientX - r.left) * canvas.width / r.width, y: (e.clientY - r.top) * canvas.height / r.height };
            }

            // Sınırı sürükle
            if (handle) {
                handles.push({ el: handle, kind: kind });
                handle.setAttribute("aria-valuemin", String(MIN_SPLIT));
                handle.setAttribute("aria-valuemax", String(SIZE[kind].h - MIN_BAND));

                handle.addEventListener("pointerdown", function (e) {
                    handle.setPointerCapture(e.pointerId);
                    e.preventDefault();
                });
                handle.addEventListener("pointermove", function (e) {
                    if (!handle.hasPointerCapture(e.pointerId)) {
                        return;
                    }
                    var v = toCanvas(e).y;
                    if (Math.abs(v - SQUARE) < 24) {
                        v = SQUARE; // kareye yapışır
                    }
                    setSplit(kind, v);
                });
                handle.addEventListener("keydown", function (e) {
                    if (e.key === "ArrowUp" || e.key === "ArrowDown") {
                        setSplit(kind, splitOf(kind) + (e.key === "ArrowUp" ? -20 : 20));
                        e.preventDefault();
                    }
                });
            }

            // Fotoğrafı kaydır
            var last = null;
            canvas.addEventListener("pointerdown", function (e) {
                var p = toCanvas(e);
                if (p.y < splitOf(kind) && loaded && loaded.cover) {
                    last = p;
                    canvas.setPointerCapture(e.pointerId);
                    canvas.classList.add("is-dragging");
                }
            });
            canvas.addEventListener("pointermove", function (e) {
                if (!last) {
                    return;
                }
                var p = toCanvas(e);
                var split = splitOf(kind);
                var box = photoBox(loaded.cover, canvas.width, split);
                var ox = canvas.width - box.w;
                var oy = split - box.h;
                if (Math.abs(ox) > 1) {
                    state.fx = Math.min(1, Math.max(0, state.fx + (p.x - last.x) / ox));
                }
                if (Math.abs(oy) > 1) {
                    state.fy = Math.min(1, Math.max(0, state.fy + (p.y - last.y) / oy));
                }
                last = p;
                change();
            });
            function stop() {
                last = null;
                canvas.classList.remove("is-dragging");
            }
            canvas.addEventListener("pointerup", stop);
            canvas.addEventListener("pointercancel", stop);
        });

        document.querySelectorAll("[data-share-color]").forEach(function (button) {
            button.addEventListener("click", function () {
                state.color = button.getAttribute("data-share-color");
                syncControls();
                change();
            });
        });

        document.querySelectorAll("[data-share-align]").forEach(function (button) {
            button.addEventListener("click", function () {
                state.align = button.getAttribute("data-share-align");
                syncControls();
                change();
            });
        });

        if (zoomInput) {
            zoomInput.addEventListener("input", function () {
                state.zoom = +zoomInput.value;
                setOutput(zoomInput, state.zoom);
                change();
            });
        }

        if (scaleInput) {
            scaleInput.addEventListener("input", function () {
                state.scale = +scaleInput.value;
                setOutput(scaleInput, state.scale);
                change();
            });
        }

        if (separate) {
            // İşaretlenince hikâye gönderinin ayarından başlar; kalkınca yine gönderiyle aynı olur
            separate.addEventListener("change", function () {
                state.storySplit = separate.checked ? clampSplit("story", state.postSplit) : null;
                change();
            });
        }

        var squareButton = document.querySelector("[data-share-square]");
        if (squareButton) {
            squareButton.addEventListener("click", function () {
                state.postSplit = SQUARE;
                state.storySplit = separate && separate.checked ? SQUARE : null;
                change();
            });
        }
    }

    syncControls();
    syncInputs();

    Promise.all([loadFonts(), loadImage(data.image), loadImage(data.logo)]).then(function (results) {
        loaded = { cover: results[1], logo: results[2] };

        if (data.image && !loaded.cover) {
            showError("Kapak görseli yüklenemedi; görseller renkli zeminle hazırlandı.");
        }

        redraw();
    });

    // ---------------- Görseldeki yazılar (yalnız görseli değiştirir, kayda dokunmaz) ----------------

    document.querySelectorAll("[data-share-field]").forEach(function (field) {
        var key = field.getAttribute("data-share-field");
        data[key] = field.value;
        field.addEventListener("input", function () {
            data[key] = field.value;
            scheduleRedraw();
        });
    });

    var resetButton = document.querySelector("[data-share-reset]");
    if (resetButton) {
        var original = JSON.parse(JSON.stringify(data));
        var originalState = JSON.parse(JSON.stringify(state));
        resetButton.addEventListener("click", function () {
            document.querySelectorAll("[data-share-field]").forEach(function (field) {
                var key = field.getAttribute("data-share-field");
                data[key] = original[key];
                field.value = original[key] || "";
            });
            Object.keys(originalState).forEach(function (key) {
                state[key] = originalState[key];
            });
            syncControls();
            syncInputs();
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
            var label = button.textContent;
            button.textContent = "Kopyalandı ✓";
            setTimeout(function () { button.textContent = label; }, 1600);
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
