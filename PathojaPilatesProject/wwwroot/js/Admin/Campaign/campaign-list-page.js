document.addEventListener("DOMContentLoaded", function () {
    const page = document.querySelector(".campaign-page");
    if (!page) return;

    const filterForm = document.getElementById("campaign-filter-form");
    const rows = page.querySelectorAll(".campaign-row");
    const deactivateButton = document.getElementById("campaign-deactivate-button");

    let currentId = null;

    if (window.jQuery?.fn.select2) {
        window.jQuery(filterForm)
            .find("[data-campaign-filter-select]")
            .select2({
                width: "100%",
                minimumResultsForSearch: Infinity,
                dropdownParent: window.jQuery(filterForm)
            });
    }

    rows.forEach(function (row) {
        row.addEventListener("click", function (event) {
            const trigger = event.target.closest(".campaign-row-trigger");

            if (!trigger && event.target.closest("a, button, input, select")) {
                return;
            }

            if (!trigger && window.getSelection()?.toString()) {
                return;
            }

            const id = Number(row.dataset.campaignId);
            currentId = currentId === id ? null : id;

            rows.forEach(function (item) {
                const selected = Number(item.dataset.campaignId) === currentId;
                item.classList.toggle("is-current", selected);
                item.querySelector(".campaign-row-trigger").setAttribute("aria-pressed", String(selected));
            });

            deactivateButton.disabled = currentId === null || row.dataset.campaignActive !== "true";
        });
    });

    deactivateButton.addEventListener("click", function () {
        if (currentId === null) return;

        const confirmed = window.confirm("Kampanya yeni fiyatlarda seçilemeyecek. " + "Mevcut fiyat kayıtları değişmeyecek. Devam edilsin mi?");
        if (!confirmed) return;

        document.getElementById("campaign-deactivate-id").value = currentId;
        deactivateButton.disabled = true;
        document.getElementById("campaign-deactivate-form").requestSubmit();
    });
});