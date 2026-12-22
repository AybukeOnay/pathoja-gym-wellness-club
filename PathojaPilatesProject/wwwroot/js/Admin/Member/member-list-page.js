document.addEventListener("DOMContentLoaded", function () {
    const list = document.querySelector(".member-list");
    if (!list) return;

    const rows = list.querySelectorAll(".member-row");
    const actionButtons = list.querySelectorAll("[data-member-action]");

    let currentMemberId = null;

    function toggleMember(row) {
        const memberId = Number(row.dataset.memberId);

        currentMemberId = currentMemberId === memberId ? null : memberId;
        const isActive = row.dataset.memberActive === "true";

        rows.forEach(function (item) {
            const isCurrent = Number(item.dataset.memberId) === currentMemberId;
            item.classList.toggle("is-current", isCurrent);
            item.querySelector(".member-row-trigger") ?.setAttribute("aria-pressed", String(isCurrent));
        });


        actionButtons.forEach(function (button) {
            const action = button.dataset.memberAction;
            if (action === "create") return;
            button.disabled = currentMemberId === null || (action === "deactivate" && !isActive);
        });
    }

    rows.forEach(function (row) {
        row.addEventListener("click", function (event) {
            const trigger = event.target.closest(".member-row-trigger");

            if (!trigger && event.target.closest("a, button, input, select, details, summary")) {
                return;
            }

            if (!trigger && window.getSelection()?.toString()) {
                return;
            }

            toggleMember(row);
        });
    });

    actionButtons.forEach(function (button) {
        button.addEventListener("click", function () {
            const action = button.dataset.memberAction;
            if (action !== "create" && currentMemberId === null) return;

            list.dispatchEvent(new CustomEvent("member:action", {
                bubbles: true,
                detail: {action: action, memberId: action === "create" ? null : currentMemberId}
            }));
        });
    });

    list.addEventListener("member:action", function (event) {
        if (event.detail.action !== "deactivate") return;
        const memberId = event.detail.memberId;
        if (!Number.isInteger(memberId) || memberId <= 0) return;
        if (!window.confirm("Üye pasife alınacak. Kayıt ve geçmiş bilgileri korunacaktır. Devam edilsin mi?")) return;

        const form = document.getElementById("member-deactivate-form");
        const idInput = document.getElementById("member-deactivate-id");

        if (!form || !idInput) return;
        idInput.value = memberId;
        const button = list.querySelector('[data-member-action="deactivate"]');
        if (button) button.disabled = true;

        form.requestSubmit();
    });

    list.addEventListener("member:action", function (event) {
        if (!["packages", "movements"].includes(event.detail.action)) return;
        const button = list.querySelector('[data-member-action="' + event.detail.action + '"]');
        const memberId = Number(event.detail.memberId);

        if (!button || !Number.isInteger(memberId) || memberId <= 0) return;

        const url = new URL(button.dataset.url, location.origin);
        url.searchParams.set("memberId", memberId);
        location.assign(url);
    });
});
document.addEventListener('DOMContentLoaded',()=>{const form=document.querySelector('.member-list-filters');if(!form)return;form.querySelectorAll('select').forEach(s=>s.addEventListener('change',()=>form.requestSubmit()));document.querySelector('[data-member-page-size]')?.addEventListener('change',e=>{const u=new URL(location.href);u.searchParams.set('pageSize',e.target.value);u.searchParams.set('page','1');location.assign(u);});});
