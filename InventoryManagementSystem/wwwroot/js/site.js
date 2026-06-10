(() => {
    const animatedSelector = [
        ".page-header",
        ".module-grid a",
        ".metric-card",
        ".content-panel",
        ".form-panel",
        ".login-panel",
        ".table tbody tr"
    ].join(",");

    const applyMotion = () => {
        const items = Array.from(document.querySelectorAll(animatedSelector));

        document.body.classList.add("motion-ready");

        items.forEach((item, index) => {
            item.style.setProperty("--motion-delay", `${Math.min(index * 45, 540)}ms`);
        });

        if (!("IntersectionObserver" in window)) {
            items.forEach(item => item.classList.add("is-visible"));
            return;
        }

        const observer = new IntersectionObserver(entries => {
            entries.forEach(entry => {
                if (entry.isIntersecting) {
                    entry.target.classList.add("is-visible");
                    observer.unobserve(entry.target);
                }
            });
        }, { threshold: 0.12 });

        items.forEach(item => observer.observe(item));
    };

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", applyMotion);
    } else {
        applyMotion();
    }
})();
