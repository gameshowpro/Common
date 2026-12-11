// Opens a native <dialog> modally and closes it when the dimmed backdrop is clicked. Escape, focus return and the inert page
// behind come from the browser. Used by GspAboutDialog.
//
// A dialog can be locked (showModal's second argument, setLocked): it then cannot be dismissed. closedBy "none" stops the
// browser's own close requests where it supports the property, a prevented cancel covers the first Escape, the backdrop
// click is ignored, and a close that slips through anyway (Chrome closes a modal dialog on a second Escape even when the
// first cancel was prevented) opens it again. Once the lock ends, or when the dialog was never locked, an unlocked close
// is reported to the optional .NET reference's OnDialogClosed.
function state(dialog) {
    return dialog.gspState ??= { locked: false, ref: null, hooked: false };
}

function hook(dialog) {
    const s = state(dialog);
    if (s.hooked) {
        return;
    }
    s.hooked = true;
    // A click whose target is the dialog element itself landed on the backdrop: the dialog's content fills the rest.
    dialog.addEventListener("click", e => {
        if (e.target === dialog && !s.locked) {
            dialog.close();
        }
    });
    dialog.addEventListener("cancel", e => {
        if (s.locked) {
            e.preventDefault();
        }
    });
    dialog.addEventListener("close", () => {
        if (s.locked) {
            if (!dialog.open) {
                dialog.showModal();
                applyLock(dialog, true);
            }
            return;
        }
        s.ref?.invokeMethodAsync("OnDialogClosed").catch(() => { /* the component is gone */ });
    });
}

function applyLock(dialog, locked) {
    const s = state(dialog);
    s.locked = locked;
    if ("closedBy" in dialog) {
        dialog.closedBy = locked ? "none" : "closerequest";
    }
}

function focusNotice(dialog) {
    const target = dialog.querySelector(".gsp-about-notice") ?? dialog;
    if (!target.hasAttribute("tabindex")) {
        target.setAttribute("tabindex", "-1");
    }
    target.focus({ preventScroll: true });
}

export function showModal(dialog, locked, ref) {
    if (!dialog) {
        return;
    }
    hook(dialog);
    const s = state(dialog);
    if (ref) {
        s.ref = ref;
    }
    if (!dialog.open) {
        dialog.showModal();
    }
    if (locked) {
        applyLock(dialog, true);
        focusNotice(dialog);
    }
}

// Ends or starts the lock on an open dialog. When it ends, focus moves to the dismiss button only if it is still on the
// dialog, its notice or the page body; a user who has moved on is not pulled back.
export function setLocked(dialog, locked) {
    if (!dialog) {
        return;
    }
    hook(dialog);
    applyLock(dialog, locked);
    if (locked && dialog.open) {
        focusNotice(dialog);
    }
}

export function focusDismiss(dialog) {
    if (!dialog || !dialog.open) {
        return;
    }
    const active = document.activeElement;
    if (active === dialog || active === document.body || active === null || active.classList.contains("gsp-about-notice")) {
        dialog.querySelector(".gsp-dialog-foot button:not([disabled])")?.focus();
    }
}
