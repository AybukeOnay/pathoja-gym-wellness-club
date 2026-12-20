document.addEventListener("DOMContentLoaded", function () {
    const list = document.querySelector(".member-list");
    const panel = document.getElementById("memberTeachersPanel");
    const body = document.getElementById("memberTeachersPanelBody");
    const button = list?.querySelector('[data-member-action="teachers"]');

    if (!list || !panel || !body || !button) return;

    let opening = false;
    let saving = false;
    let initialValues = "";

    function signature(form) {
        return JSON.stringify([...new FormData(form)].filter(([name]) => name !== "__RequestVerificationToken").sort());
    }

    function updateSelectionState() {
        const form = body.querySelector("#member-teachers-form");
        if (!form) return;

        const count = form.querySelectorAll('input[name="TeacherIds"]:checked').length;
        form.querySelector("#member-teachers-count").textContent = count + " eğitmen seçildi";
        form.querySelector("#member-teachers-clear").disabled = saving || count === 0;
        form.querySelector('[type="submit"]').disabled = saving || signature(form) === initialValues;
    }

    function normalizeSearch(value) {
        return value.toLocaleLowerCase("tr-TR")
            .normalize("NFD")
            .replace(/[\u0300-\u036f]/g, "")
            .replace(/ı/g, "i")
            .trim();
    }

    function filterTeachers() {
        const search = body.querySelector("#member-teacher-search");
        if (!search) return;

        const term = normalizeSearch(search.value);
        let visibleCount = 0;

        body.querySelectorAll("[data-teacher-option]").forEach(function (row) {
            const visible = normalizeSearch(row.dataset.searchName)
                .includes(term);

            row.hidden = !visible;
            if (visible) visibleCount++;
        });

        body.querySelector("#member-teachers-empty").hidden =
            visibleCount > 0;
    }

    function renderForm(html, resetBaseline) {
        body.innerHTML = html;

        const form = body.querySelector("#member-teachers-form");

        if (resetBaseline) {
            initialValues = signature(form);
        }

        updateSelectionState();
        filterTeachers();
    }

    function setSaving(value) {
        saving = value;
        const form = body.querySelector("#member-teachers-form");

        if (form) {
            form.inert = value;
            form.setAttribute("aria-busy", String(value));
            form.querySelector('[type="submit"]').textContent = value ? "Kaydediliyor…" : "Kaydet";
        }

        panel.querySelectorAll("[data-member-teachers-close]").forEach(item => item.disabled = value);

        updateSelectionState();
    }

    list.addEventListener("member:action", async function (event) {
        if (event.detail.action !== "teachers" ||
            opening || saving || panel.open) return;

        const memberId = event.detail.memberId;
        if (!Number.isInteger(memberId) || memberId <= 0) return;
        opening = true;
        list.inert = true;

        try {
            const url = new URL(button.dataset.url, window.location.origin);
            url.searchParams.set("id", memberId);
            const response = await fetch(url, { cache: "no-store" });
            if (!response.ok || response.redirected) throw new Error();
            const html = await response.text();
            panel.showModal();
            document.body.classList.add("admin-panel-open");
            renderForm(html, true);
            body.querySelector("#member-teacher-search")?.focus();
        } catch {
            if (panel.open) panel.close();
            window.showAdminToast("Eğitmen atamaları yüklenemedi.", "error");
        } finally {
            opening = false;
            list.inert = false;
        }
    });

    body.addEventListener("input", function (event) {
        if (event.target.id === "member-teacher-search") {
            filterTeachers();
        }
    });

    body.addEventListener("change", function (event) {
        if (event.target.name === "TeacherIds") {
            updateSelectionState();
        }
    });

    panel.addEventListener("click", function (event) {
        if (saving) return;

        if (event.target.closest("[data-member-teachers-close]")) {
            panel.close();
            return;
        }

        if (event.target.closest("#member-teachers-clear")) {
            body.querySelectorAll('input[name="TeacherIds"]').forEach(input => input.checked = false);
            updateSelectionState();
        }
    });

    panel.addEventListener("cancel", function (event) {
        if (saving) event.preventDefault();
    });

    panel.addEventListener("close", function () {
        body.replaceChildren();

        if (!document.querySelector("dialog[open]")) {
            document.body.classList.remove("admin-panel-open");
        }

        button.focus();
    });

    panel.addEventListener("submit", async function (event) {
        const form = event.target.closest("#member-teachers-form");
        if (!form) return;

        event.preventDefault();

        if (saving || signature(form) === initialValues) return;

        const payload = new FormData(form);
        let navigating = false;

        setSaving(true);

        try {
            const response = await fetch(form.action, {
                method: "POST",
                body: payload
            });

            if (response.redirected) throw new Error();

            if (response.status === 422) {
                renderForm(await response.text(), false);
                window.showAdminToast("Formdaki açıklamaları kontrol ediniz.","error");
                return;
            }

            if (!response.ok || !(await response.json()).success) {
                throw new Error();
            }

            navigating = true;
            window.location.reload();
        } catch {
            window.showAdminToast("Kaydetme sonucu doğrulanamadı. Listeyi yenileyip kontrol ediniz.","error");
        } finally {
            if (!navigating) setSaving(false);
        }
    });
});