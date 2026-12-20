document.addEventListener("DOMContentLoaded", function () {
    const form = document.getElementById("lesson-approval-form");
    const filterForm = document.getElementById("approval-filter-form");
    const teacherSelect = document.getElementById("approval-teacher");
    const statusSelect = document.getElementById("approval-status");

    if (!form) return;

    const submit = document.getElementById("approval-submit");
    const refresh = document.getElementById("approval-refresh");
    const countLabel = document.getElementById("approval-selection-count");
    const lessonChecks = Array.from(form.querySelectorAll("[data-lesson-check]:not(:disabled)"));
    const groupChecks = Array.from(form.querySelectorAll("[data-group-check]"));

    let busy = false;
    let stale = false;

    function notify(message, error = false) {
        window.showAdminToast(message, error ? "error" : "success");
    }

    function updateSelection() {
        const selectedCount = lessonChecks.filter(checkbox => checkbox.checked).length;
        countLabel.textContent = selectedCount ? `${selectedCount} ders seçildi` : "Ders seçilmedi";
        submit.disabled = busy || stale || selectedCount === 0;
        groupChecks.forEach(groupCheck => {
            const group = groupCheck.closest(".approval-group");
            const checks = Array.from(group.querySelectorAll("[data-lesson-check]:not(:disabled)"));
            const checkedCount = checks.filter(checkbox => checkbox.checked).length;
            groupCheck.checked = checks.length > 0 && checkedCount === checks.length;
            groupCheck.indeterminate = checkedCount > 0 && checkedCount < checks.length;
        });
    }

    function setBusy(value) {
        busy = value;
        form.inert = value;
        filterForm.inert = value;
        submit.innerHTML = value ? "Onaylanıyor…" : '<i class="fa-solid fa-check" aria-hidden="true"></i> ' + "Seçilenleri Onayla";
        updateSelection();
    }

    groupChecks.forEach(groupCheck => {
        groupCheck.addEventListener("change", function () {
            const group = groupCheck.closest(".approval-group");
            group.querySelectorAll("[data-lesson-check]:not(:disabled)")
                .forEach(checkbox => {
                    checkbox.checked = groupCheck.checked;
                });

            updateSelection();
        });
    });

    lessonChecks.forEach(checkbox => {
        checkbox.addEventListener("change", updateSelection);
    });

    refresh.addEventListener("click", function () {
        window.location.reload();
    });

    if (window.jQuery?.fn.select2) {
        window.jQuery([teacherSelect, statusSelect]).select2({
            width: "100%",
            dropdownParent: window.jQuery(filterForm),
            language: {
                noResults: function () {
                    return "Eğitmen bulunamadı.";
                }
            }
        });

        window.jQuery([teacherSelect, statusSelect]).on("change", function () {
            filterForm.requestSubmit();
        });
    } else {
        [teacherSelect, statusSelect].forEach(select => select.addEventListener("change", function () {
            filterForm.requestSubmit();
        }));
    }

    form.addEventListener("submit", async function (event) {
        event.preventDefault();

        if (busy || stale) return;

        const lessons = lessonChecks
            .filter(checkbox => checkbox.checked)
            .map(checkbox => ({
                id: Number(checkbox.dataset.id),
                revision: Number(checkbox.dataset.revision)
            }));

        if (lessons.length === 0) return;

        const token = form.querySelector('[name="__RequestVerificationToken"]')?.value;
        setBusy(true);

        try {
            const response = await fetch(form.action, {
                method: "POST",
                credentials: "same-origin",
                headers: {
                    "Content-Type": "application/json",
                    "Accept": "application/json",
                    "RequestVerificationToken": token
                },
                body: JSON.stringify({ lessons })
            });

            if (response.redirected ||
                response.status === 401 ||
                response.status === 403) {
                throw new Error("Oturumunuz veya işlem yetkiniz geçerli değil. " + "Sayfayı yenileyiniz."
                );
            }

            const contentType = response.headers.get("content-type") || "";
            const result = contentType.includes("application/json") ? await response.json() : null;

            if (response.status === 409) {
                stale = true;
                refresh.hidden = false;
            }

            if (!response.ok || !result?.success) {
                throw new Error(
                    result?.message ||
                    "Dersler onaylanamadı. Lütfen tekrar deneyiniz."
                );
            }
            window.location.reload();
        } catch (error) {
            notify(error.message || "İşlem tamamlanamadı.", true);
        } finally {
            setBusy(false);
        }
    });

    updateSelection();
});