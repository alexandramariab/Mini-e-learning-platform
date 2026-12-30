(function () {
    const stateClasses = [
        'bg-light',
        'text-muted',
        'border-secondary-subtle',
        'bg-success-subtle',
        'text-success-emphasis',
        'border-success'
    ];

    const normalizeHtml = (html) => {
        const temp = document.createElement('div');
        temp.innerHTML = html ?? '';
        const cleaned = temp.innerHTML.replace(/>\s+</g, '><').trim();

        if (!cleaned || cleaned === '<p></p>' || cleaned === '<p><br></p>') {
            return '<p><br></p>';
        }

        return cleaned;
    };

    const readRadioGroupValue = (group, name) => {
        const selector = name
            ? `input[type="radio"][name="${name}"]:checked`
            : 'input[type="radio"]:checked';
        const checkedRadio = group.querySelector(selector);
        if (!checkedRadio) return '';
        const raw = Reflect.get(checkedRadio, 'value');
        return raw === undefined || raw === null ? '' : String(raw);
    };

    const readControlValue = (group, el, kind) => {
        if (kind === 'radio') {
            const radioName = el ? String(Reflect.get(el, 'name') ?? '') : '';
            return readRadioGroupValue(group, radioName);
        }

        if (!el) return '';

        const tagName = String(Reflect.get(el, 'tagName') ?? '').toUpperCase();
        const typeAttr = String(Reflect.get(el, 'type') ?? '').toLowerCase();

        if (tagName === 'INPUT' && typeAttr === 'checkbox') {
            return Reflect.get(el, 'checked') ? 'true' : 'false';
        }

        const raw = Reflect.get(el, 'value');
        return raw === undefined || raw === null ? '' : String(raw);
    };

    const findControl = (group) => {
        const fileInput = group.querySelector('input[type="file"]');
        if (fileInput) {
            return { control: fileInput, kind: 'file' };
        }

        const quillContainer = group.querySelector('.ql-container, #quillEditEditor, [data-quill-editor]');
        if (quillContainer) {
            return { control: quillContainer, kind: 'quill' };
        }

        const radioInput = group.querySelector('input[type="radio"]');
        if (radioInput) {
            return { control: radioInput, kind: 'radio' };
        }

        const visibleControl = group.querySelector(
            'input:not([type="hidden"]):not([type="file"]):not([type="radio"]), textarea, select'
        );
        if (visibleControl) {
            return { control: visibleControl, kind: 'standard' };
        }

        const hiddenControl = group.querySelector('input[type="hidden"]');
        if (hiddenControl) {
            return { control: hiddenControl, kind: 'standard' };
        }

        return { control: null, kind: 'none' };
    };

    const applyVisualState = (group, control, badge, isModified) => {
        group.classList.remove(...stateClasses);
        if (control) {
            control.classList.remove(...stateClasses);
        }

        if (isModified) {
            group.classList.add('bg-success-subtle', 'text-success-emphasis', 'border-success');
            if (control) {
                control.classList.add('bg-success-subtle', 'text-success-emphasis', 'border-success');
            }
            if (badge) {
                badge.classList.remove('d-none');
            }
        } else {
            group.classList.add('bg-light', 'text-muted', 'border-secondary-subtle');
            if (control) {
                control.classList.add('bg-light', 'text-muted', 'border-secondary-subtle');
            }
            if (badge) {
                badge.classList.add('d-none');
            }
        }
    };

    const initLiveEdit = () => {
        const saveBtn = document.getElementById('saveChangesBtn')
            || document.querySelector('[data-live-save]');
        const trackedGroups = Array.from(
            document.querySelectorAll('[data-track-field], [data-track-block]')
        );

        if (!saveBtn || trackedGroups.length === 0) return;

        const items = trackedGroups.map((group) => {
            const badge = group.querySelector('[data-edited-badge]');
            const { control, kind } = findControl(group);

            let initialValue = group.getAttribute('data-initial-value') ?? '';
            if (kind === 'quill') {
                initialValue = normalizeHtml(initialValue);
            } else if (!group.hasAttribute('data-initial-value') && control && kind !== 'file') {
                initialValue = readControlValue(group, control, kind);
            }

            return {
                group,
                badge,
                control,
                kind,
                initialValue,
                currentValue: initialValue,
                fileModified: false
            };
        });

        const refreshAll = () => {
            let anyModified = false;

            items.forEach((item) => {
                const isModified = item.kind === 'file'
                    ? item.fileModified
                    : item.currentValue !== item.initialValue;

                if (isModified) {
                    anyModified = true;
                }

                applyVisualState(item.group, item.control, item.badge, isModified);
            });

            saveBtn.toggleAttribute('disabled', !anyModified);
        };

        items.forEach((item) => {
            if (!item.control) return;

            if (item.kind === 'file') {
                item.control.addEventListener('change', () => {
                    const files = Reflect.get(item.control, 'files');
                    item.fileModified = Boolean(files && files.length > 0);
                    refreshAll();
                });
                return;
            }

            if (item.kind === 'quill') {
                const syncQuill = () => {
                    const qlEditor = item.control.querySelector('.ql-editor');
                    const rawHtml = qlEditor ? qlEditor.innerHTML : item.control.innerHTML;
                    item.currentValue = normalizeHtml(rawHtml);
                    refreshAll();
                };

                item.control.addEventListener('input', syncQuill);
                item.control.addEventListener('keyup', syncQuill);
                item.control.addEventListener('mouseup', syncQuill);
                item.control.addEventListener('change', syncQuill);

                setTimeout(() => {
                    const qlInstance = Reflect.get(item.control, '__quill');
                    if (qlInstance && typeof qlInstance.on === 'function') {
                        qlInstance.on('text-change', syncQuill);
                    }
                    const qlEditor = item.control.querySelector('.ql-editor');
                    if (qlEditor) {
                        item.initialValue = normalizeHtml(qlEditor.innerHTML);
                        item.currentValue = item.initialValue;
                    }
                    refreshAll();
                }, 50);

                return;
            }

            if (item.kind === 'radio') {
                const radioName = String(Reflect.get(item.control, 'name') ?? '');
                const radios = Array.from(
                    radioName
                        ? item.group.querySelectorAll(`input[type="radio"][name="${radioName}"]`)
                        : item.group.querySelectorAll('input[type="radio"]')
                );

                const syncRadio = () => {
                    item.currentValue = readRadioGroupValue(item.group, radioName);
                    refreshAll();
                };

                radios.forEach((radio) => {
                    radio.addEventListener('change', syncRadio);
                    radio.addEventListener('click', syncRadio);
                });

                return;
            }

            const syncStandard = () => {
                item.currentValue = readControlValue(item.group, item.control, item.kind);
                refreshAll();
            };

            item.control.addEventListener('input', syncStandard);
            item.control.addEventListener('change', syncStandard);
            item.group.addEventListener('click', () => {
                setTimeout(syncStandard, 0);
            });
            item.group.addEventListener('keyup', syncStandard);
        });

        refreshAll();
    };

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', initLiveEdit);
    } else {
        initLiveEdit();
    }
})();