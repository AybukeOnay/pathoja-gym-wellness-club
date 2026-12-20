// EKLENEN: ders ret/iptal gerekçe penceresi; durum ve yetki sunucuda tekrar kontrol edilir.
document.addEventListener("DOMContentLoaded", function () {
    const dialog = document.getElementById("lesson-reason-dialog");
    if (!dialog) return;
    const form = dialog.querySelector("form");
    const text = document.getElementById("lesson-reason-text");
    const title = document.getElementById("lesson-reason-title");
    const submit = document.getElementById("lesson-reason-submit");
    const error = document.getElementById("lesson-reason-error");
    const close = dialog.querySelector("[data-reason-close]");
    const refresh = dialog.querySelector("[data-reason-refresh]");
    let target = null;
    let busy = false;
    let stale = false;
    function update() { submit.disabled = busy || stale || text.value.trim().length < 5; }
    document.addEventListener("click", function (event) {
        const button = event.target.closest("[data-reason-action]");
        if (!button || busy) return;
        target = { url: button.dataset.url, id: Number(button.dataset.id), revision: Number(button.dataset.revision) };
        title.textContent = button.dataset.title;
        text.value = ""; error.textContent = ""; stale = false; refresh.hidden = true;
        update(); dialog.showModal(); text.focus();
    });
    text.addEventListener("input", update);
    close.addEventListener("click", function () { if (!busy) dialog.close(); });
    refresh.addEventListener("click", function () { window.location.reload(); });
    dialog.addEventListener("cancel", function (event) { if (busy) event.preventDefault(); });
    form.addEventListener("submit", async function (event) {
        event.preventDefault();
        if (busy || stale || !target || text.value.trim().length < 5) return;
        busy = true; text.disabled = true; close.disabled = true; update();
        error.textContent = "";
        try {
            const response = await fetch(target.url, {
                method: "POST", credentials: "same-origin",
                headers: {
                    "Content-Type": "application/json", "Accept": "application/json",
                    "RequestVerificationToken": form.querySelector('[name="__RequestVerificationToken"]').value
                },
                body: JSON.stringify({ id: target.id, revision: target.revision, reason: text.value.trim() })
            });
            if (response.redirected || response.status === 401 || response.status === 403)
                throw new Error("Oturum veya işlem yetkiniz geçerli değil. Sayfayı yenileyiniz.");
            const type = response.headers.get("content-type") || "";
            const result = type.includes("application/json") ? await response.json() : null;
            if (response.status === 409) { stale = true; refresh.hidden = false; }
            if (!response.ok || !result?.success) throw new Error(result?.message || "İşlem tamamlanamadı.");
            window.location.reload();
        } catch (exception) {
            error.textContent = exception.message || "İşlem tamamlanamadı.";
            window.showAdminToast(error.textContent, "error");
        } finally {
            busy = false; text.disabled = false; close.disabled = false; update();
        }
    });
});
