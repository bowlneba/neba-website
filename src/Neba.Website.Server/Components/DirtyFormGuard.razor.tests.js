import { describe, test, expect, beforeEach, afterEach, jest } from '@jest/globals';
import { watch } from './DirtyFormGuard.razor.js';

const STAY_AT = 'http://localhost/form';
let watches = [];
let routed;

// Stands in for the router: it hears a click on the document, and leaves alone one already marked as handled.
function router(event) {
    if (!event.defaultPrevented) {
        routed.push(event.target.closest('a')?.getAttribute('href'));
        event.preventDefault();
    }
}

function guard(answer = null) {
    const dotNet = { invokeMethodAsync: jest.fn(() => Promise.resolve(answer)) };
    const handle = watch(dotNet);
    watches.push(handle);
    return { dotNet, handle };
}

function link(attributes = {}) {
    const element = document.createElement('a');
    Object.entries({ href: '/elsewhere', ...attributes }).forEach(([name, value]) => element.setAttribute(name, value));
    document.body.appendChild(element);
    return element;
}

function click(element, init = {}) {
    element.dispatchEvent(new MouseEvent('click', { bubbles: true, cancelable: true, composed: true, button: 0, ...init }));
}

const settle = () => new Promise((resolve) => setTimeout(resolve, 0));

