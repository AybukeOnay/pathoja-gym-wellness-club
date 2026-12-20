document.addEventListener("DOMContentLoaded", () => {
    const page = document.querySelector("[data-category-admin]"); if (!page) return;
    const filters = document.getElementById("category-filter-form"), results = document.getElementById("category-list-results");
    const panel = document.getElementById("category-edit-panel"), body = document.getElementById("category-panel-body");
    const edit = page.querySelector("[data-category-edit]"), deactivate = page.querySelector("[data-category-deactivate]");
    const confirm = document.getElementById("category-deactivate-dialog"), feedback = page.querySelector("[data-filter-feedback]");
    let selection = null, request = null, panelRequest = null, timer, saving = false, baseline = "";
    const toast = (message) => window.showAdminToast(message, "error");
    const signature = form => JSON.stringify(Array.from(new FormData(form)).filter(([k]) => k !== "__RequestVerificationToken").sort());
    function select(row) {
        selection = row?.dataset || null;
        results.querySelectorAll("[data-category-row]").forEach(item => {
            const active = item === row; item.classList.toggle("is-selected", active); item.setAttribute("aria-selected", String(active));
        });
        edit.disabled = !selection; deactivate.disabled = !selection || selection.active !== "true";
    }
    function select2(root, parent) {
        if (!window.jQuery?.fn.select2) return;
        root.querySelectorAll("select").forEach(item => window.jQuery(item).select2({ width: "100%", dropdownParent: window.jQuery(parent), closeOnSelect: !item.multiple, minimumResultsForSearch: item.multiple ? 0 : 8, placeholder: item.dataset.placeholder }));
    }
    function destroy() {
        if (window.jQuery?.fn.select2) window.jQuery(body).find("select.select2-hidden-accessible").select2("destroy");
    }
    function updateSave() {
        const form = body.querySelector("form"); if (!form) return;
        const name = form.querySelector('[name="Category.Name"]');
        form.querySelector('[type="submit"]').disabled = saving || name.value.trim().length < 2 || baseline === signature(form);
    }
    function bindForm() {
        select2(body, panel); const form = body.querySelector("form"); baseline = signature(form);
        form.addEventListener("input", updateSave); form.addEventListener("change", updateSave);
        if (window.jQuery?.fn.select2) window.jQuery(form).find("select").on("change.category", updateSave);
        const branches=form.querySelector('[name="Category.BranchIds"]');
        const locked=branches?JSON.parse(branches.dataset.lockedBranchIds||"[]").map(String):[];
        if(branches && locked.length){
            if(window.jQuery?.fn.select2)window.jQuery(branches).on("select2:unselecting.category",event=>{
                if(locked.includes(String(event.params.args.data.id))){event.preventDefault();toast("Satışı bulunan kategorinin mevcut şubesi kaldırılamaz. Ek şube seçebilirsiniz.");}
            });
            branches.addEventListener("change",()=>{
                let restored=false;for(const option of branches.options)if(locked.includes(option.value)&&!option.selected){option.selected=true;restored=true;}
                if(restored){if(window.jQuery?.fn.select2)window.jQuery(branches).trigger("change.select2");toast("Mevcut şube bağlantısı korunur.");}updateSave();
            });
        }
        updateSave();
    }
    async function load(url, push = true) {
        clearTimeout(timer); request?.abort(); const controller = new AbortController(); request = controller;
        results.setAttribute("aria-busy", "true"); edit.disabled = deactivate.disabled = true; feedback.textContent = "Liste güncelleniyor…";
        try {
            const response = await fetch(url, { headers: { "X-Requested-With": "XMLHttpRequest" }, signal: controller.signal, credentials: "same-origin" });
            if (!response.ok || response.redirected) throw new Error("Liste yüklenemedi. Oturumunuzu ve bağlantınızı kontrol ediniz.");
            const html = await response.text(); if (controller.signal.aborted) return;
            results.innerHTML = html; select(null); feedback.textContent = "";
            if (push) history.replaceState({}, "", url);
        } catch (error) { if (error.name !== "AbortError") { toast(error.message); feedback.textContent = "Liste güncellenemedi."; select(results.querySelector(".is-selected")); } }
        finally { if (!controller.signal.aborted) results.setAttribute("aria-busy", "false"); }
    }
    function filterUrl() {
        const url = new URL(filters.action); for (const [key, value] of new FormData(filters)) if (value) url.searchParams.set(key, value);
        return url;
    }
    filters.addEventListener("submit", event => { event.preventDefault(); load(filterUrl()); });
    filters.querySelector('[name="Search"]').addEventListener("input", () => { clearTimeout(timer); timer = setTimeout(() => load(filterUrl()), 300); });
    filters.querySelectorAll("select").forEach(item => {
        if (window.jQuery?.fn.select2) window.jQuery(item).on("change.category", () => load(filterUrl()));
        else item.addEventListener("change", () => load(filterUrl()));
    });
    page.querySelector("[data-clear-filter]").addEventListener("click", event => {
        event.preventDefault(); filters.querySelector('[name="Search"]').value = "";
        filters.querySelector('[name="BranchId"]').value = ""; filters.querySelector('[name="Status"]').value = "all";
        if (window.jQuery?.fn.select2) window.jQuery(filters).find("select").trigger("change.select2"); load(filterUrl());
    });
    results.addEventListener("click", event => {
        const link = event.target.closest("a[href]"); if (link) { event.preventDefault(); load(new URL(link.href)); return; }
        if (event.target.closest("details,button,input,select,a")) return;
        const row = event.target.closest("[data-category-row]"); if (row) select(row);
    });
    results.addEventListener("keydown", event => {
        if (event.target.matches("[data-category-row]") && (event.key === "Enter" || event.key === " ")) { event.preventDefault(); select(event.target); }
    });
    async function open(isNew) {
        if (saving) return;
        panelRequest?.abort(); const controller = new AbortController(); panelRequest = controller;
        const url = new URL(isNew ? page.dataset.createUrl : page.dataset.editUrl, location.origin);
        if (!isNew) { if (!selection) return; url.searchParams.set("id", selection.id); }
        document.getElementById("category-panel-title").textContent = isNew ? "Yeni Kategori" : "Kategoriyi Düzenle";
        destroy(); body.textContent = "Form yükleniyor…"; panel.showModal(); document.body.classList.add("admin-panel-open");
        try {
            const response = await fetch(url, { signal: controller.signal, credentials: "same-origin" });
            if (!response.ok || response.redirected) throw new Error("Kategori formu yüklenemedi.");
            const html = await response.text(); if (controller.signal.aborted || !panel.open) return;
            body.innerHTML = html; bindForm(); body.querySelector('[name="Category.Name"]').focus();
        } catch (error) { if (error.name !== "AbortError") { panel.close(); toast(error.message); } }
    }
    page.querySelector("[data-category-create]").addEventListener("click", () => open(true)); edit.addEventListener("click", () => open(false));
    panel.addEventListener("click", event => { if (!saving && event.target.closest("[data-category-close]")) panel.close(); });
    panel.addEventListener("cancel", event => { if (saving) event.preventDefault(); });
    panel.addEventListener("close", () => { panelRequest?.abort(); destroy(); document.body.classList.remove("admin-panel-open"); });
    panel.addEventListener("submit", async event => {
        event.preventDefault(); if (saving) return; const form = event.target, data = new FormData(form), originalBaseline = baseline; saving = true; updateSave();
        try {
            const response = await fetch(form.action, { method: "POST", body: data, credentials: "same-origin" });
            if (response.status === 422) { destroy(); body.innerHTML = await response.text(); bindForm(); baseline = originalBaseline; const errors=Array.from(body.querySelectorAll(".validation-summary-errors li,.field-validation-error")).map(e=>e.textContent.trim()).filter(Boolean);toast([...new Set(errors)].join(" · ")||"Kategori kaydedilemedi. Bilgileri kontrol ediniz.");body.querySelector(".input-validation-error")?.focus(); return; }
            if (!response.ok || response.redirected) throw new Error("Kategori kaydedilemedi. Oturumunuzu ve bağlantınızı kontrol ediniz.");
            const result = await response.json(); if (!result.success) throw new Error("Kategori kaydedilemedi.");
            location.reload();
        } catch (error) { toast(error.message); } finally { saving = false; updateSave(); }
    });
    deactivate.addEventListener("click", () => { if (!selection) return; confirm.querySelector("[data-confirm-name]").textContent = selection.name; confirm.showModal(); });
    confirm.querySelector("[data-confirm-cancel]").addEventListener("click", () => { if (!saving) confirm.close(); });
    confirm.addEventListener("cancel", event => { if (saving) event.preventDefault(); });
    confirm.querySelector("[data-confirm-deactivate]").addEventListener("click", async event => {
        if (saving || !selection) return; saving = true; event.target.disabled = true;
        const data = new FormData(document.getElementById("category-token-form")); data.set("id", selection.id); data.set("version", selection.version);
        try {
            const response = await fetch(page.dataset.deactivateUrl, { method: "POST", body: data, credentials: "same-origin" });
            if (response.redirected) throw new Error("Oturumunuzu kontrol ediniz.");
            const result = await response.json(); if (!response.ok || !result.success) throw new Error(result.message || "İşlem tamamlanamadı."); location.reload();
        } catch (error) { confirm.close(); toast(error.message); } finally { saving = false; event.target.disabled = false; }
    });
    select2(filters, document.body);
    window.addEventListener("popstate", () => location.reload());
});

