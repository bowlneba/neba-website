// Scaffolding for the mockups: made-up bowlers and simple clicking. Not how the page is built.
const HOF = '../../../../src/Neba.Website.Server/wwwroot/images/neba-hof-480.jpg';
const FILES = '../../../../src/Neba.Website.Server/wwwroot/images/neba-singles.jpg';
const start = { squad: '1', view: 'read', show: 'normal', cuts: '1', theme: 'light', ...Object.fromEntries(new URLSearchParams(location.search)) };
const option = document.body.dataset.option;
const editing = start.view === 'edit';
const hrefTo = (changes, file = `option-${option}.html`) => `${file}?${new URLSearchParams({ ...start, ...changes })}`;
document.documentElement.classList.toggle('dark', start.theme === 'dark');

const SQUADS = {
  1: ['Saturday, 10:00 AM', [4, 3, 4, 5, 3, 4, 4, 3, 5, 0, 4, 3, 4, 4, 3, 4, 2, 2, 0, 0]],
  2: ['Saturday, 2:00 PM', [5, 5, 4, 5, 5, 4, 5, 5, 4, 5, 5, 4, 4, 5, 5, 4, 5, 4, 4, 3]],
  3: ['Sunday, 9:00 AM', [3, 3, 2, 3, 3, 2, 3, 2, 3, 3, 2, 2, 0, 0, 0, 0, 0, 0, 0, 0]],
};
const FIRST = ['Dana', 'Lee', 'Morgan', 'Chris', 'Pat', 'Alex', 'Jamie', 'Robin', 'Casey', 'Terry', 'Jordan', 'Sam', 'Riley', 'Drew', 'Kerry', 'Quinn', 'Jesse'];
const LAST = ['Abbott', 'Burke', 'Costa', 'Dunn', 'Ellis', 'Foley', 'Grant', 'Hale', 'Irving', 'Joyce', 'Keane', 'Lowell', 'Marsh', 'Nolan', 'Owens', 'Pereira', 'Quigley', 'Rossi', 'Van Der Meulen-Kowalczyk'];
const FILL = ['A', 'C', 'B', 'D', 'E', 'F'];          // the order places fill in
const noCenter = start.show === 'nocenter';
const MAX = noCenter ? null : 5;

// The side cuts, in order, with the colors stored in the side_cuts table
const CUTS = [['Women', '#F9A6D8', (n) => n % 6 === 1], ['Super Senior', '#9298FB', (n) => n % 11 === 3], ['Senior', '#FBF592', (n) => n % 5 === 2]];
const withCuts = start.cuts === '1';

// The bowlers
let id = 0;
const bowlers = [];
const add = (first, letter) => {
  const n = id++ + Number(start.squad) * 31;
  bowlers.push({ id, name: `${FIRST[n % FIRST.length]} ${LAST[n % LAST.length]}`, first, letter, reserved: n % 9 === 4, membership: n % 13 === 5, hof: n % 11 === 2 || n % 29 === 6, cut: withCuts ? CUTS.find(([, , fits]) => fits(n)) : undefined });
};
const counts = start.show === 'empty' ? Array(20).fill(0) : [...SQUADS[start.squad][1]];
if (start.show === 'odd') counts[2] = 6;
counts.forEach((many, pair) => FILL.slice(0, many).forEach((letter) => add(pair * 2 + 1, letter)));
let pairs = counts.map((_, pair) => pair * 2 + 1);
if (start.show === 'odd') { pairs.push(47); add(47, 'A'); add(null, null); add(null, null); }
if (noCenter) pairs = pairs.filter((first) => bowlers.some((b) => b.first === first));
let news = [];
if (start.show === 'moved') {
  const mover = bowlers.find((b) => b.first === 1);
  mover.first = 11; mover.letter = 'E'; news = [mover.id];
}
let words = '';
let moving = null;

