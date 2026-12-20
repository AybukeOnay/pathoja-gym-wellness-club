document.addEventListener("DOMContentLoaded", function () {
    const list = document.querySelector(".product-list");
    const panel = document.getElementById("createProductPanel");
    const body = document.getElementById("createProductPanelBody");
    const createButton = list?.querySelector(
        '[data-product-action="create"]'
    );

    if (!list || !panel || !body || !createButton) return;

    let loadController = null;
    let saving = false;
    let navigating = false;
    let categoryController = null;

    function updateRemoveButtons() {
        const rows = body.querySelectorAll(".product-feature-row");

        rows.forEach(function (row) {
            row.querySelector("[data-remove-feature]").disabled =
                saving || rows.length === 1;
        });
    }


    function reindexRows() {
        const container = body.querySelector("#product-feature-rows");
        if (!container) return;
        destroySelects(container);
        const rows = container.querySelectorAll(".product-feature-row");
        rows.forEach(function (row, index) {
            row.querySelectorAll("[name]").forEach(function (field) {
                field.name = field.name.replace(/Product\.Features\[\d+\]/g,`Product.Features[${index}]`);
            });

            row.querySelectorAll("[data-valmsg-for]").forEach(function (span) {
                span.dataset.valmsgFor = span.dataset.valmsgFor.replace(/Product\.Features\[\d+\]/g,`Product.Features[${index}]`);
            });

            row.querySelectorAll("[id]").forEach(function (field) {
                field.id = field.id.replace(/product-feature-\d+-/g,`product-feature-${index}-`);
            });

            row.querySelectorAll("label[for]").forEach(function (label) {
                label.htmlFor = label.htmlFor.replace(/product-feature-\d+-/g,`product-feature-${index}-`);
            });
        });

        initializeSelects(container);
        updateRemoveButtons();
    }

    function initializeSelects(root = body) {
        if (!window.jQuery?.fn.select2) return;

        root.querySelectorAll("select[data-product-select]")
            .forEach(function (select) {
                const dropdown = window.jQuery(select);
                if (dropdown.hasClass("select2-hidden-accessible")) return;
                dropdown.select2({
                    width: "100%",
                    minimumResultsForSearch: Infinity,
                    dropdownParent: window.jQuery(panel)
                });
            });
    }

    function destroySelects(root = body) {
        if (!window.jQuery?.fn.select2) return;
        root.querySelectorAll("select[data-product-select]")
            .forEach(function (select) {
                const dropdown = window.jQuery(select);

                if (dropdown.hasClass("select2-hidden-accessible")) {
                    dropdown.select2("destroy");
                }
            });
    }

    function initializeForm() {
        initializeSelects();
        const branch = body.querySelector("#create-product-branch");
        if (branch) {
            if (window.jQuery?.fn.select2) window.jQuery(branch).on("change.productBranch", loadCategories);
            else branch.addEventListener("change", loadCategories);
        }
        updateRemoveButtons();
    }

    async function loadCategories() {
        const branch = body.querySelector("#create-product-branch"), category = body.querySelector("#create-product-category");
        categoryController?.abort(); const controller = new AbortController(); categoryController = controller;
        const submit = body.querySelector('[type="submit"]'); submit.disabled = true;
        category.replaceChildren(new Option(branch.value ? "Kategoriler yükleniyor…" : "Önce şube seçiniz", "")); category.disabled = true;
        const refresh = () => { if (window.jQuery?.fn.select2) window.jQuery(category).trigger("change.select2"); }; refresh();
        if (!branch.value) { submit.disabled = false; return; }
        try {
            const url = new URL(branch.dataset.categoriesUrl, location.origin); url.searchParams.set("branchId", branch.value);
            const response = await fetch(url, { signal: controller.signal, credentials: "same-origin" });
            if (!response.ok || response.redirected) throw new Error("Kategoriler yüklenemedi. Lütfen şubeyi yeniden seçiniz.");
            const items = await response.json(); if (controller.signal.aborted || !category.isConnected) return;
            category.replaceChildren(new Option(items.length ? "Kategori seçiniz" : "Bu şubede paket eklenebilecek kategori yok", ""));
            items.forEach(item => category.add(new Option(item.text, String(item.id)))); category.disabled = !items.length; refresh();
        } catch (error) { if (error.name !== "AbortError") window.showAdminToast(error.message, "error"); }
        finally { if (!controller.signal.aborted && submit.isConnected) submit.disabled = saving; }
    }

    function closePanel() {
        if (saving || navigating) return;
        loadController?.abort();
        panel.close();
    }

    list.addEventListener("product:action", async function (event) {
        if (event.detail.action !== "create") return;
        if (saving || navigating) return;

        loadController?.abort();
        const controller = new AbortController();
        loadController = controller;
        destroySelects();
        body.textContent = "Paket formu yükleniyor…";

        if (!panel.open) panel.showModal();

        document.body.classList.add("admin-panel-open");

        try {
            const url = new URL(createButton.dataset.createUrl, location.origin);
            const response = await fetch(url, {
                signal: controller.signal,
                credentials: "same-origin"
            });

            if (response.redirected || response.status === 401) {
                throw new Error("Oturumunuzu kontrol edip tekrar deneyin.");
            }

            if (!response.ok) {
                throw new Error("Paket formu yüklenemedi.");
            }
            const html = await response.text();

            if (controller.signal.aborted || loadController !== controller || !panel.open) return;

            body.innerHTML = html;
            initializeForm();            
            body.querySelector('[name="Product.BranchId"]')?.focus();

        } catch (error) {
            if (
                error.name === "AbortError" ||
                controller.signal.aborted ||
                loadController !== controller ||
                !panel.open
            ) return;

            body.textContent = "";
            window.showAdminToast(error.message, "error");
        }
    });

    panel.addEventListener("click", function (event) {
        if (event.target.closest("[data-product-panel-close]")) {
            closePanel();
            return;
        }

        if (saving || navigating) return;

        if (event.target.closest("[data-add-feature]")) {
            const rows = body.querySelector("#product-feature-rows");
            const template = body.querySelector("#product-feature-template");

            if (!rows || !template) return;

            const index = rows.children.length;

            rows.insertAdjacentHTML("beforeend", template.innerHTML.replaceAll("__index__", String(index)));
            reindexRows();
            rows.lastElementChild?.querySelector("input")?.focus();
        }

        const removeButton = event.target.closest("[data-remove-feature]");

        if (removeButton && !removeButton.disabled) {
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
        destroySelects();
        categoryController?.abort();
        loadController?.abort();
        document.body.classList.remove("admin-panel-open");
        createButton.focus();
    });

    panel.addEventListener("submit", async function (event) {
        const form = event.target;
        if (form.id !== "createProductForm") return;

        event.preventDefault();
        if (saving || navigating) return;

        reindexRows();
        saving = true;
        updateRemoveButtons();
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
                destroySelects();
                body.innerHTML = await response.text();
                initializeForm();
                window.showAdminToast("Lütfen formdaki alanları kontrol edin.", "error");
                body.querySelector(".input-validation-error")?.focus();
                return;
            }

            if (!response.ok) {
                console.error("AddProduct POST durumu:", response.status);
                throw new Error("Paket kaydedilemedi. Tekrar deneyin.");
            }

            const result = await response.json();

            if (!result.success || !result.redirectUrl) {
                throw new Error("Paket kaydedilemedi.");
            }
            navigating = true;
            const redirectUrl = new URL(result.redirectUrl, location.origin);
            const branchId = form.querySelector('[name="Product.BranchId"]')?.value;
            if (branchId) redirectUrl.searchParams.set("branchId", branchId);
            location.assign(redirectUrl);
        } catch (error) {
            window.showAdminToast(
                error instanceof TypeError ? "Sunucuya ulaşılamadı. Bağlantınızı kontrol edin." : error.message,"error"
            );
        } finally {
            saving = false;
            if (submitButton.isConnected && !navigating) {submitButton.disabled = false; submitButton.textContent = "Kaydet";
            }

            updateRemoveButtons();
        }
    });
});