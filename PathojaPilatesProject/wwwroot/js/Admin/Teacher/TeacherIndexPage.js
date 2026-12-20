document.addEventListener("DOMContentLoaded", function () {
    const page = document.querySelector(".teacher-admin");
    const panel = document.getElementById("editTeacherPanel");
    const body = document.getElementById("editTeacherPanelBody");
    const edit = document.getElementById("teacher-edit-button");
    const filterForm = document.getElementById("teacher-filter-form");
    const results = document.getElementById("teacher-list-results");
    const searchInput = filterForm.querySelector('[name="Search"]');
    const clearFilter = document.getElementById("teacher-filter-clear");
    const filterFeedback = document.getElementById("teacher-filter-feedback");
    const statusFilter = document.getElementById("teacher-status-filter");
    const stateButton = document.getElementById("teacher-state-button");
    const stateForm = document.getElementById("teacher-state-form");
    const earnings = document.getElementById("teacher-earnings-button");
    const activity=document.getElementById("teacher-activity-button");

    let stateChanging = false;
    let filtering = false;
    let filterTimer;
    let filterController;
    let filterSequence = 0;

    if (!page || !panel || !body || !edit) return;

    const $ = window.jQuery;
    let selectedId = null;
    let initialValues = "";
    let loading = false;
    let saving = false;

    function updateSelection() {
        let currentRow = null;

        page.querySelectorAll("[data-teacher-id]").forEach(function (row) {
            const selected = row.dataset.teacherId === selectedId;
            row.classList.toggle("is-current", selected);
            row.querySelector(".teacher-row-trigger").setAttribute("aria-pressed", String(selected));
            if (selected) currentRow = row;
        });

        const blocked =!currentRow || loading || filtering || stateChanging;
        edit.disabled = blocked;
        if(earnings)earnings.disabled=blocked;if(activity)activity.disabled=blocked;
        stateButton.disabled = blocked;
        const isActive = currentRow?.dataset.teacherActive === "true";
        const activate = currentRow && !isActive;

        stateButton.querySelector("span").textContent =activate ? "Aktife Al" : "Pasife Al";
        stateButton.querySelector("i").className = activate ? "fa-solid fa-user-check" : "fa-solid fa-user-slash";
    }

    page.addEventListener("click", function (event) {
        if (event.target.closest("[data-teacher-relations]")) return;
        const row = event.target.closest("[data-teacher-id]");
        if (!row || loading || filtering) return;
        if (!event.target.closest(".teacher-row-trigger") &&
            window.getSelection()?.toString()) return;

        selectedId = selectedId === row.dataset.teacherId ? null : row.dataset.teacherId;
        updateSelection();
    });

    activity?.addEventListener("click",()=>{if(!selectedId||activity.disabled)return;const url=new URL(activity.dataset.url,location.origin);url.searchParams.set("teacherId",selectedId);location.assign(url);});
    earnings?.addEventListener("click",()=>{
        if(!selectedId || earnings.disabled)return;
        const url=new URL(earnings.dataset.url,location.origin);url.searchParams.set("teacherId",selectedId);location.assign(url);
    });
    function signature(form) {
        return JSON.stringify([...new FormData(form)].filter(([name]) => name !== "__RequestVerificationToken") .sort());
    }

    function updateSaveButton() {
        const form = body.querySelector("#editTeacherForm");
        if (!form) return;

        form.querySelector('[type="submit"]').disabled = saving || signature(form) === initialValues;
    }

    function destroySelects() {
        if (!$?.fn.select2) return;
        $(body).find(".select2-hidden-accessible").select2("destroy");
    }

    function renderForm(html, resetBaseline) {
        destroySelects();
        body.innerHTML = html;

        if ($?.fn.select2) {
            $(body).find("[data-teacher-select]").select2({
                width: "100%",
                dropdownParent: $(panel)
            });
        }

        if (resetBaseline) {
            initialValues = signature(body.querySelector("#editTeacherForm"));
        }

        updateSaveButton();
    }

    body.addEventListener("input", updateSaveButton);
    body.addEventListener("change", updateSaveButton);
    if ($) $(body).on("change.teacherEdit", "select", updateSaveButton);

    edit.addEventListener("click", async function () {
        if (!selectedId || loading || filtering || panel.open) return;

        loading = true;
        filterForm.inert = true;
        updateSelection();

        try {
            const url = new URL(edit.dataset.url, window.location.origin);
            url.searchParams.set("id", selectedId);

            const response = await fetch(url, { cache: "no-store" });
            if (!response.ok || response.redirected) throw new Error();

            const html = await response.text();
            panel.showModal();
            document.body.classList.add("admin-panel-open");
            renderForm(html, true);
            body.querySelector('[name="Name"]')?.focus();
        } catch {
            if (panel.open) panel.close();
            window.showAdminToast("Eğitmen bilgileri yüklenemedi.", "error");
        } finally {
            loading = false;
            filterForm.inert = false;
            updateSelection();
        }
    });

    panel.addEventListener("click", function (event) {
        if (!saving && event.target.closest("[data-teacher-close]")) panel.close();
    });

    panel.addEventListener("cancel", function (event) {
        if (saving) event.preventDefault();
    });

    panel.addEventListener("close", function () {
        destroySelects();
        body.replaceChildren();
        document.body.classList.remove("admin-panel-open");
        edit.focus();
    });

    panel.addEventListener("submit", async function (event) {
        const form = event.target.closest("#editTeacherForm");
        if (!form) return;

        event.preventDefault();
        if (saving || signature(form) === initialValues) return;

        const payload = new FormData(form);
        saving = true;
        updateSaveButton();

        try {
            const response = await fetch(form.action, {
                method: "POST",
                body: payload
            });

            if (response.redirected) throw new Error();

            if (response.status === 422) {
                renderForm(await response.text(), false);
                window.showAdminToast("Formdaki açıklamaları kontrol ediniz.", "error");
                return;
            }

            if (!response.ok || !(await response.json()).success) throw new Error();

            window.location.reload();
        } catch {
            window.showAdminToast("Eğitmen bilgileri güncellenemedi.", "error");
        } finally {
            saving = false;
            updateSaveButton();
        }
    });

    function teacherFilterUrl() {
        const url = new URL(filterForm.action, window.location.origin);
        url.search = "";

        const term = searchInput.value.trim();

        if (term) {
            url.searchParams.set("search", term);
        }

        url.searchParams.set("status", statusFilter.value);

        return url;
    }

    function queueTeacherFilter(url, delay) {
        const requestId = ++filterSequence;

        window.clearTimeout(filterTimer);
        filterController?.abort();

        filtering = true;
        selectedId = null;

        results.inert = true;
        results.setAttribute("aria-busy", "true");
        filterFeedback.textContent = "Aranıyor…";

        updateSelection();

        filterTimer = window.setTimeout(async function () {
            filterController = new AbortController();
            let success = false;

            try {
                const response = await fetch(url, {
                    signal: filterController.signal,
                    cache: "no-store",
                    headers: {
                        "X-Requested-With": "XMLHttpRequest"
                    }
                });

                if (!response.ok || response.redirected || response.headers.get("X-Teacher-List") !== "1") {
                    throw new Error("filter");
                }

                const html = await response.text();

                if (requestId !== filterSequence) return;
                results.innerHTML = html;
                results.inert = false;
                window.history.replaceState(null, "", url);
                filterFeedback.textContent = "";
                success = true;
            } catch (error) {
                if (requestId !== filterSequence || error.name === "AbortError") return;
                filterFeedback.textContent ="Liste yenilenemedi. Tekrar arayınız veya Temizle'ye basınız.";
                results.inert = true;
            } finally {
                if (requestId === filterSequence) {
                    filtering = !success;
                    results.setAttribute("aria-busy", "false");
                    updateSelection();
                }
            }
        }, delay);
    }

    searchInput.addEventListener("input", function (event) {
        if (!event.isComposing) {
            queueTeacherFilter(teacherFilterUrl(), 350);
        }
    });

    searchInput.addEventListener("compositionend", function () {
        queueTeacherFilter(teacherFilterUrl(), 350);
    });

    filterForm.addEventListener("submit", function (event) {
        event.preventDefault();
        queueTeacherFilter(teacherFilterUrl(), 0);
    });

    clearFilter.addEventListener("click", function (event) {
        event.preventDefault();
        searchInput.value = "";
        statusFilter.value = "active";
        if ($?.fn.select2) {
            $(statusFilter).trigger("change.select2");
        }
        queueTeacherFilter(teacherFilterUrl(), 0);
        searchInput.focus();
    });

    results.addEventListener("click", function (event) {
        const link = event.target.closest(".admin-pagination a");
        if (!link) return;

        if (event.ctrlKey || event.metaKey ||
            event.shiftKey || event.altKey) return;

        const url = new URL(link.href);

        if (url.origin !== window.location.origin) return;

        event.preventDefault();
        queueTeacherFilter(url, 0);
    });

    const relationsDialog = document.getElementById("teacherRelationsDialog");
    const relationsTitle = document.getElementById("teacher-relations-title");
    const relationsList = document.getElementById("teacher-relations-list");

    page.addEventListener("click", function (event) {
        const trigger = event.target.closest("[data-teacher-relations]");

        if (!trigger || filtering || loading) return;

        try {
            const items = JSON.parse(trigger.dataset.items);

            if (!Array.isArray(items)) throw new Error();

            relationsTitle.textContent = trigger.dataset.title;
            relationsList.replaceChildren();

            items.forEach(function (name) {
                if (typeof name !== "string") return;
                const item = document.createElement("li");
                item.textContent = name;
                relationsList.appendChild(item);
            });

            relationsDialog.showModal();
            document.body.classList.add("admin-panel-open");
        } catch {
            window.showAdminToast("Ayrıntılar görüntülenemedi.", "error");
        }
    });

    relationsDialog.addEventListener("close", function () {
        if (!document.querySelector("dialog[open]")) {
            document.body.classList.remove("admin-panel-open");
        }
    });

    // EKLENEN: Durum değişince canlı liste yenilensin.
    if ($?.fn.select2) {
        $(statusFilter)
            .select2({
                width: "100%",
                minimumResultsForSearch: Infinity,
                dropdownParent: $(filterForm)
            })
            .on("change.teacherStatus", function () {
                queueTeacherFilter(teacherFilterUrl(), 0);
            });
    } else {
        statusFilter.addEventListener("change", function () {
            queueTeacherFilter(teacherFilterUrl(), 0);
        });
    }

    // EKLENEN: Aktif/pasif işlemi.
    stateButton.addEventListener("click", function () {
        if (!selectedId || loading || filtering || stateChanging) return;

        const currentRow = [...page.querySelectorAll("[data-teacher-id]")]
            .find(row => row.dataset.teacherId === selectedId);

        if (!currentRow) return;

        const activate = currentRow.dataset.teacherActive !== "true";
        const message = activate? "Eğitmen tekrar aktif hale getirilecek. Devam edilsin mi?" : "Eğitmen pasife alınacak. Geçmiş kayıtları ve giriş hesabı " + "korunacaktır. Devam edilsin mi?";
        if (!window.confirm(message)) return;
        document.getElementById("teacher-state-id").value = selectedId;
        document.getElementById("teacher-state-active").value = String(activate);
        document.getElementById("teacher-state-search").value =searchInput.value.trim();
        document.getElementById("teacher-state-status").value =statusFilter.value;
        document.getElementById("teacher-state-page").value =new URL(window.location.href).searchParams.get("page") ?? "1";
        stateChanging = true;
        filterForm.inert = true;
        results.inert = true;
        updateSelection();
        stateForm.requestSubmit();
    });
});