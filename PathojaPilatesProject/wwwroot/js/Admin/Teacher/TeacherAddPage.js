document.addEventListener("DOMContentLoaded", function () {
    const form = document.getElementById("teacher-create-form");
    if (!form) return;

    const categorySelect = document.getElementById("CategoryIds");
    const categoryCount = document.getElementById("teacher-category-count");
    const branchCount = document.getElementById("teacher-branch-count");
    const photoInput = document.getElementById("teacher-photo-input");
    const photoChoose = document.getElementById("teacher-photo-choose");
    const photoRemove = document.getElementById("teacher-photo-remove");
    const photoPreview = document.getElementById("teacher-photo-preview");
    const photoPlaceholder = document.getElementById("teacher-photo-placeholder");
    const photoError = document.getElementById("teacher-photo-error");
    const password = form.querySelector('[name="Teacher.Password"]');
    const passwordToggle = document.getElementById("teacher-password-toggle");
    const submit = document.getElementById("teacher-create-submit");

    let photoUrl = null;
    let submitting = false;

    function updateCounts() {
        categoryCount.textContent =categorySelect.selectedOptions.length + " branş seçildi";
        branchCount.textContent =form.querySelectorAll('input[name="Teacher.BranchIds"]:checked').length + " şube seçildi";
    }

    if (window.jQuery?.fn.select2) {
        window.jQuery(categorySelect)
            .select2({
                width: "100%",
                placeholder: "Branş arayın veya seçin",
                closeOnSelect: false,
                dropdownParent: window.jQuery("#teacher-category-field"),
                language: {
                    noResults: function () {
                        return "Branş bulunamadı.";
                    },
                    searching: function () {
                        return "Aranıyor…";
                    }
                }
            })
            .on("change.teacherCreate", updateCounts);
    } else {
        categorySelect.addEventListener("change", updateCounts);
    }

    form.addEventListener("change", function (event) {
        if (event.target.name === "Teacher.BranchIds") {
            updateCounts();
        }
    });

    function resetPhoto() {
        if (photoUrl) {
            URL.revokeObjectURL(photoUrl);
            photoUrl = null;
        }

        photoPreview.removeAttribute("src");
        photoPreview.hidden = true;
        photoPlaceholder.hidden = false;
        photoRemove.hidden = true;
    }

    function showPhoto() {
        resetPhoto();
        photoError.textContent = "";

        const file = photoInput.files[0];
        if (!file) return;

        const extension = file.name.split(".").pop().toLowerCase();

        if (!["jpg", "jpeg", "png", "webp"].includes(extension)) {
            photoInput.value = "";
            photoError.textContent = "JPG, PNG veya WEBP fotoğraf seçiniz.";
            return;
        }

        if (file.size === 0 || file.size > 2 * 1024 * 1024) {
            photoInput.value = "";
            photoError.textContent = "Fotoğraf en fazla 2 MB olabilir.";
            return;
        }

        photoUrl = URL.createObjectURL(file);
        photoPreview.src = photoUrl;
        photoPreview.hidden = false;
        photoPlaceholder.hidden = true;
        photoRemove.hidden = false;
    }

    photoChoose.addEventListener("click", function () {
        photoInput.click();
    });

    photoInput.addEventListener("change", showPhoto);

    photoRemove.addEventListener("click", function () {
        photoInput.value = "";
        photoError.textContent = "";
        resetPhoto();
    });

    photoPreview.addEventListener("error", function () {
        if (!photoInput.files.length) return;
        photoInput.value = "";
        resetPhoto();
        photoError.textContent ="Fotoğraf görüntülenemedi. Başka bir dosya seçiniz.";
    });

    passwordToggle.addEventListener("click", function () {
        const visible = password.type === "password";
        password.type = visible ? "text" : "password";
        passwordToggle.setAttribute("aria-pressed", String(visible));
        passwordToggle.setAttribute("aria-label", visible ? "Şifreyi gizle" : "Şifreyi göster");
        passwordToggle.querySelector("i").className = visible ? "fa-solid fa-eye-slash" : "fa-solid fa-eye";
    });

    form.addEventListener("submit", function (event) {
        if (submitting || form.dataset.canSave !== "true") {
            event.preventDefault();
            return;
        }

        submitting = true;
        submit.disabled = true;
        submit.textContent = "Kaydediliyor…";
    });

    window.addEventListener("pageshow", function () {
        submitting = false;
        submit.disabled = form.dataset.canSave !== "true";
        submit.textContent = "Kaydet";
    });

    updateCounts();
});