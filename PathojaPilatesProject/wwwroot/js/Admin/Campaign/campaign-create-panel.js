document.addEventListener("DOMContentLoaded", function () {
    const button = document.getElementById("new-campaign-button");
    const panel = document.getElementById("campaignPanel");
    const body = document.getElementById("campaignPanelBody");

    if (!button || !panel || !body) return;

    let loading = false;
    let saving = false;

    function notify(message) {
        window.showAdminToast(message, "error");
    }

    function destroySelects() {
        if (!window.jQuery?.fn.select2) return;

        window.jQuery(body)
            .find("[data-campaign-select]")
            .each(function () {
                const select = window.jQuery(this);

                if (select.hasClass("select2-hidden-accessible")) {
                    select.select2("destroy");
                }
            });
    }

    function updateDiscountFields() {
        const form = body.querySelector("#createCampaignForm");
        if (!form) return;

        const type = form.elements.namedItem("Campaign.DiscountType").value;
        const currency = form.elements.namedItem("Campaign.CurrencyId");
        const amount = form.elements.namedItem("Campaign.DiscountValue");

        const percentage = type === "percentage";

        form.querySelector("[data-discount-label]").textContent =
            percentage ? "İndirim yüzdesi" : "İndirim tutarı";

        form.querySelector("[data-discount-unit]").textContent =
            percentage
                ? "%"
                : currency.value
                    ? currency.selectedOptions[0].textContent.trim()
                    : "Tutar";

        form.querySelector("[data-discount-help]").textContent = percentage ? "%10 indirim için 10 giriniz." : "Fiyattan düşülecek tutarı binlik ayırıcı kullanmadan giriniz.";
        amount.placeholder = percentage ? "Örn. 10" : "Örn. 500,00";
    }

    function renderForm(html) {
        destroySelects();
        body.innerHTML = html;

        if (window.jQuery?.fn.select2) {
            window.jQuery(body)
                .find("[data-campaign-select]")
                .select2({
                    width: "100%",
                    minimumResultsForSearch: Infinity,
                    dropdownParent: window.jQuery(panel)
                });
        }

        updateDiscountFields();
    }

    if (window.jQuery) {
        window.jQuery(body).on(
            "change.campaignCreate",
            "select",
            updateDiscountFields
        );
    } else {
        body.addEventListener("change", updateDiscountFields);
    }

    function setSaving(value) {
        saving = value;

        const form = body.querySelector("#createCampaignForm");

        if (form) {
            form.inert = value;
            form.setAttribute("aria-busy", String(value));

            const submit = form.querySelector('[type="submit"]');
            submit.disabled = value;
            submit.textContent = value ? "Kaydediliyor…" : "Kaydet";
        }

        panel.querySelectorAll("[data-campaign-close]").forEach(function (item) {
            item.disabled = value;
            });
    }

    function readDiscountValue(form) {
        const input = form.elements.namedItem("Campaign.DiscountValue");
        const text = input.value.trim();

        if (text === "") return null;

        if (!/^\d+(?:[.,]\d{1,2})?$/.test(text)) {
            const error = new Error("İndirim değerini binlik ayırıcı kullanmadan, " + "en fazla iki ondalık basamakla giriniz.");
            error.input = input;
            throw error;
        }

        const value = Number(text.replace(",", "."));

        if (!Number.isFinite(value)) {
            const error = new Error("Geçerli bir indirim değeri giriniz.");
            error.input = input;
            throw error;
        }

        return value;
    }

    button.addEventListener("click", async function () {
        if (loading || saving || panel.open) return;

        loading = true;
        button.disabled = true;

        try {
            const response = await fetch(button.dataset.url, {
                cache: "no-store",
                headers: {
                    "X-Requested-With": "XMLHttpRequest"
                }
            });

            if (!response.ok || response.redirected) {
                throw new Error("load");
            }

            const html = await response.text();
            panel.showModal();
            document.body.classList.add("admin-panel-open");
            renderForm(html);

            body.querySelector('[name="Campaign.Name"]')?.focus();
        } catch {
            if (panel.open) panel.close();

            notify("Kampanya formu yüklenemedi. Sayfayı yenileyip tekrar deneyiniz.");
        } finally {
            loading = false;
            button.disabled = false;
        }
    });

    panel.addEventListener("click", function (event) {
        if (event.target.closest("[data-campaign-close]") && !saving) {
            panel.close();
        }
    });

    panel.addEventListener("cancel", function (event) {
        if (saving) event.preventDefault();
    });

    panel.addEventListener("close", function () {
        destroySelects();
        body.replaceChildren();
        document.body.classList.remove("admin-panel-open");
        button.focus();
    });

    panel.addEventListener("submit", async function (event) {
        const form = event.target.closest("#createCampaignForm");
        if (!form) return;

        event.preventDefault();

        if (saving) return;

        let navigating = false;
        let requestStarted = false;

        try {
            const fields = new FormData(form);
            const payload = {
                campaign: {
                    name: String(fields.get("Campaign.Name") ?? ""),
                    details: String(fields.get("Campaign.Details") ?? ""),
                    currencyId: Number(fields.get("Campaign.CurrencyId")),
                    discountType: String(fields.get("Campaign.DiscountType") ?? ""),
                    discountValue: readDiscountValue(form),
                    startTime: fields.get("Campaign.StartTime") || null,
                    endTime: fields.get("Campaign.EndTime") || null,
                    active: form.elements.namedItem("Campaign.Active")[0]?.checked ??form.querySelector('input[type="checkbox"][name="Campaign.Active"]').checked
                }
            };

            setSaving(true);
            requestStarted = true;

            const response = await fetch(form.action, {
                method: "POST",
                headers: {
                    "Content-Type": "application/json",
                    "RequestVerificationToken": String(
                        fields.get("__RequestVerificationToken") ?? ""
                    ),
                    "X-Requested-With": "XMLHttpRequest"
                },
                body: JSON.stringify(payload)
            });

            if (response.redirected) {
                throw new Error("session");
            }

            if (response.status === 422) {
                renderForm(await response.text());
                notify("Lütfen formdaki açıklamaları kontrol ediniz.");
                return;
            }

            if (!response.ok) {
                throw new Error("save");
            }

            const result = await response.json();

            if (!result.success || !result.redirectUrl) {
                throw new Error("save");
            }

            navigating = true;
            window.location.assign(result.redirectUrl);
        } catch (error) {
            if (error.input) {
                notify(error.message);
                error.input.focus();
                return;
            }
            notify(requestStarted ? "Kaydetme sonucu doğrulanamadı. Tekrar denemeden " + "önce listeyi yenileyip kontrol ediniz." : "Kampanya formu gönderilemedi.");
        } finally {
            if (!navigating) setSaving(false);
        }
    });
});