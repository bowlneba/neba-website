// Scaffolding for the mockup: made-up bowlers, laid out by the decided spot letters. Four to a pair fills A, C, B, D.
const query = new URLSearchParams(location.search);
const current = query.get('squad') ?? '1';
const later = query.get('later') === '1';
const only = query.get('only') === '1';
const all = { 1: ['Saturday, 10:00 AM', 42], 2: ['Saturday, 2:00 PM', 58], 3: ['Sunday, 9:00 AM', 31] };
const squads = only ? { 1: all[1] } : all;
const first = ['Dana', 'Lee', 'Morgan', 'Chris', 'Pat', 'Alex', 'Jamie', 'Robin', 'Casey', 'Terry', 'Jordan'];
const last = ['Abbott', 'Burke', 'Costa', 'Dunn', 'Ellis', 'Foley', 'Grant', 'Hale', 'Irving', 'Joyce', 'Keane', 'Lowell', 'Marsh'];
const nameOf = (n) => `${first[(n * 7 + Number(current)) % first.length]} ${last[(n * 5 + Number(current) * 3) % last.length]}`;
const href = (changes) => {
  const next = new URLSearchParams({ look: document.body.dataset.look, squad: current, ...(later && { later: '1' }), ...(only && { only: '1' }), ...changes });
  for (const key of ['later', 'only']) if (next.get(key) === '0') next.delete(key);
  return `lane-assignments.html?${next}`;
};
const $ = (selector) => document.querySelector(selector);
const [, count] = squads[current];
const pairs = Math.ceil(count / 4);

// One bowler on every lane before a second on any, so a short squad leaves B and D open.
const taken = {};
let n = 0;
for (const letter of ['A', 'C', 'B', 'D']) for (let p = 0; p < pairs && n < count; p += 1) taken[`${p}${letter}`] = nameOf(n++);

document.body.classList.toggle('can-edit', later);
$('.squads').innerHTML = Object.entries(squads).map(([id, [when]]) =>
  `<a href="${href({ squad: id })}"${id === current ? ' aria-current="page"' : ''}><b>Squad ${id}</b><small>${when}</small></a>`).join('');
$('.squad-select select').innerHTML = Object.entries(squads).map(([id, [when]]) =>
  `<option value="${id}"${id === current ? ' selected' : ''}>Squad ${id}, ${when}</option>`).join('');
$('.squad-select select').onchange = (event) => { location.href = href({ squad: event.target.value }); };
// One squad leaves nothing to pick, so its day and time are plain text in the picker's place.
if (only) {
  $('.squads').outerHTML = `<p class="one-squad">${all[1][0]}</p>`;
  $('.squad-select').remove();
}
$('#count').textContent = count;
$('#lanes').textContent = `1 to ${pairs * 2}`;

const spot = (p, letter) => {
  const name = taken[`${p}${letter}`];
  return `<li class="spot${name ? '' : ' open'}"${name && later ? ' draggable="true"' : ''}><i>${letter}</i><span>${name ?? 'Open'}</span></li>`;
};
$('.board').innerHTML = Array.from({ length: pairs }, (_, p) => `<li class="pair">
  <section><h3>Lane ${p * 2 + 1}</h3><ul>${spot(p, 'A')}${spot(p, 'B')}</ul></section>
  <section><h3>Lane ${p * 2 + 2}</h3><ul>${spot(p, 'C')}${spot(p, 'D')}</ul></section></li>`).join('');

$('.find input').oninput = (event) => {
  const text = event.target.value.trim().toLowerCase();
  let hit;
  for (const row of document.querySelectorAll('.board .spot:not(.open)')) {
    const match = text !== '' && row.textContent.slice(1).toLowerCase().includes(text);
    row.classList.toggle('hit', match);
    hit ??= match ? row : undefined;
  }
  hit?.scrollIntoView({ block: 'center' });
};

$('.review').insertAdjacentHTML('beforeend', `<span>State:</span>
  <a href="${href({ later: '0' })}"${later ? '' : ' aria-current="true"'}>Read only, 1.6.0</a>
  <a href="${href({ later: '1' })}"${later ? ' aria-current="true"' : ''}>Editing, later</a>
  <span>Squads:</span>
  <a href="${href({ only: '0' })}"${only ? '' : ' aria-current="true"'}>Three</a>
  <a href="${href({ only: '1', squad: '1' })}"${only ? ' aria-current="true"' : ''}>One</a>`);
