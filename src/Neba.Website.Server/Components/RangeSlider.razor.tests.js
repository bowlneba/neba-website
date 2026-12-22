import { describe, test, expect, beforeEach, afterEach, jest } from '@jest/globals';
import { initialize, NOTIFY_DELAY } from './RangeSlider.razor.js';

describe('RangeSlider', () => {
    let root;
    let lower;
    let upper;
    let output;
    let dotNet;

    const drag = (input, value) => {
        input.value = String(value);
        input.dispatchEvent(new Event('input'));
    };
    const release = input => input.dispatchEvent(new Event('change'));

    beforeEach(() => {
        jest.useFakeTimers();
        document.body.innerHTML = `
            <fieldset data-unit=" ft">
                <output></output>
                <span class="fill"></span>
                <input type="range" class="low" min="28" max="58" step="1">
                <input type="range" class="high" min="28" max="58" step="1">
            </fieldset>`;
        root = document.querySelector('fieldset');
        lower = root.querySelector('.low');
        upper = root.querySelector('.high');
        output = root.querySelector('output');
        dotNet = { invokeMethodAsync: jest.fn() };
    });

    afterEach(() => {
        jest.useRealTimers();
    });

    test('should stop the handles crossing', () => {
        initialize(root, dotNet, 35, 45);

        drag(lower, 50);
        expect(lower.value).toBe('45');

        drag(upper, 30);
        expect(upper.value).toBe('45');
    });

    test('should write each readout', () => {
        const slider = initialize(root, dotNet, null, null);
        expect(output.textContent).toBe('Any');

        slider.set(null, 45);
        expect(output.textContent).toBe('Up to 45 ft');
        expect(lower.getAttribute('aria-valuetext')).toBe('No minimum');

        slider.set(35, null);
        expect(output.textContent).toBe('35 ft or more');
        expect(upper.getAttribute('aria-valuetext')).toBe('No maximum');

        slider.set(35, 45);
        expect(output.textContent).toBe('35 ft to 45 ft');
    });

    test('should report null at the ends', () => {
        initialize(root, dotNet, 35, 45);

        drag(lower, 28);
        drag(upper, 58);
        release(upper);
        jest.advanceTimersByTime(NOTIFY_DELAY);

        expect(dotNet.invokeMethodAsync).toHaveBeenCalledWith('NotifyRangeChanged', null, null);
    });

    test('should report once after a burst of changes', () => {
        initialize(root, dotNet, null, null);

        for (const value of [29, 30, 31]) {
            drag(lower, value);
            release(lower);
        }
        jest.advanceTimersByTime(NOTIFY_DELAY);

        expect(dotNet.invokeMethodAsync).toHaveBeenCalledTimes(1);
        expect(dotNet.invokeMethodAsync).toHaveBeenCalledWith('NotifyRangeChanged', 31, null);
    });

    test('should take new values and cancel a pending report', () => {
        const slider = initialize(root, dotNet, null, null);
        drag(lower, 40);
        release(lower);

        slider.set(null, null);
        jest.advanceTimersByTime(NOTIFY_DELAY);

        expect(lower.value).toBe('28');
        expect(upper.value).toBe('58');
        expect(dotNet.invokeMethodAsync).not.toHaveBeenCalled();
    });

    test('should stop listening when disposed', () => {
        const slider = initialize(root, dotNet, null, null);

        slider.dispose();
        drag(lower, 40);
        release(lower);
        jest.advanceTimersByTime(NOTIFY_DELAY);

        expect(output.textContent).toBe('Any');
        expect(dotNet.invokeMethodAsync).not.toHaveBeenCalled();
    });
});
