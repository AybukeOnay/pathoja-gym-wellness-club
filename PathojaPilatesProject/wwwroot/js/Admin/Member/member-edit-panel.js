document.addEventListener("DOMContentLoaded", function () {
    const list = document.querySelector(".member-list");
    const panel = document.getElementById("editMemberPanel");
    const body = document.getElementById("editMemberPanelBody");
    const editButton = list?.querySelector('[data-member-action="edit"]');

    if (!list || !panel || !body || !editButton) return;

    let loadController = null;
    let initialValues = null;
    let saving = false;
    let navigating = false;

    function getFormValues(form) {
        return JSON.stringify({
            name: form.elements.namedItem("Name").value.trim(),
            lastName: form.elements.namedItem("LastName").value.trim(),
            phone: form.elements.namedItem("PhoneNumber").value.trim(),
            mail: form.elements.namedItem("Mail").value.trim(),
            active: form.querySelector(
                'input[type="checkbox"][name="Active"]'
            )?.checked??false
        });
    }

    function updateSaveButton() {
        const form = body.querySelector("#editMemberForm");
        if (!form) return;

        const changed =
            initialValues !== null &&
            getFormValues(form) !== initialValues;

        form.querySelector('[type="submit"]').disabled =
            saving || navigating || !changed;
    }

    function closePanel() {
        if (saving || navigating) return;

        loadController?.abort();
        panel.close();
    }

    panel.addEventListener("input", updateSaveButton);
    panel.addEventListener("change", updateSaveButton);
    list.addEventListener("member:action", async function (event) {
        if (event.detail.action !== "edit") return;
        if (saving || navigating) return;

        const id = event.detail.memberId;

        if (!Number.isInteger(id) || id <= 0) return;

        loadController?.abort();

        const controller = new AbortController();
        loadController = controller;
        initialValues = null;

        panel.querySelector(".admin-toast-host")?.remove();
        body.textContent = "Üye bilgileri yükleniyor…";

        if (!panel.open) panel.showModal();

        document.body.classList.add("admin-panel-open");

        try {
            const url = new URL(
                editButton.dataset.editUrl,
                window.location.origin
            );

            url.searchParams.set("id", id);

            const response = await fetch(url, {
                signal: controller.signal,
                credentials: "same-origin"
            });

            if (response.redirected || response.status === 401) {
                throw new Error(
                    "Oturumunuzu kontrol edip tekrar deneyin."
                );
            }

            if (!response.ok) {
                console.error("EditMember GET durumu:",response.status);
                throw new Error(response.status === 404 ? "Üye bulunamadı." : "Üye bilgileri yüklenemedi.");
            }

            const html = await response.text();

            if ( controller.signal.aborted || loadController !== controller || !panel.open) { return;}

            body.innerHTML = html;
            const form = body.querySelector("#editMemberForm");
            if (!form) {
                throw new Error("Düzenleme formu yüklenemedi.");
            }

            initialValues = getFormValues(form);

            updateSaveButton();
            form.elements.namedItem("Name").focus();
        } catch (error) {
            if (
                error.name === "AbortError" || controller.signal.aborted || loadController !== controller ||!panel.open
            ) {
                return;
            }

            body.textContent = "";

            window.showAdminToast(
                error instanceof TypeError ? "Sunucuya ulaşılamadı. Bağlantınızı kontrol edin." : error.message,
                true
            );
        }
    });

    panel.addEventListener("click", function (event) {
        if (event.target.closest("[data-member-panel-close]")) {
            closePanel();
        }
    });

    panel.addEventListener("cancel", function (event) {
        if (saving || navigating) {
            event.preventDefault();
        }
    });

    panel.addEventListener("close", function () {
        loadController?.abort();
        initialValues = null;

        document.body.classList.remove("admin-panel-open");
        editButton.focus();
    });

    panel.addEventListener("submit", async function (event) {
        const form = event.target;
        if (form.id !== "editMemberForm") return;
        event.preventDefault();
        if (saving || navigating || initialValues === null) return;
        if (getFormValues(form) === initialValues) return;

        saving = true;
        panel.querySelector(".admin-toast-host")?.remove();

        const submitButton = form.querySelector('[type="submit"]');

        submitButton.disabled = true;
        submitButton.textContent = "Kaydediliyor…";

        try {
            const response = await fetch(form.action, {
                method: "POST",
                body: new FormData(form),
                credentials: "same-origin"
            });

            if (response.redirected || response.status === 401) {
                throw new Error( "Oturumunuzu kontrol edip tekrar deneyin.");
            }

            if (response.status === 422) {
                body.innerHTML = await response.text();
                window.showAdminToast("Lütfen formdaki alanları kontrol edin.",true);
                body.querySelector(".input-validation-error")?.focus();
                return;
            }

            if (!response.ok) {
                console.error("EditMember POST durumu:", response.status);
                throw new Error( response.status === 404 ? "Üye bulunamadı." : "Kayıt güncellenemedi. Tekrar deneyin.");
            }

            const result = await response.json();

            if (!result.success) { throw new Error("Kayıt güncellenemedi."); }
            navigating = true;
            window.location.reload();
        } catch (error) {
            window.showAdminToast(error instanceof TypeError ? "Sunucuya ulaşılamadı. Bağlantınızı kontrol edin." : error.message,true);
        } finally {
            saving = false;

            if (submitButton.isConnected && !navigating) {
                submitButton.textContent = "Kaydet";
            }

            updateSaveButton();
        }
    });
});