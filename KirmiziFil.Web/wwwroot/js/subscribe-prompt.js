/* ==========================================
   ABONELİK DAVETİ
   - Yalnızca mobilde (768px altı) gösterilir
   - Sayfa açıldıktan birkaç saniye sonra alttan açılır
   - "Şimdi Değil" / kapat: 14 gün boyunca tekrar gösterilmez
   - "Üye Ol": 1 yıl boyunca tekrar gösterilmez
========================================== */

document.addEventListener('DOMContentLoaded', function () {
    const prompt = document.getElementById('subscribePrompt');

    if (!prompt) return;

    const STORAGE_KEY = 'kf-subscribe-prompt-until';
    const SHOW_DELAY_MS = 6000;
    const DAY_MS = 24 * 60 * 60 * 1000;
    const DISMISS_DAYS = 14;
    const ACCEPT_DAYS = 365;

    const isMobile = window.matchMedia('(max-width: 767.98px)').matches;

    if (!isMobile || isSnoozed()) return;

    function isSnoozed() {
        try {
            const until = Number(localStorage.getItem(STORAGE_KEY));
            return until > Date.now();
        } catch (e) {
            return false;
        }
    }

    function snooze(days) {
        try {
            localStorage.setItem(STORAGE_KEY, String(Date.now() + days * DAY_MS));
        } catch (e) {
            // localStorage kullanılamıyorsa sadece bu oturumda kapanır
        }
    }

    function show() {
        prompt.hidden = false;

        // hidden kalktıktan sonraki karede animasyonu başlat
        requestAnimationFrame(function () {
            requestAnimationFrame(function () {
                prompt.classList.add('is-visible');
            });
        });

        document.addEventListener('keydown', onKeydown);
    }

    function hide(days) {
        snooze(days);
        prompt.classList.remove('is-visible');
        document.removeEventListener('keydown', onKeydown);

        setTimeout(function () {
            prompt.hidden = true;
        }, 400);
    }

    function onKeydown(event) {
        if (event.key === 'Escape') {
            hide(DISMISS_DAYS);
        }
    }

    prompt.querySelectorAll('[data-subscribe-dismiss]').forEach(function (button) {
        button.addEventListener('click', function () {
            hide(DISMISS_DAYS);
        });
    });

    const acceptLink = prompt.querySelector('[data-subscribe-accept]');

    if (acceptLink) {
        acceptLink.addEventListener('click', function () {
            snooze(ACCEPT_DAYS);
        });
    }

    setTimeout(show, SHOW_DELAY_MS);
});
