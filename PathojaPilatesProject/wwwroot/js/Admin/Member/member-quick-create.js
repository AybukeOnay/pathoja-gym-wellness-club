document.addEventListener("DOMContentLoaded", function () {
    const dialog = document.getElementById("quick-member-dialog");
    if (!dialog) return;

    const form = document.getElementById("quick-member-form");
    const errors = document.getElementById("quick-member-errors");
    const warning = document.getElementById("quick-member-warning");
    const matches = document.getElementById("quick-member-matches");
    const confirm = document.getElementById("quick-member-confirm");
    const submit = document.getElementById("quick-member-submit");

    let targetSelect = null;
    let busy = false;
    let confirmationRequired = false;

    function showErrors(messages) {
        errors.replaceChildren();

        messages.forEach(message => {
            const item = document.createElement("li");
            item.textContent = message;
            errors.append(item);
        });
    }

    function updateButton() {
        submit.disabled =
            busy || (confirmationRequired && !confirm.checked);
    }

    function resetWarning() {
        confirmationRequired = false;
        confirm.checked = false;
        warning.hidden = true;
        matches.replaceChildren();
        updateButton();
    }

    function hasCapacity(select) {
        if (!select?.isConnected) return false;

        const saleForm = select.closest("form");
        const price = saleForm
            ?.querySelector("#sale-price-select")
            ?.selectedOptions[0];

        const capacity = Number(price?.dataset.count || 0);

        return capacity > 0 &&
            select.selectedOptions.length < capacity;
    }

    function chooseMember(member, created) {
        const alreadySelected = targetSelect?.isConnected &&
            Array.from(targetSelect.selectedOptions).some(option =>
                option.value === String(member.id));

        if (!alreadySelected && !hasCapacity(targetSelect)) {
            dialog.close();

            window.showAdminToast(
                created
                    ? "Üye oluşturuldu. Satış kapasitesi dolu veya panel kapalı olduğu için seçime eklenemedi; üye aramasından bulabilirsiniz."
                    : "Üye seçilemedi. Satış panelini ve kişi kapasitesini kontrol ediniz.",
                "error"
            );

            return;
        }

        let option = Array.from(targetSelect.options).find(item =>
            item.value === String(member.id));

        if (!option) {
            option = new Option(
                member.text,
                String(member.id),
                true,
                true
            );

            targetSelect.add(option);
        }

        option.selected = true;

        // Mevcut satış kodu kişi/fiyat satırını oluşturacak.
        window.jQuery(targetSelect).trigger("change");

        dialog.close();

        window.showAdminToast(
            created
                ? "Üye oluşturuldu ve satışa seçildi."
                : "Mevcut üye satışa seçildi."
        );
    }

    function showMatches(items) {
        matches.replaceChildren();

        items.forEach(member => {
            const card = document.createElement("article");
            card.className = "quick-member-match";

            const name = document.createElement("strong");
            name.textContent = member.name;

            const phone = document.createElement("p");
            phone.textContent = `Telefon: ${member.phone || "Belirtilmemiş"}`;

            const mail = document.createElement("p");
            mail.textContent = `E-posta: ${member.mail || "Belirtilmemiş"}`;

            const button = document.createElement("button");
            button.type = "button";
            button.disabled = !member.active;

            button.textContent = member.active
                ? "Bu Üyeyi Seç"
                : "Kayıt Pasif";

            button.addEventListener("click", function () {
                chooseMember(member, false);
            });

            card.append(name, phone, mail, button);
            matches.append(card);
        });

        confirmationRequired = true;
        confirm.checked = false;
        warning.hidden = false;
        updateButton();
    }

    document.addEventListener("click", function (event) {
        const button = event.target.closest("[data-quick-member-open]");

        if (!button || button.disabled || busy) return;

        targetSelect = document.getElementById(
            button.dataset.targetSelect
        );

        if (!hasCapacity(targetSelect)) {
            window.showAdminToast(
                "Önce paket seçiniz ve satışta boş kişi kapasitesi bulunduğunu kontrol ediniz.",
                "error"
            );
            return;
        }

        form.reset();
        showErrors([]);
        resetWarning();

        dialog.showModal();
        document.getElementById("quick-member-name").focus();
    });

    dialog.querySelectorAll("[data-quick-member-close]")
        .forEach(button => {
            button.addEventListener("click", function () {
                if (!busy) dialog.close();
            });
        });

    dialog.addEventListener("cancel", function (event) {
        if (busy) event.preventDefault();
    });

    function handleIdentityChange(event) {
        if (event.target.name?.startsWith("Member.")) {
            // Bilgiler değişince önceki onay geçerli kalmaz.
            resetWarning();
        }
    }

    form.addEventListener("input", handleIdentityChange);
    form.addEventListener("change", handleIdentityChange);
    confirm.addEventListener("change", updateButton);

    form.addEventListener("submit", async function (event) {
        event.preventDefault();

        if (busy ||
            (confirmationRequired && !confirm.checked)) {
            return;
        }

        const data = new FormData(form);

        busy = true;
        form.inert = true;
        updateButton();
        showErrors([]);

        dialog.querySelectorAll("[data-quick-member-close]")
            .forEach(button => button.disabled = true);

        submit.textContent = "Kontrol ediliyor…";

        try {
            const response = await fetch(form.action, {
                method: "POST",
                credentials: "same-origin",
                headers: { "Accept": "application/json" },
                body: data
            });

            if (response.redirected ||
                response.status === 401 ||
                response.status === 403) {
                throw new Error(
                    "Oturum veya işlem yetkiniz geçerli değil."
                );
            }

            const type =
                response.headers.get("content-type") || "";

            const result = type.includes("application/json")
                ? await response.json()
                : null;

            if (!response.ok) {
                // Yeniden denemede benzer kayıtlar tekrar kontrol edilsin.
                resetWarning();

                showErrors(
                    result?.errors?.length
                        ? result.errors
                        : [
                            result?.message ||
                            "Üye kaydı tamamlanamadı."
                        ]
                );

                return;
            }

            if (result?.requiresConfirmation) {
                showMatches(result.matches || []);
                return;
            }

            if (!result?.success || !result.member) {
                throw new Error("Üye kaydı sonucu okunamadı.");
            }

            chooseMember(result.member, true);
        } catch (error) {
            resetWarning();

            showErrors([
                error.message ||
                "İşlem tamamlanamadı. Tekrar denemeden önce üyeleri kontrol ediniz."
            ]);
        } finally {
            busy = false;
            form.inert = false;

            dialog.querySelectorAll("[data-quick-member-close]")
                .forEach(button => button.disabled = false);

            submit.textContent = "Üyeyi Oluştur ve Seç";
            updateButton();
        }
    });
});