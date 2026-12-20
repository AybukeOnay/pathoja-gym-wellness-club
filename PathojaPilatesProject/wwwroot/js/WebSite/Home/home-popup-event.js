document.addEventListener("DOMContentLoaded", function () {
    const element = document.getElementById("homePopupEventModal");

    if (!element || !window.bootstrap?.Modal) return;

    const image = element.querySelector(".home-popup-event-image");
    const expiresAt = Date.parse(element.dataset.expiresAt);

    if (!image || !Number.isFinite(expiresAt) || Date.now() >= expiresAt) {
        return;
    }

    const modal = new bootstrap.Modal(element, {
        backdrop: true,
        keyboard: true
    });

    let showTimer;
    let expiryTimer;

    function checkExpiry() {
        const remaining = expiresAt - Date.now();

        if (remaining <= 0) {
            window.clearTimeout(showTimer);
            modal.hide();
            return;
        }

        // Uzun tarih aralıklarında setTimeout sınırını aşma.
        expiryTimer = window.setTimeout(
            checkExpiry,
            Math.min(remaining, 2147483647)
        );
    }

    function showWhenReady() {
        // Görsel yüklenmediyse boş bir pencere açma.
        if (!image.naturalWidth || Date.now() >= expiresAt) return;

        showTimer = window.setTimeout(function () {
            if (Date.now() < expiresAt &&
                !document.querySelector(".modal.show")) {
                modal.show();
            }
        }, 500);
    }

    if (image.complete) {
        showWhenReady();
    } else {
        image.addEventListener("load", showWhenReady, { once: true });
    }

    image.addEventListener("error", function () {
        window.clearTimeout(showTimer);
        window.clearTimeout(expiryTimer);
        modal.hide();
    }, { once: true });

    // Sayfa açık kalsa da kampanya bitiminde kapanır.
    checkExpiry();

    document.addEventListener("visibilitychange", function () {
        if (!document.hidden && Date.now() >= expiresAt) {
            window.clearTimeout(showTimer);
            modal.hide();
        }
    });
});