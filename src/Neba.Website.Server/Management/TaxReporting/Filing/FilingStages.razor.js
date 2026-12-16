const STEPS = { ArrowRight: 1, ArrowDown: 1, ArrowLeft: -1, ArrowUp: -1 };

/** The tab to move to for a key, or null when the key is not ours. Left and right wrap. */
export function targetIndex(key, index, count) {
    if (key === 'Home') {
        return 0;
    }

    if (key === 'End') {
        return count - 1;
    }

    return key in STEPS ? (index + STEPS[key] + count) % count : null;
}

export function initialize(list) {
    list.addEventListener('keydown', (event) => {
        if (event.altKey || event.ctrlKey || event.metaKey) {
            return;
        }

        const tabs = [...list.querySelectorAll('[role="tab"]')];
        const index = tabs.indexOf(event.target.closest('[role="tab"]'));
        const next = index < 0 ? null : targetIndex(event.key, index, tabs.length);

        if (next === null) {
            return;
        }

        event.preventDefault();
        tabs[next].focus();
        tabs[next].click();
    });
}
