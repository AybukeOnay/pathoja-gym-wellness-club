window.showAdminToast = function (message, type = "success") {
    const openDialog = document.querySelector("dialog[open]");
    const host = openDialog ||
        document.getElementById("admin-toast-host");

    if (!host) return;

    document.querySelectorAll(".admin-toast").forEach(function (item) { item.remove();});

    const toast = document.createElement("div");
    toast.className = "admin-toast";
    toast.setAttribute("role", type === "error" ? "alert" : "status");

    const content = document.createElement("div");

    const title = document.createElement("strong");
    title.textContent = type === "error" ? "İşlem tamamlanamadı" : "İşlem tamamlandı";

    const text = document.createElement("p");
    text.textContent = message;

    const close = document.createElement("button");
    close.type = "button";
    close.className = "admin-toast-close";
    close.setAttribute("aria-label", "Bildirimi kapat");
    close.textContent = "×";

    content.append(title, text);
    toast.append(content, close);
    host.append(toast);

    const timer = window.setTimeout(function () {
        toast.remove();
    }, type === "error" ? 10000 : 5000);

    close.addEventListener("click", function () {
        window.clearTimeout(timer);
        toast.remove();
    });
};

document.addEventListener("DOMContentLoaded", function () {
    const host = document.getElementById("admin-toast-host");
    const message = host?.dataset.successMessage;
    if (message) {
        window.showAdminToast(message);
        delete host.dataset.successMessage;
    }
});