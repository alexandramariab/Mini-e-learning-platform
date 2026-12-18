document.addEventListener("DOMContentLoaded", function () {
    const editorContainer = document.getElementById("quillEditor");
    const textForm = document.getElementById("addTextBlockForm");
    const textContentInput = document.getElementById("textContentInput");

    if (!editorContainer || typeof window.Quill === "undefined") {
        return;
    }

    const quill = new window.Quill("#quillEditor", {
        theme: "snow",
        placeholder: "Write the lesson text here...",
        modules: {
            toolbar: [
                [{ header: [1, 2, 3, false] }],
                ["bold", "italic", "underline", "strike"],
                [{ list: "ordered" }, { list: "bullet" }],
                ["link", "code-block"],
                ["clean"]
            ]
        }
    });

    if (textForm && textContentInput) {
        textForm.addEventListener("submit", function (e) {
            const plainText = quill.getText().trim();
            const html = quill.root.innerHTML;

            if (plainText.length === 0 && !html.includes("<img")) {
                e.preventDefault();
                quill.focus();
                return;
            }

            textContentInput.value = html;
        });
    }
});