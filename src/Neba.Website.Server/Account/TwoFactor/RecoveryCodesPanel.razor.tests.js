import { describe, test, expect, jest, beforeEach, afterEach } from '@jest/globals';
import { initialize, REVOKE_DELAY_MILLISECONDS } from './RecoveryCodesPanel.razor.js';

const CODES = ['AAAAA-11111', 'BBBBB-22222'];

function makeRoot() {
    const root = document.createElement('div');
    root.innerHTML = `
        <ol>${CODES.map((code) => `<li data-code> ${code} </li>`).join('')}</ol>
        <button type="button" id="copy" data-copy="Codes copied.">Copy codes</button>
        <button type="button" id="download" data-download="bowlneba-recovery-codes.txt">Download</button>
        <button type="button" id="other">Other</button>
        <span role="status" data-status></span>`;
    document.body.appendChild(root);
    return root;
}

// The clipboard answers through a promise, so the message arrives a few turns after the click.
async function click(root, id) {
    root.querySelector(`#${id}`).click();
    await Promise.resolve();
    await Promise.resolve();
}

const status = (root) => root.querySelector('[data-status]').textContent;

function readBlob(blob) {
    return new Promise((resolve) => {
        const reader = new FileReader();
        reader.onload = () => resolve(reader.result);
        reader.readAsText(blob);
    });
}

describe('RecoveryCodesPanel', () => {
    let writeText;

    beforeEach(() => {
        writeText = jest.fn(() => Promise.resolve());
        Object.defineProperty(navigator, 'clipboard', { value: { writeText }, configurable: true });
        URL.createObjectURL = jest.fn(() => 'blob:codes');
        URL.revokeObjectURL = jest.fn();
    });

    afterEach(() => {
        jest.useRealTimers();
        jest.restoreAllMocks();
        document.body.innerHTML = '';
    });

    test('copies every code on its own line and says so', async () => {
        const root = makeRoot();
        initialize(root);

        await click(root, 'copy');

        expect(writeText).toHaveBeenCalledWith(CODES.join('\n'));
        expect(status(root)).toBe('Codes copied.');
    });

    test('copies the attribute value when an element carries one', async () => {
        const root = document.createElement('div');
        root.innerHTML = '<div data-code="ABCDEFGH">ABCD EFGH</div><button id="copy" data-copy="Key copied.">Copy key</button><p data-status></p>';
        document.body.appendChild(root);
        initialize(root);

        await click(root, 'copy');

        expect(writeText).toHaveBeenCalledWith('ABCDEFGH');
        expect(status(root)).toBe('Key copied.');
    });

    test('says to select the text when the clipboard refuses', async () => {
        writeText.mockImplementation(() => Promise.reject(new Error('denied')));
        const root = makeRoot();
        initialize(root);

        await click(root, 'copy');

        expect(status(root)).toBe("Couldn't copy. Select the text instead.");
    });

    test('downloads the codes as a named text file and releases the address afterwards', async () => {
        jest.useFakeTimers();
        let downloaded;
        jest.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(function () {
            downloaded = { name: this.download, href: this.href };
        });
        const root = makeRoot();
        initialize(root);

        root.querySelector('#download').dispatchEvent(new MouseEvent('click', { bubbles: true }));

        expect(downloaded).toEqual({ name: 'bowlneba-recovery-codes.txt', href: 'blob:codes' });
        expect(status(root)).toBe('Download started.');
        expect(document.querySelectorAll('a')).toHaveLength(0);
        expect(URL.revokeObjectURL).not.toHaveBeenCalled();
        jest.advanceTimersByTime(REVOKE_DELAY_MILLISECONDS);
        expect(URL.revokeObjectURL).toHaveBeenCalledWith('blob:codes');

        jest.useRealTimers();
        await expect(readBlob(URL.createObjectURL.mock.calls[0][0])).resolves.toBe(`${CODES.join('\n')}\n`);
    });

    test('ignores other clicks', async () => {
        const root = makeRoot();
        initialize(root);

        await click(root, 'other');

        expect(writeText).not.toHaveBeenCalled();
        expect(status(root)).toBe('');
    });

    test('stops listening after dispose', async () => {
        const root = makeRoot();
        const wiring = initialize(root);

        wiring.dispose();
        await click(root, 'copy');

        expect(writeText).not.toHaveBeenCalled();
    });

    test('does nothing without a root', () => {
        expect(() => initialize(null).dispose()).not.toThrow();
    });
});
