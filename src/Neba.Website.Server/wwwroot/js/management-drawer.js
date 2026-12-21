// Both portals' drawer (Management and Tournament) on a narrow screen. It listens on the document and looks elements up as it needs them,
// so it keeps working after Blazor swaps the page in place.

// Keep in step with the max-width in PortalFrame.razor.css.
export const WIDE_SCREEN = '(min-width: 901px)';

const portal = () => document.querySelector('[data-management-portal]');
const isOpen = () => portal()?.hasAttribute('data-menu-open') ?? false;

export function open() {
    const root = portal();
    if (!root) {
        return;
    }

    root.setAttribute('data-menu-open', '');
    setBehind(root, true);

    const menu = root.querySelector('[data-management-menu]');
    (menu?.querySelector('a, button') ?? menu)?.focus();
}

export function close({ returnFocus = true } = {}) {
    const root = portal();
    if (!root || !isOpen()) {
        return;
    }

    root.removeAttribute('data-menu-open');
    setBehind(root, false);

    if (returnFocus) {
        root.querySelector('[data-management-menu-open]')?.focus();
    }
}

// Everything outside the drawer becomes inert, which keeps focus and screen readers inside it.
function setBehind(root, inert) {
    root.querySelectorAll('[data-management-behind]').forEach((element) => element.toggleAttribute('inert', inert));
    root.querySelector('[data-management-menu-open]')?.setAttribute('aria-expanded', String(inert));
}

function onClick(event) {
    if (event.target.closest('[data-management-menu-open]')) {
        open();
    } else if (event.target.closest('[data-management-menu-close]')) {
        close();
    } else if (event.target.closest('[data-management-menu] a')) {
        close({ returnFocus: false });
    }
}

function onKeyDown(event) {
    // Escape inside a dialog opened from the menu closes the dialog, and the menu stays.
    if (event.key === 'Escape' && !event.target.closest?.('.neba-modal-backdrop')) {
        close();
    }
}

export function init() {
    document.addEventListener('click', onClick);
    document.addEventListener('keydown', onKeyDown);

    // A drawer left open while the screen widens would leave the page inert behind a sidebar that is always there.
    globalThis.matchMedia(WIDE_SCREEN).addEventListener('change', (query) => {
        if (query.matches) {
            close({ returnFocus: false });
        }
    });
}
