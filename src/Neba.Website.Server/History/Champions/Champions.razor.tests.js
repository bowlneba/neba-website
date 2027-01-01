import { describe, test, expect, beforeEach } from '@jest/globals';
import { applyFilter, initialize, dispose } from './Champions.razor.js';

const card = (name) => `<button data-champ-item data-name="${name}">${name}</button>`;
const link = (id, name) => `<a data-champ-name data-bowler-id="${id}" data-name="${name}">${name}</a>`;
const slot = (word) => `<span data-champ-shown="${word}"></span>`;

function render() {
    document.body.innerHTML = `
        <div id="root">
            <input data-champ-search type="search">
            <button class="toolbar-btn">Expand All</button>
            <p data-champ-status></p>
            <div id="elite" data-champ-group>
                <div class="tier-head"><span>${slot('bowler')}</span></div>
                <div><div id="g21" data-champ-group><div><span>${slot('bowler')}</span></div><div>${card('José Marchetti')}</div></div></div>
            </div>
            <div id="std" data-champ-group>
                <div class="tier-head"><span>${slot('bowler')}</span></div>
                <div><div data-champ-group><div><span>${slot('bowler')}</span></div><div>${card('Dana Pelletier')}${card('Lee Fontaine')}</div></div></div>
            </div>
            <div id="y2026" data-champ-year>
                <div class="year-head">${slot('event')}${slot('champion')}</div>
                <table><tbody>
                    <tr id="doubles" data-champ-row><td>${link('1', 'José Marchetti')}${link('3', 'Lee Fontaine')}</td></tr>
                    <tr id="singles" data-champ-row><td>${link('2', 'Dana Pelletier')}</td></tr>
                </tbody></table>
            </div>
            <div id="y2025" data-champ-year>
                <div class="year-head">${slot('event')}${slot('champion')}</div>
                <table><tbody><tr data-champ-row><td>${link('2', 'Dana Pelletier')}</td></tr></tbody></table>
            </div>
        </div>`;
    return document.getElementById('root');
}

const $ = (selector) => document.querySelector(selector);
const text = (selector) => $(selector).textContent.trim();

describe('Champions name search', () => {
    let root;

    beforeEach(() => {
        root = render();
    });

    test.each(['jose', 'JOSÉ', 'che', 'josé mar'])('matches part of a name, ignoring case and accents: %s', (term) => {
        applyFilter(root, term);

        expect($('[data-name="José Marchetti"]').hidden).toBe(false);
        expect($('[data-name="Dana Pelletier"]').hidden).toBe(true);
    });

    test('hides empty groups, tiers, rows and years', () => {
        applyFilter(root, 'jose');

        expect($('#std').hidden).toBe(true);
        expect($('#singles').hidden).toBe(true);
        expect($('#y2025').hidden).toBe(true);
    });

    test('keeps co-champions on a matching row and counts them', () => {
        applyFilter(root, 'jose');

        expect($('#doubles').hidden).toBe(false);
        expect(text('#y2026 [data-champ-shown="event"]')).toBe('1 event');
        expect(text('#y2026 [data-champ-shown="champion"]')).toBe('2 champions');
    });

    test('writes bowler counts and the status line', () => {
        applyFilter(root, 'jose');

        expect(text('#elite .tier-head [data-champ-shown]')).toBe('1 bowler');
        expect(text('#g21 [data-champ-shown]')).toBe('1 bowler');
        expect(text('[data-champ-status]')).toBe('Showing 1 of 3 champions');
    });

    test('says when nothing matches', () => {
        applyFilter(root, 'zzz');

        expect(text('[data-champ-status]')).toBe('No champions found.');
    });

    test('restores everything when the box is cleared', () => {
        applyFilter(root, 'jose');
        applyFilter(root, '');

        expect(document.querySelectorAll('[hidden]')).toHaveLength(0);
        expect(root.classList.contains('is-searching')).toBe(false);
        expect($('.toolbar-btn').disabled).toBe(false);
        expect(text('#y2026 [data-champ-shown="event"]')).toBe('');
        expect(text('[data-champ-status]')).toBe('');
    });

    test('blocks headers and toolbar buttons only during a search, and stops after dispose', () => {
        let clicks = 0;
        const onClick = () => { clicks += 1; };
        document.addEventListener('click', onClick);
        initialize(root);
        const input = $('[data-champ-search]');

        $('.tier-head').click();
        input.value = 'jose';
        input.dispatchEvent(new Event('input'));
        $('.tier-head').click();

        expect(clicks).toBe(1);
        expect($('.toolbar-btn').disabled).toBe(true);
        expect($('.tier-head').getAttribute('aria-disabled')).toBe('true');

        dispose(root);
        $('.tier-head').click();

        expect(clicks).toBe(2);
        document.removeEventListener('click', onClick);
    });
});