const $ = (selector) => document.querySelector(selector);
const lower = (text) => text.toLowerCase();
const isHit = (b) => words !== '' && words.split(/\s+/).every((word) => lower(b.name).includes(word));
const spotOf = (b) => b.first ? `${b.first}-${b.first + 1} ${b.letter}` : 'no lane yet';
const on = (first) => bowlers.filter((b) => b.first === first).sort((a, b) => a.letter < b.letter ? -1 : 1);

const row = (b) => `<li class="la-row${isHit(b) ? ' la-hit' : ''}${news.includes(b.id) ? ' la-new' : ''}${moving === b.id ? ' la-held-now' : ''}${b.cut ? ' la-in-cut' : ''}"${b.cut ? ` style="--cut: ${b.cut[1]}" title="${b.cut[0]}"` : ''} data-id="${b.id}"${editing ? ' draggable="true"' : ''}>
  <b>${b.letter ?? ''}</b><span class="la-name"><span>${b.name}${b.hof ? `&nbsp;<img class="la-hof" src="${HOF}" alt="Hall of Fame" title="Hall of Fame">` : ''}${b.cut ? `<span class="la-sr">, ${b.cut[0]}</span>` : ''}</span>${news.includes(b.id) ? ' <span class="la-tag la-moved">Moved</span>' : ''}${b.reserved ? ' <span class="la-tag held">Reserved</span>' : ''}${b.membership ? ' <span class="la-tag">Membership</span>' : ''}</span>
  ${editing ? `<button class="la-btn la-move" type="button" data-move="${b.id}" aria-label="${b.first ? 'Move' : 'Assign'} ${b.name}">${b.first ? 'Move' : 'Assign'}</button>` : ''}</li>`;

const pairBox = (first) => {
  const here = on(first);
  const over = MAX !== null && here.length > MAX;
  const places = Math.max(MAX ?? 0, here.length);
  const pins = Array.from({ length: places }, (_, n) => `<i class="${!here[n] ? '' : MAX !== null && n >= MAX ? 'extra' : here[n].reserved ? 'held' : 'paid'}"></i>`).join('');
  const text = MAX === null ? `${here.length} ${here.length === 1 ? 'bowler' : 'bowlers'}` : `${here.length} of ${MAX}${over ? ', over the limit' : ''}`;
  return `<li class="la-pair${over ? ' la-over' : ''}${here.length < (MAX ?? 5) && !here.some((b) => b.id === moving) ? ' la-room' : ''}" data-pair="${first}" tabindex="-1" aria-label="Lanes ${first}-${first + 1}">
    <div class="la-top"><h2 class="la-lanes">${first}-${first + 1}</h2>${option === '1'
      ? `<span class="la-pins" aria-hidden="true">${pins}</span><span class="la-count">${text}</span>`
      : `<div class="la-fill"><span class="la-pins" aria-hidden="true">${pins}</span><span class="la-count">${text}</span></div>`}</div>
    <div class="la-body"><ul class="la-list">${here.map(row).join('') || '<li class="la-none">Empty</li>'}</ul>
    ${editing ? `<button class="la-btn la-put" type="button" data-put="${first}">Put on ${first}-${first + 1}</button>` : ''}</div></li>`;
};

const statusText = () => ({
  moved: '<span class="la-live la-news" role="status">Updated: lanes 1-2 and 11-12</span>',
  down: '<span class="la-live la-down" role="status">Reconnecting… Last updated 9:42 AM.</span>',
  ended: '<span>This tournament has ended.</span>',
}[start.show] ?? '<span class="la-live" role="status">Live: changes show here as they happen.</span>');

