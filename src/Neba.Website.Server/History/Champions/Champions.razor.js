import { normalize } from '../../HallOfFame/HallOfFame.razor.js';

const HEADS = '.tier-head, .year-head';
const instances = new WeakMap();

/** Reads the names once, so typing does not re-normalize them on every keystroke. */
export function buildIndex(root) {
    const entry = (el) => ({ el, name: normalize(el.dataset.name) });

    return {
        cards: [...root.querySelectorAll('[data-champ-item]')].map(entry),
        rows: [...root.querySelectorAll('[data-champ-row]')].map((row) => ({
            row,
            champions: [...row.querySelectorAll('[data-champ-name]')].map(entry),
        })),
    };
}

/** Fills a slot the page leaves empty, for example "2 bowlers". The slot's data-champ-shown names the word. */
function writeCount(slot, count) {
    const word = slot.dataset.champShown;
    const number = document.createElement(word === 'bowler' ? 'span' : 'b');
    number.textContent = String(count);
    slot.replaceChildren(number, ` ${count === 1 ? word : `${word}s`}`);
}

/** Writes only hidden, disabled, aria-disabled, classes and the slots the script owns, never text Blazor renders. */
export function applyFilter(root, search, index = buildIndex(root)) {
    const term = normalize(search);
    const searching = term !== '';
    root.classList.toggle('is-searching', searching);

    let shown = 0;
    index.cards.forEach(({ el, name }) => {
        el.hidden = !name.includes(term);
        if (!el.hidden) {
            shown += 1;
        }
    });

    // Tiers and count groups. Empty ones hide only during a search.
    root.querySelectorAll('[data-champ-group]').forEach((group) => {
        const count = group.querySelectorAll('[data-champ-item]:not([hidden])').length;
        group.hidden = searching && count === 0;

        const slot = group.querySelector(':scope > * > * > [data-champ-shown]');
        if (!slot) {
            return;
        }

        if (searching) {
            writeCount(slot, count);
        } else {
            slot.replaceChildren();
        }
    });

    index.rows.forEach(({ row, champions }) => {
        row.hidden = !champions.some((champion) => champion.name.includes(term));
    });

    // A shown row keeps its co-champions, and they count toward the year's champions.
    root.querySelectorAll('[data-champ-year]').forEach((year) => {
        const rows = [...year.querySelectorAll('[data-champ-row]:not([hidden])')];
        year.hidden = searching && rows.length === 0;

        const ids = rows.flatMap((row) => [...row.querySelectorAll('[data-champ-name]')].map((c) => c.dataset.bowlerId));
        const counts = { event: rows.length, champion: new Set(ids).size };

        year.querySelectorAll('[data-champ-shown]').forEach((slot) => {
            if (searching) {
                writeCount(slot, counts[slot.dataset.champShown]);
            } else {
                slot.replaceChildren();
            }
        });
    });

    const status = root.querySelector('[data-champ-status]');
    if (status) {
        const none = searching && shown === 0;
        status.classList.toggle('champ-status--empty', none);

        if (none) {
            status.textContent = 'No champions found.';
        } else {
            status.textContent = searching ? `Showing ${shown} of ${index.cards.length} champions` : '';
        }
    }

    root.querySelectorAll('.toolbar-btn').forEach((button) => {
        button.disabled = searching;
    });

    root.querySelectorAll(HEADS).forEach((head) => {
        if (searching) {
            head.setAttribute('aria-disabled', 'true');
        } else {
            head.removeAttribute('aria-disabled');
        }
    });
}

export function initialize(root) {
    if (!root || instances.has(root)) {
        return;
    }

    const input = root.querySelector('[data-champ-search]');
    if (!input) {
        return;
    }

    const index = buildIndex(root);
    const onInput = () => applyFilter(root, input.value, index);

    // Blazor listens on the document, so stopping the event here keeps a header from toggling during a search.
    const blockHead = (event) => {
        if (!root.classList.contains('is-searching') || !event.target.closest(HEADS)) {
            return;
        }

        if (event.type === 'keydown') {
            if (event.key !== 'Enter' && event.key !== ' ') {
                return;
            }

            event.preventDefault();
        }

        event.stopPropagation();
    };

    input.addEventListener('input', onInput);
    root.addEventListener('click', blockHead);
    root.addEventListener('keydown', blockHead);

    instances.set(root, () => {
        input.removeEventListener('input', onInput);
        root.removeEventListener('click', blockHead);
        root.removeEventListener('keydown', blockHead);
    });

    applyFilter(root, input.value, index);
}

export function dispose(root) {
    instances.get(root)?.();
    instances.delete(root);
}
