document.addEventListener("DOMContentLoaded", function () {
    const prefersReduce = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    const items = document.querySelectorAll(".reveal-left, .reveal-right");

    if (prefersReduce) {
        items.forEach(el => el.classList.add("reveal-show"));
        return;
    }

    items.forEach(el => el.classList.add("reveal-ready"));

    const io = new IntersectionObserver((entries) => {
        entries.forEach(entry => {
            const ratio = entry.intersectionRatio;

            if (ratio >= 0.20) {
                entry.target.classList.add("reveal-show");
            } else if (ratio <= 0.05) {
                if (!entry.target.classList.contains("reveal-once")) {
                    entry.target.classList.remove("reveal-show");
                }
            }
        });
    }, {
        root: null,
        threshold: [0, 0.05, 0.20, 0.8],
        rootMargin: "0px 0px -40px 0px"
    });

    items.forEach(el => io.observe(el));

    function initialReveal() {
        const vh = window.innerHeight || document.documentElement.clientHeight;
        items.forEach(el => {
            const r = el.getBoundingClientRect();
            const visible = r.top <= vh * 0.8 && r.bottom >= vh * 0.2;
            if (visible) el.classList.add("reveal-show");
        });
    }
    setTimeout(initialReveal, 50);
});
