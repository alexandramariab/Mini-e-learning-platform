(function () {
    const $ = id => document.getElementById(id);
    const workspace = document.querySelector(".lesson-workspace");
    if (!workspace) return;

    // Lessons menu
    const setCollapsed = value => workspace.classList.toggle("sidebar-collapsed", value);
    $("btnCollapseSidebar")?.addEventListener("click", () => setCollapsed(true));
    $("btnExpandSidebar")?.addEventListener("click", () => setCollapsed(false));
    document.addEventListener("keydown", e => {
        if (e.key === "Escape" && window.innerWidth < 992) setCollapsed(true);
    });
    setCollapsed(window.innerWidth < 992);

    // Navbar height and reading progress
    const header = document.querySelector("header");
    const navbar = document.querySelector("header .navbar");
    const topbar = $("lessonProgressWrapper");
    const card = $("lessonCard");
    const bar = $("lessonScrollProgressBar");
    const label = $("lessonScrollPercent");

    function update() {
        const stays = [header, navbar].some(el => el && ["fixed", "sticky"].includes(getComputedStyle(el).position));
        document.documentElement.style.setProperty("--nav-h", (stays && navbar ? navbar.offsetHeight : 0) + "px");

        const offset = topbar.getBoundingClientRect().bottom;
        const rect = card.getBoundingClientRect();
        const total = rect.height - (window.innerHeight - offset);
        const percent = total <= 0 ? 100 : Math.round(Math.min(1, Math.max(0, (offset - rect.top) / total)) * 100);
        bar.style.width = percent + "%";
        bar.setAttribute("aria-valuenow", percent);
        label.textContent = "Scrolled " + percent + "%";
    }
    window.addEventListener("scroll", update, { passive: true });
    window.addEventListener("resize", update);
    new ResizeObserver(update).observe(card);
    update();

    // Block inserter (editors only)
    const selector = $("blockTypeSelector");
    const panels = ["panelTextBlock", "panelImageBlock", "panelEmbedBlock"].map($).filter(Boolean);
    const show = panel => {
        panels.forEach(p => p.classList.toggle("d-none", p !== panel));
        selector?.classList.toggle("d-none", !!panel);
        panel?.scrollIntoView({ behavior: "smooth", block: "nearest" });
    };
    [["btnChooseText", "panelTextBlock"], ["btnChooseImage", "panelImageBlock"], ["btnChooseEmbed", "panelEmbedBlock"]]
        .forEach(([button, panel]) => $(button)?.addEventListener("click", () => show($(panel))));
    document.querySelectorAll(".btn-cancel-block").forEach(b => b.addEventListener("click", () => show(null)));

    // Save indicator: block actions save at once, so only a filled-in new block can be unsaved
    const state = $("saveState");
    const inserter = $("blockInserterWrapper");
    if (state && inserter) {
        let saving = false;
        const isDirty = () =>
            !!document.querySelector("#quillEditor .ql-editor")?.textContent.trim() ||
            [...inserter.querySelectorAll("input[type=file], input[type=url]")].some(input => input.value);
        const refresh = () => setTimeout(() => {
            const dirty = isDirty();
            state.textContent = saving ? "Saving…" : dirty ? "Unsaved new block" : "All changes saved";
            state.className = "small " + (saving || dirty ? "text-warning-emphasis fw-semibold" : "text-success");
        });
        ["input", "change", "keyup", "click"].forEach(type => inserter.addEventListener(type, refresh));
        document.addEventListener("submit", e => {
            if (!e.defaultPrevented && inserter.contains(e.target)) {
                saving = true;
                refresh();
            }
        });
        window.addEventListener("beforeunload", e => {
            if (!saving && isDirty()) {
                e.preventDefault();
                e.returnValue = "";
            }
        });
    }
})();