/* ==========================================
   BLOG EDİTÖRÜ (Quill 2)
   Yalnızca sitenin izin verdiği biçimler açık: ara başlık (h2, h3), kalın, italik,
   altı/üstü çizili, hizalama, liste, alıntı, bağlantı, görsel, üst simge ve dipnot.
   Yazı tipi, punto ve renk yok; her yazı sitede aynı tipografiyle görünür.
========================================== */

(function () {
    "use strict";

    var form = document.getElementById("blog-form");

    if (!form || !window.Quill) {
        return;
    }

    var uploadUrl = form.getAttribute("data-upload-url");
    var tokenInput = form.querySelector('input[name="__RequestVerificationToken"]');
    var token = tokenInput ? tokenInput.value : "";

    // Hizalama sınıf yerine style="text-align: …" olarak yazılsın (sitedeki temizleyici bunu tanır).
    Quill.register(Quill.import("attributors/style/align"), true);

    // Dipnot: <small>
    var Inline = Quill.import("blots/inline");

    class FootnoteBlot extends Inline { }
    FootnoteBlot.blotName = "small";
    FootnoteBlot.tagName = "SMALL";
    Quill.register(FootnoteBlot);

    function upload(file) {
        var prepared = window.KFImage ? window.KFImage.prepare(file) : Promise.resolve(file);

        return prepared.then(function (picked) {
            var data = new FormData();
            data.append("file", picked, picked.name || "foto.jpg");

            return fetch(uploadUrl, {
                method: "POST",
                body: data,
                headers: { "RequestVerificationToken": token },
                credentials: "same-origin"
            });
        }).then(function (response) {
            return response.json().catch(function () { return {}; }).then(function (json) {
                if (!response.ok || !json.url) {
                    throw new Error(json.error || "Görsel yüklenemedi.");
                }

                return json.url;
            });
        });
    }

    // Bir editör kur: Türkçe içerik (#editor) ve varsa İngilizce içerik (#editor-en) için ayrı ayrı.
    function build(selector, contentInputId, placeholderText) {
        if (!document.querySelector(selector)) {
            return null;
        }

        function insertImages(range, files) {
            var index = range ? range.index : quill.getLength();

            files.forEach(function (file) {
                upload(file)
                    .then(function (url) {
                        quill.insertEmbed(index, "image", url, "user");
                        quill.setSelection(index + 1, 0, "silent");
                        index += 1;
                    })
                    .catch(function (error) {
                        alert(error.message);
                    });
            });
        }

        function pickImage() {
            var input = document.createElement("input");
            input.type = "file";
            input.accept = "image/*";

            input.addEventListener("change", function () {
                if (input.files && input.files.length) {
                    insertImages(quill.getSelection(true), Array.prototype.slice.call(input.files));
                }
            });

            input.click();
        }

        var quill = new Quill(selector, {
            theme: "snow",
            placeholder: placeholderText,
            formats: [
                "header", "bold", "italic", "underline", "strike", "align",
                "list", "blockquote", "link", "image", "script", "small"
            ],
            modules: {
                toolbar: {
                    container: [
                        [{ header: [2, 3, false] }],
                        ["bold", "italic", "underline", "strike"],
                        [{ align: [] }],
                        [{ list: "ordered" }, { list: "bullet" }],
                        ["blockquote", "link", "image"],
                        [{ script: "super" }, "small"],
                        ["clean"]
                    ],
                    handlers: { image: pickImage }
                },
                // Sürüklenen/yapıştırılan görseller de sunucuya yüklensin (base64 gömülmesin).
                uploader: {
                    mimetypes: ["image/jpeg", "image/png", "image/webp"],
                    handler: function (range, files) {
                        insertImages(range, files);
                    }
                }
            }
        });

        // Araç çubuğu: Türkçe ipuçları ve "Dipnot" düğmesi
        var titles = {
            ".ql-header": "Başlık düzeyi",
            ".ql-bold": "Kalın",
            ".ql-italic": "İtalik",
            ".ql-underline": "Altı çizili",
            ".ql-strike": "Üstü çizili",
            ".ql-align": "Hizalama",
            '.ql-list[value="ordered"]': "Numaralı liste",
            '.ql-list[value="bullet"]': "Madde işaretli liste",
            ".ql-blockquote": "Alıntı",
            ".ql-link": "Bağlantı",
            ".ql-image": "Görsel ekle",
            '.ql-script[value="super"]': "Üst simge (dipnot numarası)",
            ".ql-small": "Dipnot metni",
            ".ql-clean": "Biçimi temizle"
        };

        var toolbar = quill.getModule("toolbar").container;

        Object.keys(titles).forEach(function (selector) {
            toolbar.querySelectorAll(selector).forEach(function (el) {
                el.setAttribute("title", titles[selector]);
                el.setAttribute("aria-label", titles[selector]);
            });
        });

        var smallButton = toolbar.querySelector(".ql-small");
        if (smallButton) {
            smallButton.textContent = "Dipnot";
        }

        // Editördeki değişiklik "kaydedilmemiş değişiklik" sayılsın (uyarıyı content-form.js gösterir).
        quill.on("text-change", function (delta, old, source) {
            if (source === "user") {
                form.dispatchEvent(new Event("input"));
            }
        });

        // Gönderirken editör içeriğini gizli alana yaz
        var contentInput = document.getElementById(contentInputId);

        form.addEventListener("submit", function () {
            var isEmpty = quill.getText().trim().length === 0 && !quill.root.querySelector("img");
            contentInput.value = isEmpty ? "" : quill.getSemanticHTML().replace(/&nbsp;/g, " ");
        });

        return quill;
    }

    build("#editor", "content-input", "Yazmaya başla…");
    build("#editor-en", "content-input-en", "English content (leave empty to show the Turkish text)…");
})();
