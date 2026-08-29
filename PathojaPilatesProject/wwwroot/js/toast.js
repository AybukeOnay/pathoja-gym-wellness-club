function showToast(message, type = "success") {
    let container = document.querySelector(".custom-toast-container");
    if (!container) {
        container = document.createElement("div");
        container.className = "custom-toast-container";
        document.body.appendChild(container);
    }

    let icon = "";
    if (type === "success") icon = '<i class="fa fa-check-circle"></i>';
    if (type === "warning") icon = '<i class="fa fa-exclamation-circle"></i>';
    if (type === "error") icon = '<i class="fa fa-times-circle"></i>';

    const toast = document.createElement("div");
    toast.className = `custom-toast ${type}`;
    toast.innerHTML = `${icon} <span>${message}</span>`;

    container.appendChild(toast);

    setTimeout(() => {
        toast.remove();
    },6000);
}