describe('DirtyFormGuard', () => {
    beforeEach(() => {
        routed = [];
        window.history.replaceState(null, '', '/form');
        document.addEventListener('click', router);
    });

    afterEach(() => {
        watches.forEach((handle) => handle.dispose());
        watches = [];
        document.removeEventListener('click', router);
        document.body.innerHTML = '';
        jest.restoreAllMocks();
    });

    test('asks the guard about a link and follows it when allowed', async () => {
        const { dotNet } = guard();

        click(link());
        await settle();

        expect(dotNet.invokeMethodAsync).toHaveBeenCalledWith('MayFollow', 'http://localhost/elsewhere');
        expect(routed).toEqual(['/elsewhere']);
    });

    test.each(['otpauth://totp/x?secret=y', 'mailto:a@example.com', 'tel:5550100'])(
        'quiets the browser prompt for %s, which opens another app',
        (href) => {
            guard(STAY_AT);
            const element = link({ href });
            const unload = { stopImmediatePropagation: jest.fn() };

            click(element);
            window.nebaNavigationHold.beforeUnload(unload);

            expect(unload.stopImmediatePropagation).toHaveBeenCalled();
        },
    );

    test('leaves the browser prompt alone after a click on another site', () => {
        guard(STAY_AT);
        const unload = { stopImmediatePropagation: jest.fn() };

        click(link({ href: 'https://example.com/' }));
        window.nebaNavigationHold.beforeUnload(unload);

        expect(unload.stopImmediatePropagation).not.toHaveBeenCalled();
    });

    test('holds a refused link until the person leaves', async () => {
        const { handle } = guard(STAY_AT);

        click(link());
        await settle();
        expect(routed).toEqual([]);

        handle.leave();
        expect(routed).toEqual(['/elsewhere']);
    });

    test('forgets a refused link when the person stays', async () => {
        const { handle } = guard(STAY_AT);
        click(link());
        await settle();

        handle.stay();
        handle.leave();

        expect(routed).toEqual([]);
    });

    test('lets other listeners hear a held click', async () => {
        guard(STAY_AT);
        const heard = jest.fn();
        const element = link();
        element.addEventListener('click', heard);

        click(element);
        await settle();

        expect(heard).toHaveBeenCalled();
    });

    test('follows the link when the guard cannot be asked', async () => {
        const handle = watch({ invokeMethodAsync: () => Promise.reject(new Error('gone')) });
        watches.push(handle);

        click(link());
        await settle();

        expect(routed).toEqual(['/elsewhere']);
    });

    test('stops at the first guard that refuses', async () => {
        const first = guard();
        const second = guard(STAY_AT);
        const third = guard();

        click(link());
        await settle();

        expect(first.dotNet.invokeMethodAsync).toHaveBeenCalled();
        expect(second.dotNet.invokeMethodAsync).toHaveBeenCalled();
        expect(third.dotNet.invokeMethodAsync).not.toHaveBeenCalled();
        expect(routed).toEqual([]);
    });

    test.each([
        ['an in-page link', { href: '#main-content' }, {}],
        ['a link to another site', { href: 'https://example.com/' }, {}],
        ['a link to a new tab', { target: '_blank' }, {}],
        ['a download', { download: '' }, {}],
        ['a click with a modifier key', {}, { ctrlKey: true }],
        ['a middle click', {}, { button: 1 }],
    ])('leaves %s alone', async (_, attributes, init) => {
        const { dotNet } = guard(STAY_AT);

        click(link(attributes), init);
        await settle();

        expect(dotNet.invokeMethodAsync).not.toHaveBeenCalled();
        expect(routed).toHaveLength(1);
    });

    test('stops listening once the last guard is gone', async () => {
        const { dotNet, handle } = guard(STAY_AT);
        handle.dispose();

        click(link());
        await settle();

        expect(dotNet.invokeMethodAsync).not.toHaveBeenCalled();
        expect(window.nebaNavigationHold).toBeUndefined();
    });

    test('holds Back, puts the address back, and goes back when the person leaves', async () => {
        const { handle } = guard(STAY_AT);
        window.history.replaceState(null, '', '/earlier');
        const push = jest.spyOn(window.history, 'pushState');
        const back = jest.spyOn(window.history, 'back').mockImplementation(() => {});
        const event = new PopStateEvent('popstate');
        const stopped = jest.spyOn(event, 'stopImmediatePropagation');

        window.nebaNavigationHold.popState(event);
        await settle();

        expect(stopped).toHaveBeenCalled();
        expect(push).toHaveBeenCalledWith(null, '', STAY_AT);

        handle.leave();
        expect(back).toHaveBeenCalled();

        // The step back that leave() asked for goes straight to the router.
        const next = new PopStateEvent('popstate');
        const stoppedNext = jest.spyOn(next, 'stopImmediatePropagation');
        window.nebaNavigationHold.popState(next);
        expect(stoppedNext).not.toHaveBeenCalled();
    });

    test('replays an allowed Back for the router', async () => {
        guard();
        const heard = jest.fn();
        const listener = (event) => {
            window.nebaNavigationHold.popState(event);
            heard();
        };
        const dispatch = jest.spyOn(window, 'dispatchEvent');
        window.addEventListener('popstate', listener);

        window.nebaNavigationHold.popState(new PopStateEvent('popstate'));
        await settle();

        expect(dispatch).toHaveBeenCalledTimes(1);
        expect(heard).toHaveBeenCalledTimes(1);
        window.removeEventListener('popstate', listener);
    });

    test('takes focus from a field before asking about Back', async () => {
        guard();
        const field = document.createElement('input');
        document.body.appendChild(field);
        field.focus();

        window.nebaNavigationHold.popState(new PopStateEvent('popstate'));
        await settle();

        expect(document.activeElement).not.toBe(field);
    });

    test("keeps the browser's own prompt quiet only after the person has chosen to leave", async () => {
        jest.useFakeTimers();
        const { handle } = guard(STAY_AT);
        const unload = () => {
            const event = new Event('beforeunload');
            const stopped = jest.spyOn(event, 'stopImmediatePropagation');
            window.nebaNavigationHold.beforeUnload(event);
            return stopped.mock.calls.length > 0;
        };

        click(link());
        await jest.advanceTimersByTimeAsync(0);
        expect(unload()).toBe(false);

        handle.leave();
        expect(unload()).toBe(true);

        await jest.advanceTimersByTimeAsync(2000);
        expect(unload()).toBe(false);
        jest.useRealTimers();
    });
});
