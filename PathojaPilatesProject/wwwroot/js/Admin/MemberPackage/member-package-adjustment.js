document.addEventListener("DOMContentLoaded", function () {
    const panel = document.getElementById("package-adjustment-panel");
    const body = document.getElementById("package-adjustment-body");
    if (!panel || !body) return;
    let saving = false, loading;
    const notify = message => window.showAdminToast(message, "error");
    function close() { if (!saving) { loading?.abort(); panel.close(); } }
    panel.addEventListener("close", () => { if (!document.querySelector("dialog[open]")) document.body.classList.remove("admin-panel-open"); });
    panel.addEventListener("cancel", e => { if (saving) e.preventDefault(); else loading?.abort(); });
    document.addEventListener("click", e => {
        const button = e.target.closest("[data-package-adjust]");
        if (button) open(Number(button.dataset.packageAdjust));
    });
    panel.addEventListener("click", e => {
        if (e.target.closest("[data-adjustment-close]")) close();
        const history = e.target.closest("[data-adjustment-history]");
        if (history && !saving) open(Number(history.dataset.packageId), Number(history.dataset.adjustmentHistory));
    });
    async function open(id, historyPage = 1) {
        if (saving || !Number.isInteger(id) || id <= 0) return;
        loading?.abort(); loading = new AbortController();
        const url = new URL(panel.dataset.url, location.origin); url.searchParams.set("id", id); url.searchParams.set("historyPage", historyPage);
        body.textContent = "Yükleniyor…"; if (!panel.open) panel.showModal(); document.body.classList.add("admin-panel-open");
        try {
            const response = await fetch(url, { signal: loading.signal, credentials: "same-origin" });
            if (!response.ok || response.redirected) throw Error("Paket bilgileri yüklenemedi.");
            body.innerHTML = await response.text(); bindForm();
        } catch (e) { if (e.name !== "AbortError") { close(); notify(e.message); } }
    }
    function bindForm() {
        const form = body.querySelector("form"), type = form.querySelector("#adjustment-type");
        const lessons = form.querySelector("#adjustment-lessons"), amount = form.querySelector("#adjustment-amount");
        const remaining = form.querySelector("#adjustment-remaining"), remainingAmount = form.querySelector("#adjustment-remaining-amount");
        const reason = form.querySelector("#adjustment-reason"), submit = form.querySelector('[type="submit"]');
        const error = form.querySelector("[data-adjustment-error]");
        let amountEdited = false;
        const money = input => input.value !== "" && Number.isFinite(Number(input.value)) && input.validity.valid;
        const format = n => n.toLocaleString("tr-TR", { minimumFractionDigits: 2, maximumFractionDigits: 2 });
        function update() {
            const gift = type.value === "1", paid = type.value === "2", correction = type.value === "3";
            form.querySelector("[data-add-field]").hidden = correction; lessons.disabled = correction;
            form.querySelector("[data-paid-field]").hidden = !paid; amount.disabled = !paid;
            form.querySelector("[data-correction-field]").hidden = !correction; remaining.disabled = remainingAmount.disabled = !correction;
            form.querySelector("[data-reason-required]").hidden = !correction;
            if (paid && !amountEdited && lessons.value !== "") amount.value = (Number(form.dataset.originalUnit) * Number(lessons.value)).toFixed(2);
            const validAdd = lessons.value !== "" && lessons.validity.valid && Number(lessons.value) > 0;
            const validCorrection = remaining.value !== "" && remaining.validity.valid && money(remainingAmount) && (Number(remaining.value) !== 0 || Number(remainingAmount.value) === 0) && reason.value.trim().length >= 5;
            const changed = !correction || Number(remaining.value) !== Number(form.dataset.remaining) || Number(remainingAmount.value) !== Number(remainingAmount.defaultValue);
            submit.disabled = saving || !(gift ? validAdd : paid ? validAdd && money(amount) && Number(amount.value) > 0 : validCorrection && changed) || reason.value.length > 500;
            const count = correction ? Number(remaining.value) : Number(form.dataset.remaining) + Number(lessons.value || 0);
            const price = correction ? Number(form.dataset.usedAmount) + Number(remainingAmount.value) : Number(form.dataset.price) + (paid ? Number(amount.value || 0) : 0);
            form.querySelector("[data-adjustment-preview]").textContent = `Kalan: ${count} ders · Bakiye: ${format(price-Number(form.dataset.usedAmount))} ${form.dataset.currency} · Ders birim fiyatı: ${format(count>0?(price-Number(form.dataset.usedAmount))/count:0)} ${form.dataset.currency}`;
        }
        if (window.jQuery?.fn.select2) window.jQuery(type).select2({ width: "100%", dropdownParent: window.jQuery(panel), minimumResultsForSearch: Infinity }).on("change", update);
        amount.addEventListener("input", () => { amountEdited = true; });
        form.addEventListener("input", update); form.addEventListener("change", update); update();
        form.addEventListener("submit", async e => {
            e.preventDefault(); update(); if (submit.disabled) return;
            // Collect enabled fields before locking the panel.
            const data = new FormData(form); saving = true; form.inert = true; submit.disabled = true; error.hidden = true;
            panel.querySelectorAll("[data-adjustment-close], [data-adjustment-history]").forEach(x => x.disabled = true);
            try {
                const response = await fetch(form.action, { method: "POST", body: data, credentials: "same-origin", headers: { Accept: "application/json" } });
                const result = response.headers.get("content-type")?.includes("application/json") ? await response.json() : null;
                if (!response.ok || !result?.success) throw Error(result?.message || "İşlem tamamlanamadı. Hareket geçmişini kontrol ediniz.");
                location.reload();
            } catch (e) { error.textContent = e.message; error.hidden = false; notify(e.message); }
            finally { saving = false; form.inert = false; panel.querySelectorAll("[data-adjustment-close], [data-adjustment-history]").forEach(x => x.disabled = false); update(); }
        });
    }
});
