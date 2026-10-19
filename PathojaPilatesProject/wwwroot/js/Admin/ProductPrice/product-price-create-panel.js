document.addEventListener("DOMContentLoaded", function () {
    const button = document.getElementById("new-price-button");
    const panel = document.getElementById("createPricePanel");
    const body = document.getElementById("createPricePanelBody");

    if (!button || !panel || !body) return;

    let loading = false;
    let saving = false;

    function notify(message) {
        window.showAdminToast(message, "error");
    }

    function initializeSelect(select) {
        if (!window.jQuery?.fn.select2) return;

        window.jQuery(select).select2({
            width: "100%",
            minimumResultsForSearch: Infinity,
            dropdownParent: window.jQuery(panel)
        });
    }

    function destroySelect(select) {
        if (!window.jQuery?.fn.select2) return;

        const item = window.jQuery(select);

        if (item.hasClass("select2-hidden-accessible")) {
            item.select2("destroy");
        }
    }

    function destroySelects() {
        body.querySelectorAll("[data-price-select]")
            .forEach(destroySelect);
    }

    function readAmount(form) {
        const input = form.elements.namedItem("Price.Price");
        const text = input.value.trim();

        if (text === "") return null;

        if (!/^\d+(?:[.,]\d{1,2})?$/.test(text)) {
            const error = new Error(
                "Fiyatı binlik ayırıcı kullanmadan, " +
                "en fazla iki ondalık basamakla giriniz."
            );

            error.input = input;
            throw error;
        }

        return Number(text.replace(",", "."));
    }

    function updatePreview() {
        const form = body.querySelector("#createPriceForm");
        if (!form) return;

        const preview = form.querySelector("[data-price-preview]");
        const explanation = form.querySelector("[data-price-discount]");
        const currency = form.elements.namedItem("Price.CurrencyId");
        const campaign = form.elements.namedItem("Price.CampaignId");

        let normalPrice;

        try {
            normalPrice = readAmount(form);
        } catch {
            preview.textContent = "—";
            explanation.textContent = "Geçerli bir fiyat giriniz.";
            return;
        }

        if (!normalPrice || normalPrice <= 0) {
            preview.textContent = "—";
            explanation.textContent = "Normal fiyatı giriniz.";
            return;
        }

        let netPrice = normalPrice;
        let discountText = "Kampanya uygulanmıyor.";

        const option = campaign.selectedOptions[0];

        if (campaign.value) {
            const hasPercentage = option.dataset.percentage !== "";
            const hasAmount = option.dataset.amount !== "";

            if (hasPercentage === hasAmount) {
                preview.textContent = "—";
                explanation.textContent = "Kampanya tanımı kontrol edilmeli.";
                return;
            }

            if (hasPercentage) {
                const percentage = Number(option.dataset.percentage);

                if (percentage <= 0 || percentage >= 100) {
                    preview.textContent = "—";
                    explanation.textContent = "Kampanya yüzdesi geçersiz.";
                    return;
                }

                netPrice = normalPrice * (1 - percentage / 100);
                discountText = "%" + percentage + " indirim.";
            } else {
                const amount = Number(option.dataset.amount);

                if (amount <= 0 || amount >= normalPrice) {
                    preview.textContent = "—";
                    explanation.textContent =
                        "İndirim tutarı normal fiyattan küçük olmalı.";
                    return;
                }

                netPrice = normalPrice - amount;
                discountText = amount.toLocaleString("tr-TR") +
                    " tutarında indirim.";
            }
        }

        const currencyText = currency.value
            ? currency.selectedOptions[0].textContent.trim()
            : "";

        preview.textContent = netPrice.toLocaleString("tr-TR", {
            minimumFractionDigits: 2,
            maximumFractionDigits: 2
        }) + (currencyText ? " " + currencyText : "");

        explanation.textContent =
            discountText + " Kesin tutar kaydedilirken hesaplanır.";
    }

    function filterCampaigns() {
        const form = body.querySelector("#createPriceForm");
        if (!form) return;

        const currency = form.elements.namedItem("Price.CurrencyId");
        const campaign = form.elements.namedItem("Price.CampaignId");

        destroySelect(campaign);

        Array.from(campaign.options).forEach(function (option) {
            if (!option.value) return;

            option.disabled =
                !currency.value ||
                option.dataset.currencyId !== currency.value;
        });

        if (campaign.selectedOptions[0]?.disabled) {
            campaign.value = "";
        }

        initializeSelect(campaign);
        updatePreview();
    }

    function renderForm(html) {
        destroySelects();
        body.innerHTML = html;

        body.querySelectorAll("[data-price-select]")
            .forEach(initializeSelect);

        filterCampaigns();
    }

    function handleSelectChange(event) {
        if (event.target.name === "Price.CurrencyId") {
            filterCampaigns();
            return;
        }

        updatePreview();
    }

    if (window.jQuery) {
        window.jQuery(body).on(
            "change.priceCreate",
            "select",
            handleSelectChange
        );
    } else {
        body.addEventListener("change", handleSelectChange);
    }

    body.addEventListener("input", function (event) {
        if (event.target.name === "Price.Price") {
            updatePreview();
        }
    });

    function setSaving(value) {
        saving = value;

        const form = body.querySelector("#createPriceForm");

        if (form) {
            form.inert = value;
            form.setAttribute("aria-busy", String(value));

            const submit = form.querySelector('[type="submit"]');

            submit.disabled = value;
            submit.textContent = value
                ? "Kaydediliyor…"
                : "Fiyatı Kaydet";
        }

        panel.querySelectorAll("[data-price-close]")
            .forEach(function (item) {
                item.disabled = value;
            });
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
        } catch {
            if (panel.open) panel.close();

            notify("Fiyat formu yüklenemedi. Sayfayı yenileyip tekrar deneyiniz.");
        } finally {
            loading = false;
            button.disabled = false;
        }
    });

    panel.addEventListener("click", function (event) {
        if (event.target.closest("[data-price-close]") && !saving) {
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
        const form = event.target.closest("#createPriceForm");
        if (!form) return;

        event.preventDefault();

        if (saving) return;

        let navigating = false;
        let requestStarted = false;

        try {
            const fields = new FormData(form);
            const campaignId = fields.get("Price.CampaignId");

            const payload = {
                price: {
                    productId: Number(fields.get("Price.ProductId")),
                    productFeatureId: Number(
                        fields.get("Price.ProductFeatureId")
                    ),
                    branchId: Number(fields.get("Price.BranchId")),
                    currencyId: Number(fields.get("Price.CurrencyId")),
                    price: readAmount(form),
                    campaignId: campaignId ? Number(campaignId) : null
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

            notify(
                requestStarted ? "Kaydetme sonucu doğrulanamadı. Tekrar denemeden " + "önce listeyi yenileyip kontrol ediniz." : "Fiyat formu gönderilemedi.");
        } finally {
            if (!navigating) setSaving(false);
        }
    });
});