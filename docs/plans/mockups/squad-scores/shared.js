// Throwaway review mockups. Names and scores are made up.
const state = { when: 'during', theme: 'light', width: 'desktop', squad: 1, view: 'lanes', lanesOpen: {} };
const squads = ['Sat 9 AM', 'Sat 1 PM', 'Sun 9 AM'];
const first = ['Alex','Jordan','Casey','Riley','Morgan','Taylor','Sam','Drew','Jamie','Avery','Quinn','Parker','Rowan','Reese','Hayden','Emerson','Skyler','Devon','Marlow','Sidney','Harper','Blake','Corey','Dana','Elliot','Finley','Kendall','Logan'];
const last = ['Abbott','Bellamy','Carver','Delgado','Ellison','Fontaine','Garrity','Holloway','Iverson','Jessup','Kowalski','Lapointe','Marchetti','Nadeau','Ouellette','Pelletier','Quimby','Rasmussen','Santangelo','Thibodeau','Underhill','Vasquez','Whitcomb','Yardley','Zielinski','Ames','Brisbois','Cote'];
const name = (i, s) => `${first[(i + s * 9) % 28]} ${last[(i * 5 + s * 3) % 28]}`;
function games(total, seed) {
  const g = []; let left = total;
  for (let n = 0; n < 4; n++) { const v = Math.max(140, Math.min(279, Math.round(total / 5) + ((seed * 37 + n * 53) % 71) - 35)); g.push(v); left -= v; }
  g.push(left); return g;
}
function squadRows(s) {
  const totals = [null, null, 1124, 1108, 1078, 1078, 1078, 1077, 1066, 1054, 1049, 1031, 1018, 1004, 996, 981, 973, 958, 944, 930, 921, 903, 884];
  const rows = totals.map((t, i) => ({ name: name(i, s), games: t ? games(t, i + s * 7) : null }));
  rows[0].games = [300, 268, 247, 221, 214]; rows[1].games = [236, 221, 214, 279, 231];
  rows[3].tag = 'SR'; rows[7].tag = 'W'; rows[12].tag = 'SS';
  if (s > 0) { rows[2].already = 'Advanced on ' + squads[0]; totals.length; }
  rows.push({ name: name(23, s), games: [211, 190, 204] , tag: 'SR'}, { name: name(24, s), games: [188, 172] }, { name: name(25, s), games: [] });
  return rows;
}
const sum = g => g.reduce((a, b) => a + b, 0);
function model(s) {
  const rows = squadRows(s), done = rows.filter(r => r.games.length === 5), dnf = rows.filter(r => r.games.length < 5);
  done.sort((a, b) => sum(b.games) - sum(a.games) || Math.max(...b.games) - Math.max(...a.games));
  const eligible = done.filter(r => !r.already), spots = 5, cut = sum(eligible[spots - 1].games);
  const advancing = eligible.filter(r => sum(r.games) >= cut).length;
  const lineAfter = done.reduce((at, r, i) => (!r.already && sum(r.games) >= cut ? i : at), 0);
  const high = [0, 1, 2, 3, 4].map(n => Math.max(...rows.map(r => r.games[n] || 0)));
  return { done, dnf, spots, cut, advancing, lineAfter, high, entries: rows.length + 5 };
}
const cls = (r, n, m) => {
  const v = r.games[n]; if (v === undefined) return '';
  const c = [v === 300 ? 'perfect' : v === m.high[n] ? 'high' : ''];
  if (n < 3 && r.games.length >= 3 && sum(r.games.slice(0, 3)) >= 800) c.push('block');
  return c.join(' ');
};
const diff = r => { if (!r.games.length) return ['', '']; const d = sum(r.games) - 200 * r.games.length; return [d >= 0 ? 'plus' : 'minus', d > 0 ? '+' + d : d < 0 ? '−' + -d : 'E']; };
const cuts = { SR: 'Senior', SS: 'Super Senior', W: 'Women' };
const tag = r => r.tag ? `<span class="tag tag--${r.tag}" title="${cuts[r.tag]}"><span aria-hidden="true">${r.tag}</span><span class="sr">${cuts[r.tag]}</span></span>` : '';
const nameCell = r => `${r.name}${tag(r)}${r.already ? `<span class="already">${r.already}</span>` : ''}`;
const cutText = m => `Cut ${m.cut}`;
function table(m) {
  const tr = (r, c = '') => { const [dc, d] = diff(r); return `<tr class="${c}"><td class="name">${nameCell(r)}</td><td class="${dc}">${d}</td>${[0,1,2,3,4].map(n => `<td class="${cls(r, n, m)}">${r.games[n] ?? ''}</td>`).join('')}<td class="total">${r.games.length ? sum(r.games) : ''}</td></tr>`; };
  return `<div class="scroll"><table><thead><tr><th class="l">Name</th><th>+/−</th>${[1,2,3,4,5].map(n => `<th>Game ${n}</th>`).join('')}<th>Total</th></tr></thead><tbody>
  ${m.done.map((r, i) => tr(r) + (i === m.lineAfter ? `<tr class="cut"><td colspan="8"><span>${cutText(m)}</span></td></tr>` : '')).join('')}
  <tr class="group"><td colspan="8">Did not finish</td></tr>${m.dnf.map(r => tr(r, 'dnf')).join('')}</tbody></table></div>`;
}
function list(m) {
  const li = r => { const [dc, d] = diff(r), has = r.games.length > 0;
    const head = `<span class="nm">${r.name}${tag(r)}${r.already ? `<span class="already">${r.already}</span>` : ''}</span><span class="${dc}">${d}</span>`;
    return has ? `<li><button class="top" aria-expanded="false">${head}</button><div class="games">${[0,1,2,3,4].map(n => `<div><small>G${n + 1}</small><span class="${cls(r, n, m)}">${r.games[n] ?? '–'}</span></div>`).join('')}<div><small>Total</small><span class="total">${sum(r.games)}</span></div></div></li>` : `<li><div class="top top--none">${head}</div></li>`; };
  return `<ul class="rows">${m.done.map((r, i) => li(r) + (i === m.lineAfter ? `<li class="cut"><span>${cutText(m)}</span></li>` : '')).join('')}<li class="group">Did not finish</li>${m.dnf.map(li).join('')}</ul>`;
}
const bowled = i => state.when === 'after' || (state.when === 'during' && i < 2);
function standings(i) {
  if (!bowled(i)) return `<p class="note">No scores yet for this squad.</p>`;
  const m = model(i), tied = m.advancing > m.spots ? ` <strong>${m.advancing} advance</strong> because of a tie at ${m.cut}.` : '';
  return `<p class="summary">${m.entries} entries, <strong>${m.spots} spots</strong>.${tied}</p>
  ${state.when === 'during' ? '<p class="note">Only squad cuts show here. At large and side cuts are not on the website yet, so a score below the line may still advance.</p>' : ''}
  <div class="key"><span><i class="h"></i>High Game</span></div>
  ${table(m)}${list(m)}`;
}
function picker(label) {
  return `<div class="picker" role="tablist" aria-label="Squad">${squads.map((s, i) => `<button role="tab" data-squad="${i}" aria-selected="${state.squad === i}">${s}${label ? `<small>${label(i)}</small>` : ''}</button>`).join('')}</div>`;
}
function pairs(i) {
  return `<div class="pairs">${[0,1,2,3].map(p => `<div class="pair"><b>${p * 2 + 1}–${p * 2 + 2}</b><div>${['A','B','C','D'].map((l, k) => `<span><em>${l}</em>${name(p * 4 + k, i)}</span>`).join('')}</div></div>`).join('')}</div>`;
}
const liveHead = `<span class="live">Live: lane changes show here as they happen.</span><br><input class="find" type="search" placeholder="Find a bowler" aria-label="Find a bowler">`;
function lanesAccordion(hideTitle) {
  return `<section class="section"><h2 class="${hideTitle ? 'sr' : ''}">Lane assignments</h2>${liveHead}${squads.map((s, i) => { const open = state.lanesOpen[i] ?? (state.when === 'before' && i === 0); return `<div class="acc"><button data-acc="${i}" aria-expanded="${open}">${open ? '▾' : '▸'} ${s}<small>32 bowlers</small></button>${open ? pairs(i) : ''}</div>`; }).join('')}</section>`;
}
const scoresSection = (hideTitle) => `<section class="section"><h2 class="${hideTitle ? 'sr' : ''}">Squad scores</h2>${picker()}${standings(state.squad)}</section>`;
function page() {
  if (state.when === 'before') return lanesAccordion();
  if (state.when === 'after') return scoresSection();
  const tab = (v, t) => `<button role="tab" data-view="${v}" aria-selected="${state.view === v}">${t}</button>`;
  const sw = `<div class="switch" role="tablist" aria-label="Show">${tab('lanes', 'Lane assignments')}${tab('scores', 'Squad scores')}</div>`;
  return sw + (state.view === 'scores' ? scoresSection(true) : lanesAccordion(true));
}
const group = (key, label, options) => `<span>${label}${options.map(([v, t]) => `<button data-set="${key}" data-value="${v}" aria-pressed="${state[key] === v}">${t}</button>`).join('')}</span>`;
function render() {
  document.documentElement.classList.toggle('dark', state.theme === 'dark');
  document.body.innerHTML = `<div class="controls"><strong>Tournament page</strong>
    ${group('when', 'Tournament', [['before','Before'],['during','During'],['after','After']])}
    ${group('width', 'Width', [['desktop','Desktop'],['phone','Phone']])}
    ${group('theme', 'Theme', [['light','Light'],['dark','Dark']])}</div>
    <div class="frame ${state.width === 'phone' ? 'phone' : ''}"><main class="wrap">
    <header class="hero"><h1>Sample Non-Champions</h1><p>January 9–10, 2027 at Sample Lanes</p></header>
    <div class="body"><div>${page()}</div>
    <aside class="rail"><div class="card">Added money<b>$1,500</b></div><div class="card">Entries<b>93</b></div><div class="card">Sponsors<b>Sample Pro Shop</b></div></aside></div></main></div>`;
}
document.addEventListener('click', e => {
  const b = e.target.closest('button'); if (!b) return;
  if (b.dataset.set) { state[b.dataset.set] = b.dataset.value; if (b.dataset.set === 'when') { state.squad = b.dataset.value === 'after' ? 2 : 1; state.lanesOpen = {}; } }
  else if (b.dataset.squad) state.squad = +b.dataset.squad;
  else if (b.dataset.view) state.view = b.dataset.view;
  else if (b.dataset.acc) { const i = +b.dataset.acc; state.lanesOpen[i] = b.getAttribute('aria-expanded') !== 'true'; }
  else { if (b.classList.contains('top')) b.setAttribute('aria-expanded', b.parentElement.classList.toggle('open')); return; }
  render();
});
const q = new URLSearchParams(location.search); for (const k of Object.keys(state)) if (q.has(k)) state[k] = k === 'squad' ? +q.get(k) : q.get(k);
render();
