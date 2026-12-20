document.addEventListener("DOMContentLoaded", function () {
    const list = document.querySelector(".product-list");
    if (!list) return;

    const form = document.getElementById("product-filter-form");
    const category = document.getElementById("product-category-filter");
    const branch = document.getElementById("product-branch-filter");
    const groups = list.querySelectorAll(".product-row-group");
    const buttons = list.querySelectorAll("[data-product-action]");
    const status = document.getElementById("product-status-filter");

    let currentProductId = null;

    if (form) {
        [branch, category, status].filter(Boolean).forEach(function (select) {
            if (window.jQuery?.fn.select2) {
                const dropdown = window.jQuery(select);
                dropdown.select2({
                    width: "100%",
                    minimumResultsForSearch: Infinity,
                    dropdownParent: window.jQuery(form)
                });
                dropdown.on("change.productFilter", function () {
                    form.requestSubmit();
                });
            } else {
                select.addEventListener("change", function () {
                    form.requestSubmit();
                });
            }
        });
    }

    list.querySelectorAll("[data-product-features-toggle]").forEach(function (button) {
        button.addEventListener("click", function (event) {
            event.stopPropagation();
            const expanded = button.getAttribute("aria-expanded") !== "true";
            button.setAttribute("aria-expanded", String(expanded));
            button.closest(".product-row-group").querySelectorAll(".product-extra-feature")
                .forEach(row => { row.hidden = !expanded; });
        });
    });

    function toggleProduct(group) {
        const id = Number(group.dataset.productId);
        currentProductId = currentProductId === id ? null : id;
        const isActive = group.dataset.productActive === "true";

        groups.forEach(function (item) {
            const isCurrent =Number(item.dataset.productId) === currentProductId;
            item.classList.toggle("is-current", isCurrent);
            item.querySelector(".product-row-trigger")
                .setAttribute("aria-pressed", String(isCurrent));
        });

        buttons.forEach(function (button) {
            const action = button.dataset.productAction;

            if (action === "create") return;

            button.disabled =
                currentProductId === null ||
                (
                    (action === "deactivate" || action === "assignMembers") && !isActive
                );
        });
    }

    groups.forEach(function (group) {
        group.addEventListener("click", function (event) {
            const trigger = event.target.closest(".product-row-trigger");

            if (!trigger && event.target.closest("a, button, input, select")) {
                return;
            }

            if (!trigger && window.getSelection()?.toString()) {
                return;
            }

            toggleProduct(group);
        });
    });

    buttons.forEach(function (button) {
        button.addEventListener("click", function () {
            const action = button.dataset.productAction;

            if (action !== "create" && currentProductId === null) return;

            if (action === "prices") {
                const url = new URL(button.dataset.pricesUrl, window.location.origin);
                url.searchParams.set("productId", String(currentProductId));
                if (branch?.value) {
                    url.searchParams.set("branchId", branch.value);
                }
                window.location.assign(url.toString());
                return;
            }

            list.dispatchEvent(new CustomEvent("product:action", {
                bubbles: true,
                detail: {
                    action: action,
                    productId: action === "create" ? null : currentProductId
                }
            }));
        });
    });


    list.addEventListener("product:action", function (event) {
        if (event.detail.action !== "deactivate") return;
        const id = event.detail.productId;
        if (!Number.isInteger(id) || id <= 0) return;
        if (!window.confirm(
            "Paket pasife alınacak. Kayıt ve geçmiş bilgileri korunacaktır. Devam edilsin mi?"
        )) return;

        const deactivateForm =document.getElementById("product-deactivate-form");
        const idInput =document.getElementById("product-deactivate-id");

        if (!deactivateForm || !idInput) return;

        idInput.value = id;
        list.querySelector('[data-product-action="deactivate"]').disabled = true;
        deactivateForm.requestSubmit();
    });
});