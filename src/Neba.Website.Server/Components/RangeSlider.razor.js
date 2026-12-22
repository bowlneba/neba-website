export const NOTIFY_DELAY = 250;

export function initialize(root, dotNet, low, high) {
    const lower = root.querySelector('.low');
    const upper = root.querySelector('.high');
    const output = root.querySelector('output');
    const fill = root.querySelector('.fill');
    const unit = root.dataset.unit ?? '';
    const min = Number(lower.min);
    const max = Number(lower.max);
    const text = value => `${value}${unit}`;
    const percent = value => (Number(value) - min) / (max - min) * 100;
    const limits = () => [
        Number(lower.value) > min ? Number(lower.value) : null,
        Number(upper.value) < max ? Number(upper.value) : null,
    ];
    let timer;

    const draw = () => {
        const [from, to] = limits();
        if (from === null) {
            output.textContent = to === null ? 'Any' : `Up to ${text(to)}`;
        } else {
            output.textContent = to === null ? `${text(from)} or more` : `${text(from)} to ${text(to)}`;
        }

        fill.style.left = `${percent(lower.value)}%`;
        fill.style.right = `${100 - percent(upper.value)}%`;
        // When the handles meet high up, the lower one must be on top or neither can move.
        lower.style.zIndex = percent(lower.value) > 50 ? '2' : '';
        lower.setAttribute('aria-valuetext', from === null ? 'No minimum' : text(from));
        upper.setAttribute('aria-valuetext', to === null ? 'No maximum' : text(to));
    };

    const onInput = event => {
        if (Number(lower.value) > Number(upper.value)) {
            if (event.target === lower) {
                lower.value = upper.value;
            } else {
                upper.value = lower.value;
            }
        }

        draw();
    };

    // A held arrow key fires many changes; report the last.
    const onChange = () => {
        clearTimeout(timer);
        timer = setTimeout(() => dotNet.invokeMethodAsync('NotifyRangeChanged', ...limits()), NOTIFY_DELAY);
    };

    const set = (from, to) => {
        clearTimeout(timer);
        lower.value = String(from ?? min);
        upper.value = String(to ?? max);
        draw();
    };

    for (const input of [lower, upper]) {
        input.addEventListener('input', onInput);
        input.addEventListener('change', onChange);
    }

    set(low, high);

    return {
        set,
        dispose() {
            clearTimeout(timer);
            for (const input of [lower, upper]) {
                input.removeEventListener('input', onInput);
                input.removeEventListener('change', onChange);
            }
        },
    };
}
