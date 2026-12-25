import { describe, test, expect, afterEach } from '@jest/globals';
import { focusFirstProblem } from './FineDialog.razor.js';

function body(html) {
    const element = document.createElement('div');
    element.innerHTML = html;
    document.body.appendChild(element);
    return element;
}

describe('FineDialog focusFirstProblem', () => {
    afterEach(() => {
        document.body.innerHTML = '';
    });

    test('focuses the first field marked invalid', () => {
        focusFirstProblem(body('<input id="a"><input id="b" aria-invalid="true"><input id="c" aria-invalid="true">'));

        expect(document.activeElement.id).toBe('b');
    });

    test('focuses the first field inside a marked group', () => {
        focusFirstProblem(body('<fieldset aria-describedby="squad-problem"><input id="squad" type="radio"></fieldset>'));

        expect(document.activeElement.id).toBe('squad');
    });

    test('leaves focus alone when nothing is marked', () => {
        focusFirstProblem(body('<input id="a" aria-describedby="a-hint">'));

        expect(document.activeElement).toBe(document.body);
    });
});
