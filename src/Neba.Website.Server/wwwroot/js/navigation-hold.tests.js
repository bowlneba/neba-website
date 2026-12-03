import { describe, test, expect, beforeAll, afterEach, jest } from '@jest/globals';

describe('navigation-hold', () => {
    beforeAll(async () => {
        await import('./navigation-hold.js');
    });

    afterEach(() => {
        delete window.nebaNavigationHold;
    });

    test.each([
        ['popstate', 'popState'],
        ['beforeunload', 'beforeUnload'],
    ])('hands %s to whoever holds navigation', (type, method) => {
        window.nebaNavigationHold = { [method]: jest.fn() };
        const event = new Event(type);

        window.dispatchEvent(event);

        expect(window.nebaNavigationHold[method]).toHaveBeenCalledWith(event);
    });

    test('does nothing while no one holds navigation', () => {
        expect(() => window.dispatchEvent(new Event('popstate'))).not.toThrow();
    });
});
