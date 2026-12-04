import { WIDE_SCREEN, init } from './management-drawer.js';

const markup = `
    <div data-management-portal>
        <header data-management-behind>
            <button data-management-menu-open aria-expanded="false"><span id="icon"></span></button>
        </header>
        <div data-management-menu-close></div>
        <div data-management-menu tabindex="-1"><a id="first" href="#a">A</a><a id="second" href="#b">B</a></div>
        <main data-management-behind><a id="page" href="#c">C</a></main>
    </div>`;

const $ = (selector) => document.querySelector(selector);
const isOpen = () => $('[data-management-portal]').hasAttribute('data-menu-open');
const openMenu = () => $('#icon').click();
let onWidthChange;

beforeAll(() => {
    globalThis.matchMedia = jest.fn(() => ({ addEventListener: (_, listener) => { onWidthChange = listener; } }));
    init();
});

beforeEach(() => {
    document.body.innerHTML = markup;
});

describe('management-drawer', () => {
    it('opens, moves focus to the first link and makes the rest inert', () => {
        openMenu();

        expect(isOpen()).toBe(true);
        expect(document.activeElement.id).toBe('first');
        expect([...document.querySelectorAll('[data-management-behind]')].every((e) => e.hasAttribute('inert'))).toBe(true);
        expect($('[data-management-menu]').hasAttribute('inert')).toBe(false);
        expect($('[data-management-menu-open]').getAttribute('aria-expanded')).toBe('true');
    });

    it('focuses the drawer itself when it has no link', () => {
        $('[data-management-menu]').innerHTML = '';

        openMenu();

        expect(document.activeElement).toBe($('[data-management-menu]'));
    });

    it.each([
        ['Escape', () => document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }))],
        ['the backdrop', () => $('[data-management-menu-close]').click()],
    ])('closes on %s and returns focus to the menu button', (_, act) => {
        openMenu();

        act();

        expect(isOpen()).toBe(false);
        expect(document.activeElement).toBe($('[data-management-menu-open]'));
        expect(document.querySelectorAll('[inert]')).toHaveLength(0);
        expect($('[data-management-menu-open]').getAttribute('aria-expanded')).toBe('false');
    });

    it('closes on choosing a link, and leaves focus to the new page', () => {
        openMenu();

        $('#second').click();

        expect(isOpen()).toBe(false);
        expect(document.activeElement).not.toBe($('[data-management-menu-open]'));
    });

    it('ignores other keys and links outside the drawer', () => {
        openMenu();

        document.dispatchEvent(new KeyboardEvent('keydown', { key: 'a' }));
        $('#page').click();

        expect(isOpen()).toBe(true);
    });

    it('closes when the screen widens, and not when it narrows', () => {
        openMenu();

        onWidthChange({ matches: false });
        const openAfterNarrowing = isOpen();
        onWidthChange({ matches: true });

        expect(globalThis.matchMedia).toHaveBeenCalledWith(WIDE_SCREEN);
        expect(openAfterNarrowing).toBe(true);
        expect(isOpen()).toBe(false);
        expect(document.querySelectorAll('[inert]')).toHaveLength(0);
    });

    it('keeps working after the page is swapped in place', () => {
        document.body.innerHTML = markup;

        openMenu();

        expect(isOpen()).toBe(true);
    });

    it('does nothing outside the portal', () => {
        document.body.innerHTML = '<button data-management-menu-open></button>';

        $('[data-management-menu-open]').click();
        document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));

        expect($('button').hasAttribute('aria-expanded')).toBe(false);
    });

    it('stays open on Escape from a dialog opened from the menu', () => {
        openMenu();
        $('[data-management-menu]').insertAdjacentHTML('beforeend', '<div class="neba-modal-backdrop"><div id="dialog"></div></div>');

        $('#dialog').dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));

        expect(isOpen()).toBe(true);
    });
});
