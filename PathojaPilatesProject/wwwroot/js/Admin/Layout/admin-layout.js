document.addEventListener('DOMContentLoaded',()=>{if(!document.body.classList.contains('teacher-panel'))return;document.querySelectorAll('.report-table,.history-table-wrapper table').forEach(table=>{const headings=[...table.querySelectorAll('thead th')].map(th=>th.textContent.trim());table.querySelectorAll('tbody tr').forEach(row=>[...row.cells].forEach((cell,i)=>{if(cell.colSpan===1)cell.dataset.mobileLabel=headings[i]||'';}));});});
﻿document.addEventListener("DOMContentLoaded", function () {
    const body = document.body;
    const toggle = document.querySelector("[data-admin-menu-toggle]");
    const sidebar = document.querySelector(".navbar-static-side");
    const backdrop = document.querySelector(".admin-sidebar-backdrop");
    const mobile = window.matchMedia("(max-width: 991.98px)");

    if (!toggle || !sidebar) return;

    function updateMenuState() {
        const isOpen = mobile.matches ? body.classList.contains("admin-sidebar-open") : !body.classList.contains("admin-sidebar-hidden");
        toggle.setAttribute("aria-expanded", String(isOpen));
        sidebar.inert = !isOpen;
    }

    function closeMobileMenu() {
        body.classList.remove("admin-sidebar-open");
        updateMenuState();
    }

    toggle.addEventListener("click", function () {
        if (mobile.matches) {
            body.classList.toggle("admin-sidebar-open");
        } else {
            body.classList.toggle("admin-sidebar-hidden");
        }

        updateMenuState();
    });

    backdrop?.addEventListener("click", function () {
        closeMobileMenu();
        toggle.focus();
    });

    document.addEventListener("keydown", function (event) {
        if (event.key === "Escape" && body.classList.contains("admin-sidebar-open")) {
            closeMobileMenu();
            toggle.focus();
        }
    });

    mobile.addEventListener("change", function () {
        body.classList.remove("admin-sidebar-open", "admin-sidebar-hidden");

        updateMenuState();
    });

    if (window.jQuery?.fn.metisMenu) {
        window.jQuery("#side-menu").metisMenu();
    }

    updateMenuState();
});