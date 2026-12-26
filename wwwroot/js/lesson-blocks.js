document.addEventListener("DOMContentLoaded", function () {
    const QuillCtor = window.Quill;
    if (typeof QuillCtor === "undefined") {
        return;
    }

    const maxLength = 5000;

    // 1. Add Text Block (#quillEditor)
    const editorContainer = document.getElementById("quillEditor");
    const textForm = document.getElementById("addTextBlockForm");
    const textContentInput = document.getElementById("textContentInput");
    const validationMessage = document.getElementById("quillValidationMessage");

    if (editorContainer) {
        const quill = new QuillCtor("#quillEditor", {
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
            quill.on("text-change", function () {
                if (validationMessage && quill.getText().trim().length > 0) {
                    validationMessage.classList.add("d-none");
                }
            });

            textForm.addEventListener("submit", function (e) {
                const plainText = quill.getText().trim();
                const html = quill.root.innerHTML;

                if (plainText.length === 0 && !html.includes("<img")) {
                    e.preventDefault();
                    if (validationMessage) {
                        validationMessage.textContent = "Please enter text in the editor before submitting.";
                        validationMessage.classList.remove("d-none");
                    }
                    quill.focus();
                    return;
                }

                if (html.length > maxLength) {
                    e.preventDefault();
                    if (validationMessage) {
                        validationMessage.textContent = "This section is a bit too long (maximum 5000 characters). Try splitting the text into two smaller blocks to continue.";
                        validationMessage.classList.remove("d-none");
                    }
                    quill.focus();
                    return;
                }

                if (validationMessage) {
                    validationMessage.classList.add("d-none");
                }

                textContentInput.setAttribute("value", html);
            });
        }
    }

    // 2. Edit Text Block (#quillEditEditor)
    const editEditorEl = document.getElementById("quillEditEditor");
    const editFormEl = document.getElementById("editTextBlockForm");
    const editHiddenInput = document.getElementById("editTextContentInput");

    if (editEditorEl) {
        const editQuill = new QuillCtor("#quillEditEditor", {
            theme: "snow",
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

        if (editFormEl && editHiddenInput) {
            editFormEl.addEventListener("submit", function () {
                editHiddenInput.setAttribute("value", editQuill.root.innerHTML);
            });
        }
    }
});