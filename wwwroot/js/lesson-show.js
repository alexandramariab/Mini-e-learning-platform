(function () {
    // 1. Meniu lateral pliabil (stânga)
    var workspace = document.querySelector('.lesson-workspace');
    var btnCollapse = document.getElementById('btnCollapseSidebar');
    var btnExpand = document.getElementById('btnExpandSidebar');

    function setSidebarCollapsed(collapsed) {
        if (!workspace) return;
        if (collapsed) {
            workspace.classList.add('sidebar-collapsed');
            if (btnExpand) {
                btnExpand.classList.remove('d-none');
                btnExpand.classList.add('d-inline-flex');
            }
        } else {
            workspace.classList.remove('sidebar-collapsed');
            if (btnExpand) {
                btnExpand.classList.add('d-none');
                btnExpand.classList.remove('d-inline-flex');
            }
        }
        updateLessonProgress();
    }

    if (btnCollapse) {
        btnCollapse.addEventListener('click', function () {
            setSidebarCollapsed(true);
        });
    }

    if (btnExpand) {
        btnExpand.addEventListener('click', function () {
            setSidebarCollapsed(false);
        });
    }

    if (window.innerWidth < 992) {
        setSidebarCollapsed(true);
    }

    // 2. Bară de progres la scroll
    var lessonCard = document.getElementById('lessonCard');
    var progressBar = document.getElementById('lessonScrollProgressBar');
    var progressPercentLabel = document.getElementById('lessonScrollPercent');

    function updateLessonProgress() {
        if (!lessonCard || !progressBar) return;

        var rect = lessonCard.getBoundingClientRect();
        var viewportHeight = window.innerHeight || document.documentElement.clientHeight;
        var headerOffset = 64;

        var scrollableDistance = lessonCard.offsetHeight - (viewportHeight - headerOffset);
        var percent = 0;

        if (scrollableDistance <= 0) {
            var visibleRatio = Math.min(1, Math.max(0, (viewportHeight - rect.top) / Math.max(1, rect.height)));
            percent = Math.round(visibleRatio * 100);
        } else {
            var scrolledInsideCard = headerOffset - rect.top;
            percent = Math.round(Math.min(100, Math.max(0, (scrolledInsideCard / scrollableDistance) * 100)));
        }

        progressBar.style.width = percent + '%';
        progressBar.setAttribute('aria-valuenow', String(percent));
        if (progressPercentLabel) {
            progressPercentLabel.textContent = percent + '%';
        }
    }

    window.addEventListener('scroll', updateLessonProgress, { passive: true });
    window.addEventListener('resize', updateLessonProgress);
    updateLessonProgress();

    // 3. Comutare panouri inserare blocuri și sincronizare Quill la submit (doar în modul editor)
    var selector = document.getElementById('blockTypeSelector');
    var btnText = document.getElementById('btnChooseText');
    var btnImage = document.getElementById('btnChooseImage');
    var btnEmbed = document.getElementById('btnChooseEmbed');

    var panelText = document.getElementById('panelTextBlock');
    var panelImage = document.getElementById('panelImageBlock');
    var panelEmbed = document.getElementById('panelEmbedBlock');

    var cancelButtons = document.querySelectorAll('.btn-cancel-block');

    function hideAllPanels() {
        if (panelText) panelText.classList.add('d-none');
        if (panelImage) panelImage.classList.add('d-none');
        if (panelEmbed) panelEmbed.classList.add('d-none');
    }

    function showPanel(panel) {
        if (!selector || !panel) return;
        selector.classList.add('d-none');
        hideAllPanels();
        panel.classList.remove('d-none');
        panel.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
    }

    function resetInserter() {
        hideAllPanels();
        if (selector) {
            selector.classList.remove('d-none');
        }
    }

    if (btnText) btnText.addEventListener('click', function () { showPanel(panelText); });
    if (btnImage) btnImage.addEventListener('click', function () { showPanel(panelImage); });
    if (btnEmbed) btnEmbed.addEventListener('click', function () { showPanel(panelEmbed); });

    cancelButtons.forEach(function (btn) {
        btn.addEventListener('click', resetInserter);
    });

    var textForm = document.getElementById('addTextBlockForm');
    if (textForm) {
        textForm.addEventListener('submit', function () {
            var textInput = document.getElementById('textContentInput');
            var quillEditor = document.querySelector('#quillEditor .ql-editor');
            if (!textInput || !quillEditor) return;

            textInput.setAttribute('value', quillEditor.innerHTML);
        });
    }
    const progressWrapper = document.getElementById("lessonProgressWrapper");
    const mainNavbar = document.querySelector("header .navbar");

    function syncProgressBarTop() {
        if (!progressWrapper) return;

        if (!mainNavbar) {
            progressWrapper.style.setProperty("--progress-top", "0px");
            return;
        }

        const navBottom = mainNavbar.getBoundingClientRect().bottom;
        const nextTop = Math.max(0, Math.round(navBottom) - 6);
        progressWrapper.style.setProperty("--progress-top", `${nextTop}px`);
    }

    window.addEventListener("scroll", syncProgressBarTop, { passive: true });
    window.addEventListener("resize", syncProgressBarTop, { passive: true });
    syncProgressBarTop();
})();