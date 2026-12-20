document.addEventListener("DOMContentLoaded", function () {
    const panel = document.getElementById("memberPackagePanel");
    const body = document.getElementById("memberPackagePanelBody");

    if (!panel || !body) return;

    let loading = null;
    let saving = false;

    function notify(message) {
        window.showAdminToast(message, "error");
    }

    function closePanel() {
        if (saving) return;

        loading?.abort();
        panel.close();

        if (!document.querySelector("dialog[open]")) {
            document.body.classList.remove("admin-panel-open");
        }
    }

    panel.addEventListener("click", function (event) {
        if (event.target.closest("[data-package-close]")) {
            closePanel();
        }
    });

    panel.addEventListener("cancel", function (event) {
        if (saving) {
            event.preventDefault();
            return;
        }

        loading?.abort();
    });

    panel.addEventListener("close", function () {
        if (!document.querySelector("dialog[open]")) {
            document.body.classList.remove("admin-panel-open");
        }
    });

    function getSelectedBranchId() {
        return document.getElementById("product-branch-filter")?.value
            || new URL(location.href).searchParams.get("branchId");
    }

    async function openPanel(productId) {
        if (saving || !Number.isInteger(productId) || productId <= 0) return;

        loading?.abort();
        loading = new AbortController();

        const url = new URL(panel.dataset.createUrl, location.origin);
        url.searchParams.set("productId", productId);
        const branchId = getSelectedBranchId();
        if (branchId) url.searchParams.set("branchId", branchId);

        body.textContent = "Yükleniyor…";

        if (!panel.open) panel.showModal();
        document.body.classList.add("admin-panel-open");

        try {
            const response = await fetch(url, {
                signal: loading.signal,
                credentials: "same-origin"
            });

            if (!response.ok || response.redirected) {
                throw new Error("Paket satış bilgileri yüklenemedi.");
            }

            body.innerHTML = await response.text();
            bindForm();
        } catch (error) {
            if (error.name === "AbortError") return;

            closePanel();
            notify(error.message);
        }
    }

    document.querySelector(".product-list")
        ?.addEventListener("product:action", function (event) {
            const { action, productId } = event.detail;

            if (action === "assignMembers") {
                openPanel(Number(productId));
            }

            if (action === "sales") {
                const url = new URL(
                    panel.dataset.salesUrl,
                    location.origin
                );

                url.searchParams.set("productId", productId);
        const branchId = getSelectedBranchId();
        if (branchId) url.searchParams.set("branchId", branchId);
                location.assign(url);
            }
        });

    document.addEventListener("click", function (event) {
        const button = event.target.closest("[data-package-open]");

        if (button) {
            openPanel(Number(button.dataset.productId));
        }
    });

    function bindForm() {
        const form = body.querySelector("#member-package-form");
        if (!form) return;

        const priceSelect = form.querySelector("#sale-price-select");
        const memberSelect = form.querySelector("#sale-members-select");
        const rows = form.querySelector("#sale-member-rows");
        const template = form.querySelector("#sale-member-template");

        const total = form.querySelector("#sale-total");
        const submit = form.querySelector("#sale-submit");
        const revision = form.querySelector("#sale-feature-revision");

        if (!window.jQuery?.fn.select2) {
            notify("Seçim bileşeni yüklenemedi. Sayfayı yenileyiniz.");
            return;
        }

        const $price = window.jQuery(priceSelect);
        const $members = window.jQuery(memberSelect);

        function selectedPrice() {
            const option = priceSelect.selectedOptions[0];

            return {
                id: Number(option?.value || 0),
                count: Number(option?.dataset.count || 0), lessons:Number(option?.dataset.lessons||0),
                net: option?.dataset.net || "0",
                revision: option?.dataset.revision || "0",
                currency: option?.dataset.currency || ""
            };
        }

        function selectedMembers() {
            return Array.from(memberSelect.selectedOptions).map(option => ({
                id: Number(option.value),
                text: option.textContent
            }));
        }

        function readRows() {
            const values = new Map();

            rows.querySelectorAll("[data-sale-member-row]")
                .forEach(row => {
                    values.set(Number(row.dataset.memberId), {
                        price: row.querySelector("[data-person-price]").value, gift:row.querySelector("[data-person-gift]").value, vat:row.querySelector("[data-person-vat]").value,
                        reason: row.querySelector("[data-person-reason]").value
                    });
                });

            return values;
        }

        function rebuildRows() {
            const previous = readRows();
            const price = selectedPrice();

            rows.replaceChildren();

            selectedMembers().forEach((member, index) => {
                const holder = document.createElement("div");
                holder.innerHTML = template.innerHTML.replaceAll("__index__", String(index));
                const row = holder.firstElementChild;
                const old = previous.get(member.id);
                row.dataset.memberId = member.id;
                row.querySelector("[data-member-name]").textContent = member.text;
                row.querySelector("[data-person-id]").value = member.id;
                const amount = row.querySelector("[data-person-price]");
                amount.value = old?.price ?? price.net;
                amount.max = "999999999999.99";
                row.querySelector("[data-person-gift]").value=old?.gift??0;const vatSelect=row.querySelector("[data-person-vat]");const vatValue=String(old?.vat??0);if(!Array.from(vatSelect.options).some(o=>o.value===vatValue))vatSelect.add(new Option('%'+vatValue,vatValue));vatSelect.value=vatValue;
                row.querySelector("[data-person-reason]").value = old?.reason ?? "";
                rows.append(row);
            });

            initVat();updateState();
        }

        function initVat(){rows.querySelectorAll('[data-person-vat]').forEach(s=>{const $s=window.jQuery(s);if(!$s.hasClass('select2-hidden-accessible'))$s.select2({width:'100%',minimumResultsForSearch:Infinity,dropdownParent:window.jQuery(panel)});$s.off('change.salevat').on('change.salevat',updateState);});}
        function updateState() {
            const price = selectedPrice();
            const memberCount = selectedMembers().length;
            revision.value = price.revision;
            memberSelect.disabled = !price.id || saving;

            let valid =
                price.id > 0 &&
                price.count > 0 &&
                memberCount >= 1 &&
                memberCount <= price.count;
            let sum = 0;
            const personRows = rows.querySelectorAll("[data-sale-member-row]");
            const quickMemberButton = form.querySelector("[data-quick-member-open]");

            if (quickMemberButton) {
                quickMemberButton.disabled = saving || !price.id || memberCount >= price.count;
            }

            personRows.forEach(row => {
                const input = row.querySelector("[data-person-price]");
                const reason = row.querySelector("[data-person-reason]");
                const amount = Number(input.value);
                const base = Number(price.net);

                input.max = "999999999999.99";

                const validAmount =
                    input.value !== "" &&
                    input.validity.valid &&
                    Number.isFinite(amount) &&
                    amount >= 0 &&
                    amount <= 999999999999.99;

                const validReason = reason.value.trim().length <= 500;

                valid = valid && validAmount && validReason;

                const gift=Number(row.querySelector("[data-person-gift]").value),vat=Number(row.querySelector("[data-person-vat]").value);const gross=Math.round((amount+amount*vat/100+Number.EPSILON)*100)/100;const lessons=price.lessons+gift;
                valid=valid && Number.isInteger(gift) && gift>=0 && gift<=1000 && Number.isFinite(vat) && vat>=0 && vat<=100 && gross<=999999999999.99;
                row.querySelector("[data-person-preview]").textContent=Number.isFinite(gross)&&lessons>0?"Toplam satış: "+gross.toLocaleString("tr-TR",{minimumFractionDigits:2,maximumFractionDigits:2})+" "+price.currency+" · Birim: "+(gross/lessons).toLocaleString("tr-TR",{minimumFractionDigits:2,maximumFractionDigits:2})+" "+price.currency:"";
                if(Number.isFinite(gross))sum+=gross;
            });

            valid = valid && personRows.length === memberCount;

            total.hidden=memberCount<=1;
            total.textContent = `Toplam satış: ${sum.toLocaleString("tr-TR", {
                    minimumFractionDigits: 2,
                    maximumFractionDigits: 2
                })} ${price.currency}`;

            submit.disabled = saving || !valid;
        }

        $price.select2({
            width: "100%",
            dropdownParent: window.jQuery(panel),
            minimumResultsForSearch: 6
        });

        $members.select2({
            width: "100%",
            dropdownParent: window.jQuery(panel),
            placeholder: "Üye adı veya soyadı yazınız",
            minimumInputLength: 2,
            closeOnSelect: false,

            ajax: {
                url: panel.dataset.membersUrl,
                dataType: "json",
                delay: 300,

                data: function (params) {
                    return {
                        term: params.term,
                        page: params.page || 1
                    };
                },

                processResults: function (data) {
                    return data;
                }
            },

            language: {
                inputTooShort: function () {
                    return "En az iki karakter yazınız.";
                },

                noResults: function () {
                    return "Aktif üye bulunamadı.";
                },

                searching: function () {
                    return "Aranıyor…";
                }
            }
        });

        $members.on("select2:selecting", function (event) {
            const price = selectedPrice();

            if (!price.id || price.count < 1) {
                event.preventDefault();
                return;
            }

            if (selectedMembers().length >= price.count) {
                event.preventDefault();
                notify(`Bu paket için aynı satışta en fazla ${price.count} üye seçebilirsiniz.`);
            }
        });


        $price.on("change", function () {
            $members.val(null).trigger("change");
            rows.replaceChildren();

            updateState();
        });

        $members.on("change", rebuildRows);
        form.addEventListener("input", updateState);
        form.addEventListener("change", updateState);
        form.addEventListener('focusout',event=>{const input=event.target;if(input.matches('[data-person-price],[data-person-gift]')&&!input.validity.valid)notify(input.matches('[data-person-gift]')?'Hediye ders sayısı 0–1000 arasında tam sayı olmalıdır.':'Geçerli bir satış tutarı giriniz.');});
        form.addEventListener("submit", async function (event) {
            event.preventDefault();
            updateState();
            if (submit.disabled) return;

            const members = Array.from(rows.querySelectorAll("[data-sale-member-row]")).map(row => ({
                memberId: Number(row.dataset.memberId),
                salePrice: row.querySelector("[data-person-price]").value, giftLessonCount:Number(row.querySelector("[data-person-gift]").value),vatPercentage:Number(row.querySelector("[data-person-vat]").value),
                discountReason: row.querySelector("[data-person-reason]").value.trim()
            }));

            const payload = {
                sale: {
                    requestId: form.querySelector('[name="Sale.RequestId"]').value,
                    productId: Number(form.querySelector('[name="Sale.ProductId"]').value),
                    productPriceId: Number(priceSelect.value),
                    featureRevision: Number(revision.value),
                    startDate: form.querySelector('[name="Sale.StartDate"]').value,
                    endDate: form.querySelector('[name="Sale.EndDate"]').value || null,
                    members
                }
            };

            saving = true;
            form.inert = true;
            panel.querySelectorAll("[data-package-close]")
                .forEach(button => button.disabled = true);

            submit.disabled = true;
            submit.textContent = "Kaydediliyor…";

            try {
                const response = await fetch(form.action, {
                    method: "POST",
                    credentials: "same-origin",

                    headers: {
                        "Content-Type": "application/json",
                        "Accept": "application/json, text/html",
                        "RequestVerificationToken": form.querySelector(
                            '[name="__RequestVerificationToken"]'
                        ).value
                    },

                    body: JSON.stringify(payload)
                });

                if (response.redirected || response.status === 401 || response.status === 403) {
                    throw new Error("Oturum veya işlem yetkiniz geçerli değil.");
                }

                if (response.status === 422) {
                    body.innerHTML = await response.text();
                    saving = false;
                    bindForm();
                    return;
                }

                const type = response.headers.get("content-type") || "";
                const result = type.includes("application/json") ? await response.json() : null;
                if (!response.ok || !result?.success) {
                    throw new Error(result?.message || "Satış kaydedilemedi.");
                }
                location.assign(result.redirectUrl);
            } catch (error) {
                notify(error.message || "İşlem tamamlanamadı.");
            } finally {
                saving = false;
                form.inert = false;
                panel.querySelectorAll("[data-package-close]").forEach(button => button.disabled = false);
                submit.textContent = "Satışı Kaydet";
                updateState();
            }
        });

        initVat();updateState();
        const error=form.querySelector(".validation-summary-errors");if(error?.innerText.trim())notify(error.innerText.trim());
    }
});