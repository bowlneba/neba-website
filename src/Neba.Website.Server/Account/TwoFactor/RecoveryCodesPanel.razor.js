// Copy and download for secrets shown on the two-factor page: recovery codes, and the setup key. The listener runs in
// the browser so the click itself makes the clipboard call. Nothing here logs or keeps what it reads.

// A browser can read the file after click() returns, so the address is released a little later.
export const REVOKE_DELAY_MILLISECONDS = 1000;

const COPY_FAILED = "Couldn't copy. Select the text instead.";

function readSecrets(root) {
    return [...root.querySelectorAll('[data-code]')]
        .map((element) => element.dataset.code || element.textContent.trim())
        .join('\n');
}

function say(root, message) {
    const status = root.querySelector('[data-status]');

    if (status) {
        status.textContent = message;
    }
}

async function copy(root, message) {
    try {
        await navigator.clipboard.writeText(readSecrets(root));
        say(root, message);
    } catch {
        say(root, COPY_FAILED);
    }
}

function download(root, fileName) {
    const url = URL.createObjectURL(new Blob([readSecrets(root) + '\n'], { type: 'text/plain' }));
    const link = document.createElement('a');

    link.href = url;
    link.download = fileName;
    document.body.appendChild(link);
    link.click();
    link.remove();

    setTimeout(() => URL.revokeObjectURL(url), REVOKE_DELAY_MILLISECONDS);
    say(root, 'Download started.');
}

/**
 * Wires the [data-copy] and [data-download] buttons inside root. What they take is every [data-code] element inside
 * it: the attribute's value, or the element's text when the attribute is empty. [data-status] reports the result.
 */
export function initialize(root) {
    const onClick = (event) => {
        const button = event.target.closest('[data-copy],[data-download]');

        if (!button) {
            return;
        }

        if (button.hasAttribute('data-copy')) {
            copy(root, button.getAttribute('data-copy'));
        } else {
            download(root, button.getAttribute('data-download'));
        }
    };

    root?.addEventListener('click', onClick);

    return {
        dispose() {
            root?.removeEventListener('click', onClick);
        },
    };
}