function draw() {
  const paid = bowlers.filter((b) => !b.reserved);
  const used = pairs.filter((first) => on(first).length > 0).length;
  const facts = [['Paid', paid.length], ['Reserved', bowlers.length - paid.length], ['Re-entries', start.squad === '1' ? 0 : Math.round(paid.length / 6)],
    ['Memberships', bowlers.filter((b) => b.membership).length], ['Pairs in use', noCenter ? used : `${used} of ${pairs.length}`]];
  const groups = [['Hall of Fame', paid.filter((b) => b.hof).length, 'la-cut']];
  const cuts = CUTS.map((cut) => [`<i class="la-swatch" style="--cut: ${cut[1]}"></i>${cut[0]}`, paid.filter((b) => b.cut === cut).length, 'la-cut']);
  $('.la-counts').innerHTML = [...facts, ...(withCuts ? cuts : []), ...groups].map(([name, value, kind]) => `<div class="${kind ?? ''}"><dt>${name}</dt><dd>${value}</dd></div>`).join('');

  const waiting = bowlers.filter((b) => !b.first);
  const side = editing || waiting.length > 0;
  $('.la-layout').className = `la-layout${side ? ' la-with-side' : ''}${editing ? ' la-editing' : ''}${moving ? ' la-choosing' : ''}`;
  $('.la-layout').innerHTML = `${side ? `<section class="la-side"><h2>No lane yet</h2><p>${waiting.length === 0 ? 'Everyone has a lane.' : editing ? 'Drag a bowler to a pair, or choose Assign.' : 'Lanes are assigned in the management software.'}</p><ul class="la-list">${waiting.map(row).join('')}</ul></section>` : ''}
    <ul class="la-board" aria-label="Lane pairs">${pairs.map(pairBox).join('')}</ul>`;

  const person = bowlers.find((b) => b.id === moving);
  $('.la-banner').innerHTML = person ? `<div class="la-moving" role="status">Choose a pair for ${person.name}. <button class="la-btn" type="button" data-cancel>Cancel</button></div>` : '';

  const hits = bowlers.filter(isHit);
  $('.la-found').innerHTML = words === '' ? '' : hits.length === 0 ? `No bowlers match “${$('#find').value.trim()}”.`
    : `${hits.length === 1 ? '' : `${hits.length} bowlers match.`} ${hits.slice(0, 8).map((b) => `<button class="la-btn" type="button" data-jump="${b.first ?? ''}">${b.name}, ${spotOf(b)}</button>`).join('')}${hits.length > 8 ? ` and ${hits.length - 8} more, marked below` : ''}`;
}

function put(who, first) {
  const taken = on(first).map((b) => b.letter);
  const letter = FILL.find((l) => !taken.includes(l));
  const b = bowlers.find((x) => x.id === who);
  if (!letter || !b || b.first === first || on(first).length >= (MAX ?? 5)) return;
  Object.assign(b, { first, letter });
  news = [who]; moving = null; draw();
  $(`[data-pair="${first}"]`).focus({ preventScroll: true });
}

