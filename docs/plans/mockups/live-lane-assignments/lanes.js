// Made-up bowlers and simulated events, for clicking through the design. Not a guide to the real code.
const FIRST = ['Antonio', 'Mark', 'Ronald', 'Priya', 'Sam', 'Riley', 'Marcus', 'Elena', 'Tom', 'Grace', 'Luis', 'Hannah', 'Derek', 'Naomi', 'Paul', 'Yuki'];
const LAST = ['Santos', 'Paradis', 'Wisner', 'Nair', 'Nolan', 'Owens', 'Bell', 'Rossi', 'Keane', 'Liu', 'Ortega', 'Fischer', 'Hale'];
const state = { conn: 'live', ended: 'false', format: 'singles', theme: 'light', list: 'lanes', started: 'false', term: '', updated: '' };
const root = document.querySelector('.lanes');
let squads, fresh = new Set(), timer;

function bowlers(start, pairs, letters, seed, fixed = {}) {
  const list = [];
  for (let p = 0; p < pairs; p++) for (const letter of letters) {
    const n = list.length + seed, pair = start + p * 2;
    list.push({ id: `${seed}-${n}`, pair, letter, name: fixed[`${pair}${letter}`] ?? `${FIRST[(n * 7) % 16]} ${LAST[(n * 5) % 13]}` });
  }
  return list;
}
function load() {
  const baker = state.format === 'baker';
  const letters = baker ? ['A', 'B', 'C', 'D', 'E', 'AA', 'BB', 'CC', 'DD', 'EE'] : ['A', 'B', 'C', 'D'];
  const size = baker ? 6 : 14;
  // In the order the page shows them: current or next, then later, then earlier.
  squads = [
    { id: 's2', time: 'Saturday, January 9, 1:00 PM', when: 'Up next', open: true, list: bowlers(1, size, letters, 3, { '5B': 'Jane Doe', '9A': 'Bartholomew Featherstonehaugh-Montgomery', '17C': 'John Smith' }).filter(b => !(b.pair === 9 && b.letter === 'D')) },
    { id: 's3', time: 'Sunday, January 10, 9:00 AM', when: 'Later', open: false, list: bowlers(1, 4, letters, 300, { '3A': 'Chris Smith' }) },
    { id: 's4', time: 'Sunday, January 10, 1:00 PM', when: 'Later', open: false, list: [] },
    { id: 's1', time: 'Saturday, January 9, 9:00 AM', when: 'Earlier', open: false, list: bowlers(1, size - 2, letters, 600, { '7A': 'Jane Doe' }) },
  ];
}
const esc = s => s.replace(/[&<>"]/g, c => `&#${c.charCodeAt(0)};`);
const words = () => state.term.toLowerCase().split(/\s+/).filter(Boolean);
const matches = b => words().every(w => b.name.toLowerCase().includes(w));
const count = (n, word) => `${n} ${word}${n === 1 ? '' : 's'}`;

root.innerHTML = `
  <div class="live-part">
    <div class="head">
      <div>
        <div class="title"><h2 id="lanes-title">Lane assignments</h2><button class="help" type="button" aria-label="Help"><svg width="20" height="20" viewBox="0 0 20 20" fill="none" stroke="currentColor" stroke-width="1.6" aria-hidden="true"><circle cx="10" cy="10" r="9"/><path d="M7.3 7.6a2.7 2.7 0 0 1 5.4 0c0 2-2.7 2-2.7 4.2" stroke-linecap="round"/><circle cx="10" cy="14.5" r="1" fill="currentColor" stroke="none"/></svg></button></div>
        <p class="live" role="status"><i aria-hidden="true"></i><span></span></p>
      </div>
      <div class="find"><label for="find">Find a bowler</label><input id="find" class="neba-input" type="search" autocomplete="off" placeholder="Search by name"></div>
      <div class="found"><span role="status"></span></div>
    </div>
    <div class="squads"></div>
  </div>
  <div class="empty" hidden><h2>Lane assignments</h2><p class="live" data-state="reconnecting"><i aria-hidden="true"></i><span>Reconnecting…</span></p><p class="note"></p></div>`;
const $ = s => root.querySelector(s);

function rows(squad, searching) {
  const shown = searching ? squad.list.filter(matches) : squad.list;
  const pairs = [...new Set(shown.map(b => b.pair))].sort((a, b) => a - b);
  return pairs.map(p => `<li class="pair"><h4><span class="sr">Lanes </span>${p}-${p + 1}</h4><ul>${
    shown.filter(b => b.pair === p).sort((a, b) => a.letter.length - b.letter.length || a.letter.localeCompare(b.letter)).map(b =>
      `<li class="row${fresh.has(b.id) ? ' is-new' : ''}"><span class="letter">${b.letter}</span><span class="name">${esc(b.name)}</span></li>`).join('')}</ul></li>`).join('');
}
function draw() {
  const searching = words().length > 0;
  const total = searching ? squads.flatMap(s => s.list).filter(matches).length : 0;
  document.documentElement.classList.toggle('dark', state.theme === 'dark');
  document.querySelectorAll('[data-set]').forEach(b => b.setAttribute('aria-pressed', b.dataset.set === `${b.dataset.set.split(':')[0]}:${state[b.dataset.set.split(':')[0]]}`));
  // Once the tournament has ended the whole section goes away.
  root.hidden = state.ended === 'true';
  $('.live-part').hidden = state.list !== 'lanes';
  $('.empty').hidden = state.list === 'lanes';
  $('.empty .live').hidden = state.list !== 'failed';
  $('.note').textContent = { none: 'No lanes are assigned yet. This list fills in by itself as they are.', loading: 'Loading lane assignments…', failed: 'The lane assignments could not be loaded.' }[state.list] ?? '';
  // "Updated" names only lanes the visitor can see.
  const seen = !searching || squads.some(s => s.list.some(b => fresh.has(b.id) && matches(b)));
  const updated = seen ? state.updated : '';
  const live = $('.live');
  live.dataset.state = state.conn;
  live.toggleAttribute('data-new', state.conn === 'live' && !!updated);
  const text = { live: updated || 'Live: lane changes show here as they happen.', reconnecting: 'Reconnecting… Last updated 12:42 PM.', off: 'Live updates are off. Reload the page to see changes. Last updated 12:42 PM.' }[state.conn];
  if (live.lastChild.textContent !== text) live.lastChild.textContent = text;
  $('.found').hidden = !searching;
  $('.found span').textContent = !searching ? '' : total ? `${count(total, 'bowler')} ${total === 1 ? 'matches' : 'match'}` : `No bowlers match “${state.term.trim()}”.`;
  $('.squads').innerHTML = squads.map(s => {
    const hits = searching ? s.list.filter(matches).length : 0;
    if (searching && !hits) return '';
    const open = searching ? hits > 0 && !s.shut : s.open;
    const note = searching ? (hits === 1 ? '1 match' : `${hits} matches`) : (s.id === 's2' && state.started === 'true' ? 'Bowling now' : s.when);
    return `<section class="squad"><h3><button class="squad__toggle" type="button" aria-expanded="${open}" data-squad="${s.id}"><svg width="12" height="12" viewBox="0 0 12 12" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true"><path d="M4 1l5 5-5 5"/></svg><span class="squad__time">${s.time}</span><span class="squad__note">${note}</span></button></h3>${
      !open ? '' : s.list.length ? `<div class="squad__body"><ul class="pairs">${rows(s, searching)}</ul></div>` : '<p class="none">No lanes assigned yet.</p>'}</section>`;
  }).join('');
}
function change(who, to) {
  const b = squads[0].list.find(who);
  const from = b.pair;
  const letter = ['A', 'B', 'C', 'D', 'E', 'F'].find(l => !squads[0].list.some(x => x.pair === to && x.letter === l));
  Object.assign(b, { pair: to, letter });
  // A change the filter hides says nothing.
  if (words().length && !matches(b)) return draw();
  fresh = new Set([b.id]);
  state.updated = `Updated: lanes ${[from, to].sort((x, y) => x - y).map(p => `${p}-${p + 1}`).join(' and ')}`;
  clearTimeout(timer);
  timer = setTimeout(() => { fresh = new Set(); state.updated = ''; draw(); }, 6000);
  draw();
}
$('#find').addEventListener('input', e => { state.term = e.target.value; squads.forEach(s => { s.shut = false; }); draw(); });
root.addEventListener('click', e => {
  const toggle = e.target.closest('[data-squad]');
  if (toggle) {
    const s = squads.find(x => x.id === toggle.dataset.squad);
    if (words().length) s.shut = !s.shut; else s.open = !s.open;
    draw();
    $(`[data-squad=${s.id}]`).focus();
  }
});
document.querySelector('.mock').addEventListener('click', e => {
  const b = e.target.closest('button');
  if (!b) return;
  if (b.dataset.do === 'move') { const j = squads[0].list.find(x => x.name === 'Jane Doe'); change(x => x === j, j.pair === 5 ? 9 : 5); }
  if (b.dataset.do === 'other') { const j = squads[0].list.find(x => x.id === squads[0].list[1].id); change(x => x === j, j.pair === 1 ? 3 : 1); }
  if (b.dataset.set) { const [k, v] = b.dataset.set.split(':'); state[k] = v; if (k === 'format') load(); draw(); }
});
if (matchMedia('(max-width:767px)').matches) document.querySelector('.mock').open = false;
load(); draw();
