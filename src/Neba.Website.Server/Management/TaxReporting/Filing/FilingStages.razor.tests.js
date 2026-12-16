import { describe, test, expect, beforeEach, jest } from '@jest/globals';
import { initialize, targetIndex } from './FilingStages.razor.js';

describe('targetIndex', () => {
    test.each([
        ['ArrowRight', 0, 1],
        ['ArrowRight', 2, 0],
        ['ArrowLeft', 0, 2],
        ['ArrowDown', 1, 2],
        ['ArrowUp', 1, 0],
        ['Home', 2, 0],
        ['End', 0, 2],
        ['Enter', 0, null],
    ])('%s from %i goes to %s', (key, index, expected) => {
        expect(targetIndex(key, index, 3)).toBe(expected);
    });
});

describe('initialize', () => {
    let tabs;
    const clicked = jest.fn();

    beforeEach(() => {
        clicked.mockClear();
        document.body.innerHTML = '<div role="tablist"><button role="tab"><b>1</b></button><button role="tab">2</button></div>';
        tabs = [...document.querySelectorAll('[role="tab"]')];
        tabs[1].addEventListener('click', clicked);
        initialize(document.querySelector('[role="tablist"]'));
    });

    const press = (key, extra = {}) => {
        const event = new KeyboardEvent('keydown', { key, bubbles: true, cancelable: true, ...extra });
        tabs[0].dispatchEvent(event);
        return event;
    };

    test('should focus and select the next tab', () => {
        const event = press('ArrowRight');

        expect(document.activeElement).toBe(tabs[1]);
        expect(clicked).toHaveBeenCalledTimes(1);
        expect(event.defaultPrevented).toBe(true);
    });

    test.each([['a', {}], ['ArrowRight', { altKey: true }]])('should leave %s %o alone', (key, extra) => {
        const event = press(key, extra);

        expect(clicked).not.toHaveBeenCalled();
        expect(event.defaultPrevented).toBe(false);
    });
});
