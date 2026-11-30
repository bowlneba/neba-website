import { describe, test, expect, beforeEach, jest } from '@jest/globals';
import { setBodyOverflow, focusElement, focusDialog, enableFocusTrap, disableFocusTrap, rememberFocus, restoreFocus } from './NebaModal.razor.js';

/**
 * Makes an element appear "visible" to isFocusable by overriding getClientRects
 * to return a non-empty list (jsdom always returns empty by default).
 */
function makeVisible(el) {
    el.getClientRects = () => [{}]; // .length === 1
}

function buildDialog() {
    const dialog = document.createElement('div');
    dialog.tabIndex = -1;
    const input = document.createElement('input');
    dialog.appendChild(input);
    document.body.appendChild(dialog);
    return { dialog, input };
}

describe('NebaModal', () => {
    beforeEach(() => {
        document.body.innerHTML = '';
        document.body.style.overflow = '';
        disableFocusTrap(); // reset module-level trap state
    });

    describe('setBodyOverflow', () => {
        // The module keeps its locks between tests.
        beforeEach(() => {
            setBodyOverflow('first', false);
            setBodyOverflow('second', false);
        });

        test('should set body overflow to hidden when a dialog takes the lock', () => {
            setBodyOverflow('first', true);

            expect(document.body.style.overflow).toBe('hidden');
        });

        test('should clear body overflow when the only holder releases it', () => {
            setBodyOverflow('first', true);

            setBodyOverflow('first', false);

            expect(document.body.style.overflow).toBe('');
        });

        test('should stay locked when a dialog that holds no lock reports closed', () => {
            setBodyOverflow('first', true);

            setBodyOverflow('second', false);

            expect(document.body.style.overflow).toBe('hidden');
        });

        test('should stay locked until every holder releases it', () => {
            setBodyOverflow('first', true);
            setBodyOverflow('second', true);

            setBodyOverflow('second', false);

            expect(document.body.style.overflow).toBe('hidden');
        });

        test('should release after one call however often the holder locked', () => {
            setBodyOverflow('first', true);
            setBodyOverflow('first', true);

            setBodyOverflow('first', false);

            expect(document.body.style.overflow).toBe('');
        });

        test('should leave an overflow set elsewhere alone when no lock is held', () => {
            document.body.style.overflow = 'hidden';

            setBodyOverflow('first', false);

            expect(document.body.style.overflow).toBe('hidden');
        });
    });

    describe('focusElement', () => {
        test('should call focus with preventScroll option on a valid element', () => {
            const el = document.createElement('button');
            document.body.appendChild(el);
            const focusSpy = jest.spyOn(el, 'focus');

            focusElement(el);

            expect(focusSpy).toHaveBeenCalledWith({ preventScroll: true });
        });

        test('should return early without throwing when element is null', () => {
            expect(() => focusElement(null)).not.toThrow();
        });

        test('should return early without throwing when focus is not a function', () => {
            expect(() => focusElement({ focus: 'not-a-function' })).not.toThrow();
        });
    });

    describe('focusDialog', () => {
        test('should focus the dialog when focus is outside it', () => {
            const { dialog } = buildDialog();

            focusDialog(dialog);

            expect(document.activeElement).toBe(dialog);
        });

        test('should leave focus on a field the user already reached inside the dialog', () => {
            const { dialog, input } = buildDialog();
            input.focus();

            focusDialog(dialog);

            expect(document.activeElement).toBe(input);
        });

        test('should return early without throwing when the dialog is null', () => {
            expect(() => focusDialog(null)).not.toThrow();
        });

        function buildForm(html) {
            const dialog = document.createElement('div');
            dialog.tabIndex = -1;
            dialog.innerHTML = `<button>Close</button><div class="neba-modal-body">${html}</div>`;
            document.body.appendChild(dialog);
            dialog.querySelectorAll('input, textarea, select, button').forEach(makeVisible);
            return dialog;
        }

        test('should focus the first field in the body', () => {
            const dialog = buildForm('<input type="radio"><input id="first" type="text"><textarea></textarea>');

            focusDialog(dialog);

            expect(document.activeElement.id).toBe('first');
        });

        test('should skip fields that are disabled, read only or hidden', () => {
            const dialog = buildForm('<input disabled><input readonly><input id="hidden"><textarea id="first"></textarea>');
            dialog.querySelector('#hidden').getClientRects = () => [];

            focusDialog(dialog);

            expect(document.activeElement.id).toBe('first');
        });

        test('should wait for a loading body before choosing the first field', async () => {
            const dialog = buildForm('<div aria-busy="true"></div><textarea id="later"></textarea>');

            focusDialog(dialog);
            expect(document.activeElement).toBe(dialog);

            const loading = dialog.querySelector('[aria-busy]');
            const input = document.createElement('input');
            input.id = 'first';
            makeVisible(input);
            loading.replaceWith(input);
            await Promise.resolve();

            expect(document.activeElement.id).toBe('first');
        });

        test('should focus the first field when the busy flag is turned off in place', async () => {
            const dialog = buildForm('<div aria-busy="true"></div><textarea id="first"></textarea>');
            focusDialog(dialog);

            dialog.querySelector('[aria-busy]').setAttribute('aria-busy', 'false');
            await Promise.resolve();

            expect(document.activeElement.id).toBe('first');
        });

        test('should leave focus on the dialog when told not to focus a field', () => {
            const dialog = buildForm('<input id="first" type="text">');

            focusDialog(dialog, false);

            expect(document.activeElement).toBe(dialog);
        });

        test('should not move focus after loading when the user has moved it', async () => {
            const dialog = buildForm('<div aria-busy="true"></div><textarea id="chosen"></textarea>');
            focusDialog(dialog);
            dialog.querySelector('#chosen').focus();

            dialog.querySelector('[aria-busy]').remove();
            await Promise.resolve();

            expect(document.activeElement.id).toBe('chosen');
        });
    });

    describe('rememberFocus and restoreFocus', () => {
        test('should return focus to the remembered element', () => {
            const trigger = document.createElement('button');
            const other = document.createElement('button');
            document.body.append(trigger, other);
            trigger.focus();
            rememberFocus();
            other.focus();

            restoreFocus();

            expect(document.activeElement).toBe(trigger);
        });

        test('should do nothing when the remembered element left the page', () => {
            const trigger = document.createElement('button');
            const other = document.createElement('button');
            document.body.append(trigger, other);
            trigger.focus();
            rememberFocus();
            trigger.remove();
            other.focus();

            restoreFocus();

            expect(document.activeElement).toBe(other);
        });

        test('should restore only once per remember', () => {
            const trigger = document.createElement('button');
            const other = document.createElement('button');
            document.body.append(trigger, other);
            trigger.focus();
            rememberFocus();
            restoreFocus();
            other.focus();

            restoreFocus();

            expect(document.activeElement).toBe(other);
        });
    });

    describe('enableFocusTrap', () => {
        test('should return early without throwing when element is null', () => {
            expect(() => enableFocusTrap(null)).not.toThrow();
        });

        test('should not intercept non-Tab keys', () => {
            document.body.innerHTML = '<div id="dialog"><button id="btn">Btn</button></div>';
            const dialog = document.getElementById('dialog');
            const btn = document.getElementById('btn');
            makeVisible(btn);
            const focusSpy = jest.spyOn(btn, 'focus');

            enableFocusTrap(dialog);

            dialog.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true }));
            dialog.dispatchEvent(new KeyboardEvent('keydown', { key: 'a', bubbles: true }));

            expect(focusSpy).not.toHaveBeenCalled();
        });

        test('should prevent default and focus container when no focusable elements on Tab', () => {
            document.body.innerHTML = '<div id="dialog"></div>';
            const dialog = document.getElementById('dialog');
            const focusSpy = jest.spyOn(dialog, 'focus');

            enableFocusTrap(dialog);

            dialog.dispatchEvent(new KeyboardEvent('keydown', { key: 'Tab', bubbles: true, cancelable: true }));

            expect(focusSpy).toHaveBeenCalledWith({ preventScroll: true });
        });

        test('should wrap Tab forward from last focusable to first', () => {
            document.body.innerHTML = `
                <div id="dialog">
                    <button id="first">First</button>
                    <button id="last">Last</button>
                </div>
            `;
            const dialog = document.getElementById('dialog');
            const first = document.getElementById('first');
            const last = document.getElementById('last');
            makeVisible(first);
            makeVisible(last);

            enableFocusTrap(dialog);
            last.focus(); // set document.activeElement to last

            const firstFocusSpy = jest.spyOn(first, 'focus');
            dialog.dispatchEvent(new KeyboardEvent('keydown', { key: 'Tab', bubbles: true, cancelable: true }));

            expect(firstFocusSpy).toHaveBeenCalledWith({ preventScroll: true });
        });

        test('should not wrap Tab when focus is in the middle focusable element', () => {
            document.body.innerHTML = `
                <div id="dialog">
                    <button id="first">First</button>
                    <button id="middle">Middle</button>
                    <button id="last">Last</button>
                </div>
            `;
            const dialog = document.getElementById('dialog');
            const first = document.getElementById('first');
            const middle = document.getElementById('middle');
            const last = document.getElementById('last');
            makeVisible(first);
            makeVisible(middle);
            makeVisible(last);

            enableFocusTrap(dialog);
            middle.focus();

            const firstFocusSpy = jest.spyOn(first, 'focus');
            const event = new KeyboardEvent('keydown', { key: 'Tab', bubbles: true, cancelable: true });
            const wasNotCanceled = dialog.dispatchEvent(event);

            expect(wasNotCanceled).toBe(true);
            expect(firstFocusSpy).not.toHaveBeenCalled();
        });

        test('should wrap Shift+Tab backward from first focusable to last', () => {
            document.body.innerHTML = `
                <div id="dialog">
                    <button id="first">First</button>
                    <button id="last">Last</button>
                </div>
            `;
            const dialog = document.getElementById('dialog');
            const first = document.getElementById('first');
            const last = document.getElementById('last');
            makeVisible(first);
            makeVisible(last);

            enableFocusTrap(dialog);
            first.focus(); // set document.activeElement to first

            const lastFocusSpy = jest.spyOn(last, 'focus');
            dialog.dispatchEvent(new KeyboardEvent('keydown', { key: 'Tab', shiftKey: true, bubbles: true, cancelable: true }));

            expect(lastFocusSpy).toHaveBeenCalledWith({ preventScroll: true });
        });

        test('should not wrap Shift+Tab when focus is in the middle focusable element', () => {
            document.body.innerHTML = `
                <div id="dialog">
                    <button id="first">First</button>
                    <button id="middle">Middle</button>
                    <button id="last">Last</button>
                </div>
            `;
            const dialog = document.getElementById('dialog');
            const first = document.getElementById('first');
            const middle = document.getElementById('middle');
            const last = document.getElementById('last');
            makeVisible(first);
            makeVisible(middle);
            makeVisible(last);

            enableFocusTrap(dialog);
            middle.focus();

            const lastFocusSpy = jest.spyOn(last, 'focus');
            const event = new KeyboardEvent('keydown', { key: 'Tab', shiftKey: true, bubbles: true, cancelable: true });
            const wasNotCanceled = dialog.dispatchEvent(event);

            expect(wasNotCanceled).toBe(true);
            expect(lastFocusSpy).not.toHaveBeenCalled();
        });

        test('should return early when lastFocusable cannot be resolved', () => {
            document.body.innerHTML = `
                <button id="outside">Outside</button>
                <div id="dialog">
                    <button id="first">First</button>
                    <button id="last">Last</button>
                </div>
            `;
            const dialog = document.getElementById('dialog');
            const outside = document.getElementById('outside');
            const first = document.getElementById('first');
            const last = document.getElementById('last');
            makeVisible(first);
            makeVisible(last);

            const atSpy = jest.spyOn(Array.prototype, 'at').mockReturnValue(undefined);

            enableFocusTrap(dialog);
            outside.focus();

            const firstFocusSpy = jest.spyOn(first, 'focus');
            const event = new KeyboardEvent('keydown', { key: 'Tab', bubbles: true, cancelable: true });
            const wasNotCanceled = dialog.dispatchEvent(event);

            expect(wasNotCanceled).toBe(true);
            expect(firstFocusSpy).not.toHaveBeenCalled();

            atSpy.mockRestore();
        });

        test('should redirect Tab to first focusable when focus is outside dialog', () => {
            document.body.innerHTML = `
                <button id="outside">Outside</button>
                <div id="dialog">
                    <button id="first">First</button>
                    <button id="last">Last</button>
                </div>
            `;
            const dialog = document.getElementById('dialog');
            const outside = document.getElementById('outside');
            const first = document.getElementById('first');
            const last = document.getElementById('last');
            makeVisible(first);
            makeVisible(last);

            enableFocusTrap(dialog);
            outside.focus(); // focus is outside the dialog

            const firstFocusSpy = jest.spyOn(first, 'focus');
            dialog.dispatchEvent(new KeyboardEvent('keydown', { key: 'Tab', bubbles: true, cancelable: true }));

            expect(firstFocusSpy).toHaveBeenCalledWith({ preventScroll: true });
        });

        test('should redirect Shift+Tab to last focusable when focus is outside dialog', () => {
            document.body.innerHTML = `
                <button id="outside">Outside</button>
                <div id="dialog">
                    <button id="first">First</button>
                    <button id="last">Last</button>
                </div>
            `;
            const dialog = document.getElementById('dialog');
            const outside = document.getElementById('outside');
            const first = document.getElementById('first');
            const last = document.getElementById('last');
            makeVisible(first);
            makeVisible(last);

            enableFocusTrap(dialog);
            outside.focus();

            const lastFocusSpy = jest.spyOn(last, 'focus');
            dialog.dispatchEvent(new KeyboardEvent('keydown', { key: 'Tab', shiftKey: true, bubbles: true, cancelable: true }));

            expect(lastFocusSpy).toHaveBeenCalledWith({ preventScroll: true });
        });

        test('should disable previous trap when enabling a new one', () => {
            document.body.innerHTML = `
                <div id="d1"><button id="b1">B1</button></div>
                <div id="d2"><button id="b2">B2</button></div>
            `;
            const d1 = document.getElementById('d1');
            const d2 = document.getElementById('d2');
            const b1 = document.getElementById('b1');
            const b2 = document.getElementById('b2');
            makeVisible(b1);
            makeVisible(b2);

            enableFocusTrap(d1);
            enableFocusTrap(d2); // should remove d1's listener

            // d1's trap was removed — Tab on d1 should not wrap b1
            b1.focus();
            const b1FocusSpy = jest.spyOn(b1, 'focus');
            d1.dispatchEvent(new KeyboardEvent('keydown', { key: 'Tab', bubbles: true, cancelable: true }));

            expect(b1FocusSpy).not.toHaveBeenCalled();
        });

        test('should exclude elements with aria-hidden="true" from focusable set', () => {
            document.body.innerHTML = `
                <div id="dialog">
                    <button id="visible">Visible</button>
                    <div id="aria-div" tabindex="0" aria-hidden="true">Hidden</div>
                </div>
            `;
            const dialog = document.getElementById('dialog');
            const visible = document.getElementById('visible');
            const ariaDiv = document.getElementById('aria-div');
            makeVisible(visible);
            makeVisible(ariaDiv); // visible in layout but aria-hidden

            enableFocusTrap(dialog);
            visible.focus();

            // Only visible is focusable — Tab from last wraps to first (both = visible)
            const visibleFocusSpy = jest.spyOn(visible, 'focus');
            dialog.dispatchEvent(new KeyboardEvent('keydown', { key: 'Tab', bubbles: true, cancelable: true }));

            expect(visibleFocusSpy).toHaveBeenCalledWith({ preventScroll: true });
        });

        test('should exclude elements with disabled attribute from focusable set', () => {
            document.body.innerHTML = `
                <div id="dialog">
                    <button id="btn">Enabled</button>
                    <div id="disabled-div" tabindex="0">Disabled via attr</div>
                </div>
            `;
            const dialog = document.getElementById('dialog');
            const btn = document.getElementById('btn');
            const disabledDiv = document.getElementById('disabled-div');
            makeVisible(btn);
            makeVisible(disabledDiv);
            disabledDiv.setAttribute('disabled', ''); // disabled but has tabindex — excluded by isFocusable

            enableFocusTrap(dialog);
            btn.focus();

            // Only btn is focusable — Tab from last (btn) wraps to first (btn)
            const btnFocusSpy = jest.spyOn(btn, 'focus');
            dialog.dispatchEvent(new KeyboardEvent('keydown', { key: 'Tab', bubbles: true, cancelable: true }));

            expect(btnFocusSpy).toHaveBeenCalledWith({ preventScroll: true });
        });

        test('should exclude elements with no layout rects from focusable set', () => {
            document.body.innerHTML = `
                <div id="dialog">
                    <button id="visible">Visible</button>
                    <button id="invisible">Invisible</button>
                </div>
            `;
            const dialog = document.getElementById('dialog');
            const visible = document.getElementById('visible');
            // 'invisible' is not makeVisible — jsdom returns empty getClientRects by default

            makeVisible(visible);

            enableFocusTrap(dialog);
            visible.focus();

            // Only visible is focusable — Tab wraps to itself
            const visibleFocusSpy = jest.spyOn(visible, 'focus');
            dialog.dispatchEvent(new KeyboardEvent('keydown', { key: 'Tab', bubbles: true, cancelable: true }));

            expect(visibleFocusSpy).toHaveBeenCalledWith({ preventScroll: true });
        });

        test('should exclude non-HTMLElement elements from focusable set', () => {
            document.body.innerHTML = `
                <div id="dialog">
                    <button id="btn">Only Html Button</button>
                    <svg id="icon" tabindex="0"></svg>
                </div>
            `;

            const dialog = document.getElementById('dialog');
            const btn = document.getElementById('btn');
            const icon = document.getElementById('icon');

            makeVisible(btn);
            icon.getClientRects = () => [{}];

            enableFocusTrap(dialog);
            btn.focus();

            const event = new KeyboardEvent('keydown', { key: 'Tab', bubbles: true, cancelable: true });
            const wasNotCanceled = dialog.dispatchEvent(event);

            expect(wasNotCanceled).toBe(false);
        });
    });

    describe('disableFocusTrap', () => {
        test('should remove keydown handler so Tab no longer wraps', () => {
            document.body.innerHTML = `
                <div id="dialog">
                    <button id="first">First</button>
                    <button id="last">Last</button>
                </div>
            `;
            const dialog = document.getElementById('dialog');
            const first = document.getElementById('first');
            const last = document.getElementById('last');
            makeVisible(first);
            makeVisible(last);

            enableFocusTrap(dialog);
            disableFocusTrap();

            last.focus();
            const firstFocusSpy = jest.spyOn(first, 'focus');
            dialog.dispatchEvent(new KeyboardEvent('keydown', { key: 'Tab', bubbles: true, cancelable: true }));

            expect(firstFocusSpy).not.toHaveBeenCalled();
        });

        test('should be safe to call without an active trap', () => {
            expect(() => disableFocusTrap()).not.toThrow();
        });

        test('should be safe to call multiple times', () => {
            expect(() => {
                disableFocusTrap();
                disableFocusTrap();
            }).not.toThrow();
        });
    });
});
