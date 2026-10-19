document.addEventListener("DOMContentLoaded", function () {
    const list = document.querySelector(".product-list");
    const panel = document.getElementById("updateProductPanel");
    const body = document.getElementById("updateProductPanelBody");
    const editButton = list?.querySelector('[data-product-action="edit"]');

    if (!list || !panel || !body || !editButton) return;

    let loadController = null;
    let initialValues = null;
    let saving = false;
    let navigating = false;

    function formSignature(form) {
        return JSON.stringify(
            Array.from(new FormData(form).entries())
                .filter(([name]) => name !== "__RequestVerificationToken")
                .map(([name, value]) => [
                    name,
                    typeof value === "string" ? value.trim() : value
                ])
        );
    }

    function updateSaveButton() {
        const form = body.querySelector("#updateProductForm");
        if (!form) return;

        const changed =
            initialValues !== null &&
            formSignature(form) !== initialValues;

        form.querySelector('[type="submit"]').disabled =
            saving || navigating || !changed;
    }

    function destroySelects(root = body) {
        if (!window.jQuery?.fn.select2) return;

        root.querySelectorAll("select[data-product-select]")
            .forEach(function (select) {
                const dropdown = window.jQuery(select);

                dropdown.off(".productUpdate");

                if (dropdown.hasClass("select2-hidden-accessible")) {
                    dropdown.select2("destroy");
                }
            });
    }

    function initializeSelects(root = body) {
        if (!window.jQuery?.fn.select2) return;

        root.querySelectorAll("select[data-product-select]")
            .forEach(function (select) {
                const dropdown = window.jQuery(select);

                if (!dropdown.hasClass("select2-hidden-accessible")) {
                    dropdown.select2({
                        width: "100%",
                        minimumResultsForSearch: Infinity,
                        dropdownParent: window.jQuery(panel)
                    });
                }

                dropdown.off("change.productUpdate")
                    .on("change.productUpdate", updateSaveButton);
            });
    }

    function reindexRows() {
        const container = body.querySelector(
            "#update-product-feature-rows"
        );

        if (!container) return;

        destroySelects(container);

        container.querySelectorAll(".product-feature-row")
            .forEach(function (row, index) {
                row.querySelectorAll("[name]").forEach(function (field) {
                    field.name = field.name.replace(
                        /Product\.Features\[\d+\]/g,
                        `Product.Features[${index}]`
                    );
                });

                row.querySelectorAll("[data-valmsg-for]")
                    .forEach(function (span) {
                        span.dataset.valmsgFor =
                            span.dataset.valmsgFor.replace(
                                /Product\.Features\[\d+\]/g,
                                `Product.Features[${index}]`
                            );
                    });

                row.querySelectorAll("[id]").forEach(function (field) {
                    field.id = field.id.replace(
                        /update-product-feature-\d+-/g,
                        `update-product-feature-${index}-`
                    );
                });

                row.querySelectorAll("label[for]")
                    .forEach(function (label) {
                        label.htmlFor = label.htmlFor.replace(
                            /update-product-feature-\d+-/g,
                            `update-product-feature-${index}-`
                        );
                    });
            });

        initializeSelects(container);
        updateSaveButton();
    }

    function closePanel() {
        if (saving || navigating) return;

        loadController?.abort();
        panel.close();
    }

    panel.addEventListener("input", updateSaveButton);
    panel.addEventListener("change", updateSaveButton);

    list.addEventListener("product:action", async function (event) {
        if (event.detail.action !== "edit") return;
        if (saving || navigating) return;

        const id = event.detail.productId;
        if (!Number.isInteger(id) || id <= 0) return;

        loadController?.abort();

        const controller = new AbortController();
        loadController = controller;
        initialValues = null;

        destroySelects();
        body.textContent = "Paket bilgileri yükleniyor…";

        if (!panel.open) panel.showModal();
        document.body.classList.add("admin-panel-open");

        try {
            const url = new URL(
                editButton.dataset.editUrl,
                location.origin
            );

            url.searchParams.set("id", id);

            const response = await fetch(url, {
                signal: controller.signal,
                credentials: "same-origin"
            });

            if (response.redirected || response.status === 401) {
                throw new Error("Oturumunuzu kontrol edip tekrar deneyin.");
            }

            if (!response.ok) {
                throw new Error(
                    response.status === 404
                        ? "Paket bulunamadı."
                        : "Paket bilgileri yüklenemedi."
                );
            }

            const html = await response.text();

            if (
                controller.signal.aborted ||
                loadController !== controller ||
                !panel.open
            ) return;

            body.innerHTML = html;
            initializeSelects();

            const form = body.querySelector("#updateProductForm");

            if (!form) throw new Error("Düzenleme formu yüklenemedi.");

            initialValues = formSignature(form);

            updateSaveButton();
            body.querySelector("#update-product-name")?.focus();
        } catch (error) {
            if (
                error.name === "AbortError" ||
                controller.signal.aborted ||
                loadController !== controller ||
                !panel.open
            ) return;

            destroySelects();
            body.textContent = "";

            window.showAdminToast(error.message, "error");
        }
    });

    panel.addEventListener("click", function (event) {
        if (event.target.closest("[data-product-update-close]")) {
            closePanel();
            return;
        }

        if (saving || navigating) return;

        if (event.target.closest("[data-add-feature]")) {
            const rows = body.querySelector(
                "#update-product-feature-rows"
            );

            const template = body.querySelector(
                "#update-product-feature-template"
            );

            if (!rows || !template) return;

            rows.insertAdjacentHTML(
                "beforeend",
                template.innerHTML.replaceAll(
                    "__index__",
                    String(rows.children.length)
                )
            );

            reindexRows();
            rows.lastElementChild?.querySelector('input[type="number"]') ?.focus();
        }

        const removeButton = event.target.closest("[data-remove-feature]");

        if (removeButton) {
            const row = removeButton.closest(".product-feature-row");
            destroySelects(row);
            row.remove();
            reindexRows();
        }
    });

    panel.addEventListener("cancel", function (event) {
        if (saving || navigating) event.preventDefault();
    });

    panel.addEventListener("close", function () {
        loadController?.abort();
        destroySelects();
        initialValues = null;
        document.body.classList.remove("admin-panel-open");
        editButton.focus();
    });

    panel.addEventListener("submit", async function (event) {
        const form = event.target;
        if (form.id !== "updateProductForm") return;
        event.preventDefault();
        if (saving || navigating || initialValues === null) return;
        if (formSignature(form) === initialValues) return;

        reindexRows();

        saving = true;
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
                throw new Error("Oturumunuzu kontrol edip tekrar deneyin.");
            }

            if (response.status === 422) {
                const html = await response.text();
                destroySelects();
                body.innerHTML = html;
                initializeSelects();
                window.showAdminToast("Lütfen formdaki alanları kontrol edin.", "error");
                body.querySelector(".input-validation-error")?.focus();
                return;
            }

            if (!response.ok) {
                console.error("EditProduct POST durumu:", response.status);
                throw new Error(response.status === 404 ? "Paket bulunamadı." : "Paket güncellenemedi.");
            }
            const result = await response.json();

            if (!result.success)
                throw new Error("Paket güncellenemedi.");

            navigating = true;
            location.reload();
        } catch (error) {
            window.showAdminToast(error instanceof TypeError ? "Sunucuya ulaşılamadı. Bağlantınızı kontrol edin." : error.message, "error");
        } finally {
            saving = false;

            if (submitButton.isConnected && !navigating) {
                submitButton.textContent = "Kaydet";
            }
            updateSaveButton();
        }
    });
});