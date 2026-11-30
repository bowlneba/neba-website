/** Ids of the open dialogs that hold the scroll lock. */
const scrollLocks = new Set();

/**
 * Takes or releases one dialog's hold on page scrolling. The page scrolls again only when no dialog holds it.
 * A dialog that holds no lock changes nothing, so closed dialogs can call this on every render.
 * @param {string} owner - Id of the calling dialog.
 * @param {boolean} hidden - True to prevent scrolling, false to release this dialog's hold.
 */
export function setBodyOverflow(owner, hidden) {
    const wasHeld = scrollLocks.delete(owner);

    if (hidden) {
        scrollLocks.add(owner);
    } else if (!wasHeld) {
        return;
    }

    document.body.style.overflow = scrollLocks.size > 0 ? 'hidden' : '';
}

const focusableSelector = [
    'a[href]',
    'area[href]',
    'button:not([disabled])',
    'input:not([disabled]):not([type="hidden"])',
    'select:not([disabled])',
    'textarea:not([disabled])',
    'iframe',
    'object',
    'embed',
    '[contenteditable]:not([contenteditable="false"])',
    '[tabindex]:not([tabindex="-1"])'
].join(',');

/** @type {HTMLElement | null} */
let trappedElement = null;

/** @type {((event: KeyboardEvent) => void) | null} */
let trapKeyDownHandler = null;

/**
 * Focuses a DOM element without scrolling the page.
 * @param {HTMLElement | null} element - The element to focus.
 */
export function focusElement(element) {
    if (!element || typeof element.focus !== 'function') {
        return;
    }

    element.focus({ preventScroll: true });
}

const fieldSelector = [
    'input:not([type])',
    'input[type="text"]',
    'input[type="search"]',
    'input[type="email"]',
    'input[type="tel"]',
    'input[type="url"]',
    'input[type="number"]',
    'input[type="password"]',
    'input[type="date"]',
    'textarea',
    'select'
].map((field) => `${field}:not([disabled]):not([readonly])`).join(',');

/**
 * Moves focus into a dialog that just opened: to its first field, or to the dialog itself when it has none.
 * Leaves focus alone when it is already inside: this call crosses the circuit, so the user may have started
 * typing in a field, and taking focus then would lose their input.
 * @param {HTMLElement | null} dialog - The dialog element.
 * @param {boolean} [focusField] - False to leave focus on the dialog itself.
 */
export function focusDialog(dialog, focusField = true) {
    if (!dialog || dialog.contains(document.activeElement)) {
        return;
    }

    focusElement(dialog);

    if (!focusField) {
        return;
    }

    if (!isLoading(dialog)) {
        focusFirstField(dialog);
        return;
    }

    // The first field may not be rendered yet, so choose it once the loading placeholder is gone.
    const observer = new MutationObserver(() => {
        if (isLoading(dialog)) {
            return;
        }

        observer.disconnect();

        if (document.activeElement === dialog) {
            focusFirstField(dialog);
        }
    });

    observer.observe(dialog, { subtree: true, childList: true, attributes: true, attributeFilter: ['aria-busy'] });
}

/**
 * Whether the dialog is still showing a loading placeholder.
 * @param {HTMLElement} dialog - The dialog element.
 * @returns {boolean} True while any part is busy.
 */
function isLoading(dialog) {
    return dialog.querySelector('[aria-busy="true"]') !== null;
}

/**
 * Focuses the first field in the dialog body that can take focus, if there is one.
 * @param {HTMLElement} dialog - The dialog element.
 */
function focusFirstField(dialog) {
    const fields = dialog.querySelectorAll('.neba-modal-body :is(input, textarea, select)');
    const first = Array.from(fields).find((field) => field.matches(fieldSelector) && isFocusable(field));

    if (first) {
        focusElement(first);
    }
}

/** @type {HTMLElement | null} */
let returnFocusElement = null;

/**
 * Remembers the focused element so restoreFocus can return to it after a dialog closes.
 */
export function rememberFocus() {
    returnFocusElement = document.activeElement instanceof HTMLElement ? document.activeElement : null;
}

/**
 * Returns focus to the element rememberFocus captured, if it is still in the page.
 */
export function restoreFocus() {
    const element = returnFocusElement;
    returnFocusElement = null;

    if (element?.isConnected) {
        focusElement(element);
    }
}

/**
 * Enables a keyboard focus trap for the provided dialog element.
 * @param {HTMLElement | null} element - The dialog element to trap focus within.
 */
export function enableFocusTrap(element) {
    if (!element) {
        return;
    }

    disableFocusTrap();

    trapKeyDownHandler = (event) => {
        if (event.key !== 'Tab') {
            return;
        }

        const focusableElements = getFocusableElements(element);

        if (focusableElements.length === 0) {
            event.preventDefault();
            focusElement(element);
            return;
        }

        const firstFocusable = focusableElements[0];
        const lastFocusable = focusableElements.at(-1);
        const activeElement = document.activeElement;

        if (!lastFocusable) {
            return;
        }

        if (event.shiftKey) {
            if (activeElement === firstFocusable || !element.contains(activeElement)) {
                event.preventDefault();
                focusElement(lastFocusable);
            }

            return;
        }

        if (activeElement === lastFocusable || !element.contains(activeElement)) {
            event.preventDefault();
            focusElement(firstFocusable);
        }
    };

    element.addEventListener('keydown', trapKeyDownHandler);
    trappedElement = element;
}

/**
 * Disables the currently active keyboard focus trap.
 */
export function disableFocusTrap() {
    if (trappedElement && trapKeyDownHandler) {
        trappedElement.removeEventListener('keydown', trapKeyDownHandler);
    }

    trappedElement = null;
    trapKeyDownHandler = null;
}

/**
 * Gets all currently focusable elements within the provided container.
 * @param {HTMLElement} container - The parent container.
 * @returns {HTMLElement[]} Focusable child elements in tab order.
 */
function getFocusableElements(container) {
    return Array.from(container.querySelectorAll(focusableSelector))
        .filter((candidate) => isFocusable(candidate));
}

/**
 * Determines whether an element can currently receive focus.
 * @param {Element} element - The element to evaluate.
 * @returns {element is HTMLElement} True when focusable.
 */
function isFocusable(element) {
    if (!(element instanceof HTMLElement)) {
        return false;
    }

    if (element.hasAttribute('disabled') || element.getAttribute('aria-hidden') === 'true') {
        return false;
    }

    return element.getClientRects().length > 0;
}