// The frame
const item = (icon, name, current) => `<a href="#"${current ? ' aria-current="page"' : ''}><span class="icon" aria-hidden="true">${icon}</span>${name}</a>`;
const choice = (title, key, options) => `<span>${title}:</span>${options.map(([value, name]) => `<a href="${hrefTo({ [key]: value })}"${start[key] === value ? ' aria-current="true"' : ''}>${name}</a>`).join('')}`;
document.body.dataset.look = 'b';
document.body.className = 'look-b';
document.body.insertAdjacentHTML('afterbegin', `
<div class="portal">
  <header class="bar">
    <button class="menu-open" aria-label="Open menu"><span class="icon">menu</span></button>
    <div class="band"><img src="${FILES}" alt=""><strong>Winter Singles</strong><span>January 16 to 17, 2027, at Riverside Lanes</span></div>
    <span class="where">Winter Singles</span>
    <a class="back" href="#" aria-label="Back to tournament"><span class="icon" aria-hidden="true">arrow_back</span>Back to tournament</a>
    <span class="me icon" aria-hidden="true">person</span>
  </header>
  <div class="shade"></div>
  <div class="side"><button class="menu-close" aria-label="Close menu"><span class="icon">close</span></button>
    <nav class="side-in" aria-label="Tournament Portal">${item('home', 'Overview')}<h2>Setup</h2>${item('water_drop', 'Lane Pattern')}
      <h2>Competition</h2>${item('view_column', 'Lane Assignments', true)}</nav></div>
  <main class="main">
    <div class="head"><h1>Lane Assignments</h1>${editing ? '<button class="btn go" type="button">Check in a bowler</button>' : ''}</div>
    <nav class="squads" aria-label="Squads">${Object.entries(SQUADS).map(([n, [when]]) => `<a href="${hrefTo({ squad: n })}"${n === start.squad ? ' aria-current="page"' : ''}><b>Squad ${n}</b><small>${when}</small></a>`).join('')}</nav>
    <label class="squad-select">Squad<select>${Object.entries(SQUADS).map(([n, [when]]) => `<option value="${n}"${n === start.squad ? ' selected' : ''}>Squad ${n}, ${when}</option>`).join('')}</select></label>
    <div class="la-status">${statusText()}${editing ? '' : '<span>Lanes are assigned in the management software and show here.</span>'}</div>
    <dl class="la-counts"></dl>
    <div class="la-tools"><label class="la-find">Find a bowler<input id="find" type="search" autocomplete="off"></label><div class="la-found" role="status"></div></div>
    ${start.show === 'empty' ? '<p class="la-status">Nobody is registered for this squad yet.</p>' : ''}
    <div class="la-banner"></div>
    <div class="la-layout"></div>
  </main>
  <footer class="foot">v1.6.0</footer>
</div>
<div class="review">
  <span>Layout:</span>${['1', '2'].map((n) => `<a href="${hrefTo({}, `option-${n}.html`)}"${n === option ? ' aria-current="true"' : ''}>${n === '1' ? '1 Boxes' : '2 Rows'}</a>`).join('')}
  ${choice('View', 'view', [['read', 'Read only, v1.6.0'], ['edit', 'Editing, later']])}
  ${choice('Show', 'show', [['normal', 'Normal'], ['moved', 'A bowler just moved'], ['odd', 'Unusual cases'], ['nocenter', 'No center set'], ['empty', 'Nobody yet'], ['down', 'Reconnecting'], ['ended', 'Ended']])}
  ${choice('Side cuts (#377)', 'cuts', [['0', 'Off'], ['1', 'On']])}
  ${choice('Theme', 'theme', [['light', 'Light'], ['dark', 'Dark']])}
</div>`);
draw();

const root = $('.portal');
$('.menu-open').onclick = () => root.classList.add('open');
for (const part of document.querySelectorAll('.menu-close, .shade')) part.onclick = () => root.classList.remove('open');
$('.squad-select select').onchange = (event) => { location.href = hrefTo({ squad: event.target.value }); };
$('#find').oninput = (event) => { words = lower(event.target.value.trim()); draw(); };
root.addEventListener('click', (event) => {
  const { move, put: target, jump, cancel } = event.target.dataset;
  if (move) { moving = moving === Number(move) ? null : Number(move); draw(); $('[data-cancel]')?.focus({ preventScroll: true }); }
  if (target) put(moving, Number(target));
  if (cancel !== undefined) { moving = null; draw(); }
  if (jump) { const box = $(`[data-pair="${jump}"]`); box.scrollIntoView({ block: 'center' }); box.focus({ preventScroll: true }); }
  if (jump === '') $('.la-side')?.scrollIntoView({ block: 'center' });
});
let dragged = null;
const over = (event) => event.target.closest?.('.la-pair.la-room');
root.addEventListener('dragstart', (event) => { dragged = Number(event.target.closest?.('[data-id]')?.dataset.id) || null; });
root.addEventListener('dragover', (event) => {
  document.querySelectorAll('.la-target').forEach((box) => box.classList.remove('la-target'));
  const box = over(event);
  if (dragged && box) { event.preventDefault(); box.classList.add('la-target'); }
});
root.addEventListener('drop', (event) => { const box = over(event); if (box) { event.preventDefault(); put(dragged, Number(box.dataset.pair)); } });
root.addEventListener('dragend', () => { dragged = null; document.querySelectorAll('.la-target').forEach((box) => box.classList.remove('la-target')); });
