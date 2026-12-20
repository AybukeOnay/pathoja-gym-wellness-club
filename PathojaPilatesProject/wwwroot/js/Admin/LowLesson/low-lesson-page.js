document.addEventListener("DOMContentLoaded", function () {
    const page = document.querySelector(".low-lessons"); if (!page) return;
    const form = document.getElementById("low-send-form"), dialog = document.getElementById("low-preview-dialog"), body = document.getElementById("low-preview-body");
    const all = document.getElementById("low-all-filtered"), checks = Array.from(form.querySelectorAll("[data-low-member]"));
    const preview = document.getElementById("low-preview-button"), confirm = document.getElementById("low-send-confirm");
    let busy = false, pending;
    const notify = message => window.showAdminToast(message, "error");
    function update() {
        checks.forEach(c => c.disabled = all.checked || busy);
        document.getElementById("low-selection").textContent = all.checked ? "Filtreye uyan tüm üyeler seçildi." : `${checks.filter(c => c.checked).length} üye seçildi.`;
        pending = null;
    }
    form.addEventListener("submit", e => e.preventDefault());
    all.addEventListener("change", update);
    document.getElementById("low-page-all").addEventListener("change", e => { checks.forEach(c => c.checked = e.target.checked); update(); });
    checks.forEach(c => c.addEventListener("change", update)); form.addEventListener("input", () => { pending = null; });
    dialog.addEventListener("click", e => { if (e.target.closest("[data-low-close]") && !busy) dialog.close(); });
    dialog.addEventListener("cancel", e => { if (busy) e.preventDefault(); });
    document.getElementById("low-refresh").addEventListener("click", () => location.reload());
    async function post(url, data) {
        const response = await fetch(url, { method: "POST", credentials: "same-origin", headers: { "Content-Type": "application/json", Accept: "application/json", RequestVerificationToken: form.querySelector('[name="__RequestVerificationToken"]').value }, body: JSON.stringify(data) });
        const result = response.headers.get("content-type")?.includes("application/json") ? await response.json() : null;
        if (!response.ok || response.redirected) throw Error(result?.message || "İşlem tamamlanamadı; oturumunuzu ve gönderim durumunu kontrol ediniz."); return result;
    }
    preview.addEventListener("click", async () => {
        if (busy) return;
        const request = { requestId: form.dataset.requestId, memberIds: checks.filter(c => c.checked).map(c => Number(c.value)), allFiltered: all.checked,
            branchId: form.dataset.branch ? Number(form.dataset.branch) : null, threshold: Number(form.dataset.threshold), search: form.dataset.search,
            channel: Number(document.getElementById("low-channel").value), subject: document.getElementById("low-subject").value, note: document.getElementById("low-note").value };
        busy = true; preview.disabled = true;
        try {
            const result = await post(page.dataset.previewUrl, request); pending = { ...request, previewHash: result.hash }; body.replaceChildren();
            const count = document.createElement("p"); count.textContent = `${result.recipients.length} üyeye gönderilecek. İletişim bilgisi eksik ${result.skipped.length} üye atlandı.`; body.append(count);
            result.recipients.forEach(r => { const article = document.createElement("article"), title = document.createElement("strong"), text = document.createElement("pre"); title.textContent = r.name + " · " + r.recipient; text.textContent = r.body; article.append(title, text); body.append(article); });
            result.skipped.forEach(message => { const item = document.createElement("p"); item.textContent = message; body.append(item); });
            confirm.disabled = result.recipients.length === 0; dialog.showModal();
        } catch (e) { notify(e.message); } finally { busy = false; preview.disabled = false; }
    });
    confirm.addEventListener("click", async () => {
        if (busy || !pending) return; busy = true; confirm.disabled = true;
        try { const result = await post(page.dataset.sendUrl, pending); dialog.close(); window.showAdminToast(result.message); pending = null; setTimeout(() => location.reload(), 1500); }
        catch (e) { notify(e.message); } finally { busy = false; confirm.disabled = false; }
    }); update();
});
