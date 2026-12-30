document.addEventListener("DOMContentLoaded", function () {
    if (!window.Quill) return;
    const maxLength = 5000;
    const toolbar = [
        [{ header: [1, 2, 3, false] }],
        ["bold", "italic", "underline", "strike"],
        [{ list: "ordered" }, { list: "bullet" }],
        ["link", "code-block"],
        ["clean"]
    ];

    function setup(editorId, formId, inputId) {
        const container = document.getElementById(editorId);
        const form = document.getElementById(formId);
        const input = document.getElementById(inputId);
        if (!container) return;

        const quill = new Quill(container, { theme: "snow", placeholder: "Write the lesson text here...", modules: { toolbar } });
        if (!form || !input) return;

        let message = document.getElementById("quillValidationMessage");
        if (!message) {
            message = document.createElement("div");
            message.className = "text-danger small mb-2 d-none";
            message.setAttribute("role", "alert");
            form.prepend(message);
        }
        quill.on("text-change", () => message.classList.add("d-none"));

        form.addEventListener("submit", function (e) {
            const html = quill.root.innerHTML;
            let error = "";
            if (!quill.getText().trim() && !html.includes("<img")) {
                error = "Please enter text in the editor before submitting.";
            } else if (html.length > maxLength) {
                error = "This section is a bit too long (maximum 5000 characters). Try splitting the text into two smaller blocks to continue.";
            }
            if (error) {
                e.preventDefault();
                message.textContent = error;
                message.classList.remove("d-none");
                quill.focus();
                return;
            }
            input.value = html;
        });
    }

    setup("quillEditor", "addTextBlockForm", "textContentInput");
    setup("quillEditEditor", "editTextBlockForm", "editTextContentInput");
});