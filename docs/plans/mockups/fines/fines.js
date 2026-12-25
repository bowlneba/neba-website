// Scaffolding for the mockups: sample data, the portal frame, and dialogs that change the sample. Not how the pages are built.
const page = document.body.dataset.page;
const params = new URLSearchParams(location.search);
const inTournament = page[0] === 't';
const status = params.get('status') ?? 'running';
const viewOnly = params.get('see') === 'view';
const W = '../../../../src/Neba.Website.Server/wwwroot/images/';
const esc = (s) => String(s ?? '').replace(/[&<>"]/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' })[c]);
const usd = (n) => n.toLocaleString('en-US', { style: 'currency', currency: 'USD' });
const icon = (n) => `<span class="material-symbols-outlined" aria-hidden="true">${n}</span>`;
const many = (n, one) => `${n} ${one}${n === 1 ? '' : 's'}`;
const day = (iso, year = true) => new Date(iso + 'T12:00').toLocaleDateString('en-US', { month: 'long', day: 'numeric', ...(year && { year: 'numeric' }) });

const HERE = 'Winter Singles';
const squads = [['1', 'Saturday, 10:00 AM', '2027-01-16'], ['2', 'Saturday, 1:30 PM', '2027-01-16'], ['3', 'Sunday, 9:00 AM', '2027-01-17'], ['4', 'Sunday, 12:30 PM', '2027-01-17']];
const squadText = (n) => (n === 'Finals' ? 'Finals' : `Squad ${n}, ${squads[n - 1][1]}`);
const templates = [
  { name: 'Conduct', about: 'Unsportsmanlike conduct.', amount: 25, given: true },
  { name: 'Improper shirt', about: 'A shirt with no name, a name tag that is not horizontal and securely attached to the back, or a white shirt on a bowler who is not a NEBA champion.', amount: 10, given: true },
  { name: 'Incomplete scoresheet', about: 'A scoresheet turned in with something missing.', amount: 10, given: true },
  { name: 'No-call no-show', about: 'Did not show up and did not call.', amount: 10, given: false },
];
const registered = ['Abbott, Dana', 'Castellano, Rick', 'Lindqvist, Sam', 'Moreau, Eli', 'Okafor, Lena', 'Pell, Marcus', 'Tran, Joy', 'Vance, Ruth', 'Whitlock, Amy'];
const everyone = [...registered, 'Abernathy, Cole', 'Pellerin, Sue', 'Tranter, Bill', 'Whitman, Gus'].sort();
let id = 0;
const fine = (who, name, amount, where, squad, note, more = {}) => ({ id: ++id, who, name, amount, where, squad, note, state: 'Unpaid', ...more });

let fines = [
  fine('Abbott, Dana', 'Incomplete scoresheet', 10, HERE, '1'),
  fine('Okafor, Lena', 'Conduct', 50, HERE, '2', 'Warned once before the fine.'),
  fine('Pell, Marcus', 'Improper shirt', 10, HERE, '1', 'No name on the back.'),
  fine('Pell, Marcus', 'No-call no-show', 10, 'Fall Classic', null, null, { start: '2026-10-10' }),
  fine('Lindqvist, Sam', 'No-call no-show', 10, 'Fall Classic', null, null, { start: '2026-10-10', state: 'Paid', paidOn: '2027-01-16', paidAt: HERE, paidSquad: '2' }),
  fine('Moreau, Eli', 'Incomplete scoresheet', 10, HERE, '1', null, { state: 'Waived', reason: 'The scorekeeper left it out, not the bowler.' }),
  fine('Vance, Ruth', 'Improper shirt', 10, HERE, '1', null, { state: 'Paid', paidOn: '2027-01-16', paidAt: HERE, paidSquad: '1' }),
];
if (inTournament && status === 'early') fines = fines.filter((f) => f.where !== HERE).slice(0, 1);
if (inTournament && status === 'cancelled') fines = fines.filter((f) => f.state === 'Unpaid');
if (inTournament && status === 'none') fines = [];

const whyNoGive = { early: 'Fines can be given from January 16, the first day.', cancelled: 'This tournament was cancelled.' }[status];
const whyNoPay = {
  early: 'Fines can be paid here from January 16, the first day.',
  complete: 'This tournament is complete, so payments here are closed. Mark later payments in the <a href="management-fines.html">Management Portal</a>.',
  cancelled: 'This tournament was cancelled, so no fines can be paid here.',
}[status];
const whyNoUndo = status === 'complete' ? 'This tournament is complete, so its payments can’t be undone.' : null;

/* ---- Frame ---- */
const link = (href, ic, name, on) => `<a class="side-link ${on ? 'active' : ''}" href="${href}"${on ? ' aria-current="page"' : ''}>${icon(ic)}${name}</a>`;
const help = `<button type="button" class="neba-help-btn" aria-label="Help"><svg width="20" height="20" viewBox="0 0 20 20" fill="none" aria-hidden="true"><circle cx="10" cy="10" r="9" stroke="currentColor" stroke-width="1.6"/><path d="M7.3 7.6C7.3 6.1 8.5 5 10 5C11.5 5 12.7 6.1 12.7 7.6C12.7 8.9 11.9 9.5 11.1 10.1C10.4 10.6 10 11 10 11.8" stroke="currentColor" stroke-width="1.6" stroke-linecap="round"/><circle cx="10" cy="14.5" r="1" fill="currentColor"/></svg></button>`;
const head = (title, about, actions) => `<div class="page-head"><div><h1>${title}</h1>${about ? `<p>${about}</p>` : ''}</div><div class="page-head-actions">${actions}${help}</div></div>`;
const sidebar = inTournament
  ? `${link('#', 'home', 'Overview')}<h2 class="side-group">Setup</h2>${link('#', 'water_drop', 'Lane Pattern')}<h2 class="side-group">Competition</h2>${link('#', 'view_column', 'Lane Assignments')}${link('#', 'emoji_events', 'Finals')}<h2 class="side-group">Money</h2>${link(`tournament-fines-${page[1]}.html`, 'receipt_long', 'Fines', true)}<h2 class="side-group">Wrap-up</h2>${link('#', 'description', 'Reports')}`
  : `<div class="side-brand"><img src="${W}neba-logo.png" alt="">Management</div>${link('#', 'home', 'Home')}<h2 class="side-group">Bowlers</h2>${link('#', 'home_pin', 'Addresses')}${link('#', 'badge', 'Membership')}${link('management-fines.html', 'receipt_long', 'Fines', true)}<hr class="side-divider">${link('#', 'domain', 'Bowling Centers')}<h2 class="side-group">Seasons</h2>${link('#', 'water_drop', 'Oil Patterns')}<h2 class="side-group">Tax Reporting</h2>${link('#', 'payments', 'Earnings')}${link('#', 'payments', 'Pay')}${link('#', 'description', '1099 Filing')}<h2 class="side-group">System</h2>${link('#', 'group', 'Users')}`;
const review = [['tournament-fines-1.html', 'Tournament 1'], ['tournament-fines-2.html', 'Tournament 2'], ['management-fines.html', 'Management'], ['fine-list.html', 'List of fines']]
  .map(([f, n]) => `<a href="${f}"${location.pathname.endsWith(f) ? ' aria-current="true"' : ''}>${n}</a>`).join('');
const choose = (key, now, options) => `<select data-param="${key}" aria-label="${key}">${options.map(([v, t]) => `<option value="${v}"${v === now ? ' selected' : ''}>${t}</option>`).join('')}</select>`;

document.body.innerHTML = `<div class="portal ${inTournament ? 'portal--band' : ''}">
  <header class="portal-bar"><button type="button" class="portal-menu-button" aria-label="Open menu">${icon('menu')}</button>
    ${inTournament ? `<div class="tournament"><img src="${W}neba-singles.jpg" alt=""><div class="tournament-text"><strong>${HERE}</strong><span>January 16 to 17, 2027, at Riverside Lanes</span></div></div>` : '<span class="portal-name">Management</span>'}
    <a class="portal-back" href="#">${icon('arrow_back')}<span class="portal-back-text">${inTournament ? 'Back to tournament' : 'Back to BowlNEBA'}</span></a><span class="portal-account">${icon('person')}</span></header>
  <div class="portal-backdrop"></div>
  <div class="portal-side"><nav class="side" aria-label="Portal">${sidebar}</nav><button type="button" class="portal-menu-close" aria-label="Close menu">${icon('close')}</button></div>
  <main class="portal-main"></main><footer class="portal-foot">v1.6.0</footer></div>
<div id="dialogs"></div>
<div class="review"><span>Mockup:</span>${review}
  ${inTournament ? choose('status', status, [['running', 'Under way, Saturday'], ['complete', 'Complete'], ['early', 'Not started'], ['cancelled', 'Cancelled'], ['none', 'No fines']]) : ''}
  ${choose('see', viewOnly ? 'view' : 'all', [['all', 'Every permission'], ['view', 'Can only view']])}
  <select id="outcome" aria-label="What the next save does"><option value="ok">Next save works</option><option value="refused">Next save is refused</option><option value="stale">Someone else changed it</option><option value="silent">No answer</option></select></div>`;
const main = document.querySelector('main');
const frame = document.querySelector('.portal');
document.querySelector('.portal-menu-button').onclick = () => frame.setAttribute('data-menu-open', '');
for (const el of document.querySelectorAll('.portal-menu-close, .portal-backdrop')) el.onclick = () => frame.removeAttribute('data-menu-open');
for (const el of document.querySelectorAll('[data-param]')) el.onchange = () => { params.set(el.dataset.param, el.value); location.search = params; };

/* ---- Tournament page ---- */
let last; let open = 'Pell, Marcus';
const button = (act, f, text, cls, off) => `<button type="button" class="${cls} ${off ? 'off' : ''}" data-act="${act}" data-id="${f.id}"${off ? ' aria-disabled="true" aria-describedby="why-${act}"' : ''}>${text}<span class="sr-only"> ${esc(f.who)}, ${esc(f.name)}</span></button>`;
const given = (f) => (f.where === HERE ? (f.squad ? `Given on ${squadText(f.squad)}` : 'Given here') : `<span class="elsewhere">Given at ${f.where}, ${day(f.start)}</span>`);
const about = (f) => `<div class="fine-what"><b>${esc(f.name)}</b><span>${given(f)}</span>${f.note ? `<span>${esc(f.note)}</span>` : ''}${f.state === 'Paid' ? `<span>Paid ${day(f.paidOn)}, ${f.paidSquad === 'Finals' ? 'Finals' : `Squad ${f.paidSquad}`}</span>` : ''}${f.state === 'Waived' ? `<span>Waived. ${esc(f.reason)}</span>` : ''}</div>`;
const acts = (f, small) => {
  if (viewOnly) return '';
  if (f.state === 'Paid') return button('undo', f, 'Undo payment', small ? 'link-btn' : 'neba-btn neba-btn-sm neba-btn-secondary', whyNoUndo);
  if (f.state === 'Waived') return '';
  return button('pay', f, 'Mark paid', 'neba-btn neba-btn-sm neba-btn-primary', whyNoPay)
    + (f.where === HERE ? button('change', f, 'Change', 'link-btn') + button('waive', f, 'Waive', 'link-btn') + button('delete', f, 'Delete', 'link-btn bad') : '');
};
const row = (f) => `<li class="fine-row ${f.id === last ? 'just' : ''}"><div class="fine-who">${esc(f.who)}</div>${about(f)}<div class="fine-amount">${usd(f.amount)}</div><div class="fine-acts">${acts(f, true)}</div></li>`;
const total = (list) => usd(list.reduce((sum, f) => sum + f.amount, 0));
const byName = (a, b) => a.who.localeCompare(b.who) || a.id - b.id;

function drawTournament() {
  const unpaid = fines.filter((f) => f.state === 'Unpaid').sort(byName);
  const settled = fines.filter((f) => f.state !== 'Unpaid').sort(byName);
  const paidHere = settled.filter((f) => f.state === 'Paid');
  const give = viewOnly ? '' : `<span class="blockable">${whyNoGive ? `<span id="why-give" class="blockable-reason">${whyNoGive}</span>` : ''}<button type="button" class="neba-btn neba-btn-primary ${whyNoGive ? 'off' : ''}" data-act="give"${whyNoGive ? ' aria-disabled="true" aria-describedby="why-give"' : ''}>Give a fine</button></span>`;
  const why = whyNoPay && !viewOnly && fines.length ? `<p class="fines-blocked" id="why-pay">${whyNoPay}</p>` : '';
  const nobody = '<p class="mgmt-sheet fines-empty">Nobody registered here owes a fine.</p>';
  main.innerHTML = head('Fines', '', give)
    + `<section class="fines-block"><div class="fines-head"><h2>Unpaid</h2>${unpaid.length ? `<span class="sum">${many(unpaid.length, 'fine')}, ${total(unpaid)}. Includes fines from other tournaments owed by bowlers registered here.</span>` : ''}</div>${why}${unpaid.length ? (page === 't1' ? `<ul class="mgmt-sheet">${unpaid.map(row).join('')}</ul>` : desk(unpaid)) : nobody}</section>`
    + (settled.length ? `<section class="fines-block"><div class="fines-head"><h2>Paid or waived</h2><span class="sum">${total(paidHere)} paid here</span></div>${whyNoUndo && !viewOnly && paidHere.length ? `<p class="fines-blocked" id="why-undo">${whyNoUndo}</p>` : ''}<ul class="mgmt-sheet">${settled.map(row).join('')}</ul></section>` : '');
  wire();
}
function desk(unpaid) {
  const names = [...new Set(unpaid.map((f) => f.who))];
  if (!names.includes(open)) open = names[0];
  const detail = (who) => { const list = unpaid.filter((f) => f.who === who); return `<div class="desk-detail"><header><h3>${esc(who)}</h3><span class="mgmt-muted">owes ${total(list)}</span></header>${list.map((f) => `<div class="desk-fine ${f.id === last ? 'just' : ''}">${about(f)}<div class="fine-amount">${usd(f.amount)}</div>${viewOnly ? '' : `<div class="fine-acts">${acts(f)}</div>`}</div>`).join('')}</div>`; };
  return `<div class="mgmt-sheet desk"><div class="desk-list"><div class="desk-find"><label for="find">Find a bowler</label><input id="find" class="neba-input" type="search" autocomplete="off"></div>${names.map((who) => { const list = unpaid.filter((f) => f.who === who); return `<button type="button" class="desk-pick" data-who="${esc(who)}" aria-pressed="${who === open}"><b>${esc(who)}</b><span class="fine-amount">${total(list)}</span><small>${many(list.length, 'fine')}</small></button>${who === open ? detail(who) : ''}`; }).join('')}</div>${detail(open)}</div>`;
}

/* ---- Management: a year ---- */
const past = [['Fall Classic', '2026-10-10'], ['Summer Doubles', '2026-07-18'], ['Spring Singles', '2026-04-11'], ['Masters', '2026-02-21']];
if (page === 'm') {
  fines.forEach((f) => { f.start ??= '2027-01-16'; });
  const names = ['Abernathy, Cole', 'Castellano, Rick', 'Duarte, Inez', 'Fenwick, Paul', 'Hale, Robin', 'Ibarra, Leo', 'Pellerin, Sue', 'Quist, Nora', 'Tranter, Bill'];
  for (let i = 0; i < 29; i++) {
    const [where, start] = past[i % 4]; const t = templates[(i * 3) % 4];
    const f = fine(names[(i * 5) % 9], t.name, t.amount, where, null, null, { start });
    if (i % 9 === 4) Object.assign(f, { state: 'Waived', reason: 'Called ahead. The message was missed.' });
    else if (i !== 0) Object.assign(f, { state: 'Paid', paidOn: i % 7 === 2 ? '2026-12-02' : start, paidAt: i % 7 === 2 ? null : where });
    fines.push(f);
  }
}
let q = { year: params.get('year') ?? '2027', only: params.get('only') ?? 'All', page: 1 };
function drawYear() {
  const list = fines.filter((f) => (q.only === 'All' || f.state === q.only) && (f.state === 'Unpaid' || f.start.startsWith(q.year) || f.paidOn?.startsWith(q.year))).sort((a, b) => b.start.localeCompare(a.start) || byName(a, b));
  const shown = list.slice((q.page - 1) * 25, q.page * 25);
  const settledText = (f) => (f.state === 'Paid' ? `${day(f.paidOn)}<span class="when">${f.paidAt ? `At ${f.paidAt}` : 'Between tournaments'}</span>` : f.state === 'Waived' ? esc(f.reason) : '');
  const pill = { Unpaid: 'mgmt-pill-warn', Paid: 'mgmt-pill-good', Waived: '' };
  main.innerHTML = head('Fines', 'Fines given or paid in the year, and every unpaid one', '<a class="neba-btn neba-btn-secondary" href="fine-list.html">List of fines</a>')
    + `<div class="tools"><nav class="tabs" aria-label="Status">${['All', 'Unpaid', 'Paid', 'Waived'].map((s) => `<a href="#" data-only="${s}"${s === q.only ? ' aria-current="page"' : ''}>${s}</a>`).join('')}</nav>${q.only === 'Unpaid' ? '<span class="mgmt-muted">From every year</span>' : `<label>Year<select id="year" class="neba-select">${['2027', '2026'].map((y) => `<option${y === q.year ? ' selected' : ''}>${y}</option>`).join('')}</select></label>`}<span class="range mgmt-muted mgmt-small">${list.length ? `${(q.page - 1) * 25 + 1}–${Math.min(q.page * 25, list.length)} of ${list.length}` : ''}</span></div>`
    + (shown.length ? `<div class="mgmt-sheet"><table class="neba-table neba-data-table year-table"><thead><tr><th scope="col">Bowler</th><th scope="col">Fine</th><th scope="col" class="amt">Amount</th><th scope="col">Status</th><th scope="col">Given at</th><th scope="col">Paid or waived</th><th scope="col"><span class="sr-only">Actions</span></th></tr></thead><tbody>${shown.map((f) => `<tr class="${f.id === last ? 'just' : ''}"><td>${esc(f.who)}</td><td>${esc(f.name)}</td><td class="amt">${usd(f.amount)}</td><td><span><span class="mgmt-pill ${pill[f.state]}">${f.state}</span></span></td><td><span><a href="tournament-fines-1.html">${f.where}</a><span class="when">${day(f.start)}</span></span></td><td><span>${settledText(f)}</span></td><td>${viewOnly ? '' : f.state === 'Unpaid' ? button('pay', f, 'Mark paid', 'neba-btn neba-btn-sm neba-btn-primary') : f.state === 'Paid' && !f.paidAt ? button('undo', f, 'Undo payment', 'link-btn') : ''}</td></tr>`).join('')}</tbody></table></div>` : `<div class="mgmt-sheet mgmt-state"><h2>No ${q.only === 'All' ? '' : q.only.toLowerCase() + ' '}fines${q.only === 'Unpaid' ? '' : ` in ${q.year}`}</h2></div>`)
    + (list.length > 25 ? `<nav class="mgmt-pager" aria-label="Pages"><button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" data-page="-1"${q.page === 1 ? ' disabled' : ''}>Previous</button><span>Page ${q.page} of ${Math.ceil(list.length / 25)}</span><button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" data-page="1"${q.page * 25 >= list.length ? ' disabled' : ''}>Next</button></nav>` : '');
  for (const a of main.querySelectorAll('[data-only]')) a.onclick = (e) => { e.preventDefault(); q = { ...q, only: a.dataset.only, page: 1 }; drawYear(); };
  main.querySelector('#year')?.addEventListener('change', (e) => { q = { ...q, year: e.target.value, page: 1 }; drawYear(); });
  for (const b of main.querySelectorAll('[data-page]')) b.onclick = () => { q.page += +b.dataset.page; drawYear(); scrollTo(0, 0); };
  phoneTable(); wire();
}
// What js/neba-data-table.js does on the site.
function phoneTable() {
  const table = main.querySelector('.neba-data-table'); if (!table) return;
  const phone = matchMedia('(max-width: 767px)').matches; const heads = [...table.querySelectorAll('th')];
  if (!phone) { table.removeAttribute('data-compact'); return; }
  table.dataset.compact = 'expandable';
  heads.forEach((h, i) => { if (i > 2) h.setAttribute('data-secondary', ''); });
  for (const tr of table.querySelectorAll('tbody tr')) {
    tr.setAttribute('data-expandable', ''); tr.tabIndex = 0;
    [...tr.cells].forEach((c, i) => { if (i > 2) { c.setAttribute('data-secondary', ''); c.dataset.label = heads[i].textContent; if (!c.textContent.trim()) c.style.display = 'none'; } });
    tr.onclick = (e) => { if (!e.target.closest('a, button')) tr.toggleAttribute('data-open'); };
  }
}

/* ---- Management: the list of fines ---- */
templates.push({ name: 'Late to the lanes', about: 'Not ready when practice started.', amount: 5, given: true, retired: true });
function drawList() {
  const line = (t) => { const i = templates.indexOf(t); const b = (act, text, cls = '', off) => `<button type="button" class="link-btn ${cls}" data-t="${act}" data-i="${i}"${off ? ' disabled aria-describedby="why-delete"' : ''}>${text}<span class="sr-only"> ${esc(t.name)}</span></button>`;
    return `<li class="fine-row ${t === last ? 'just' : ''}"><div class="fine-who">${esc(t.name)}</div><div class="fine-what"><span>${esc(t.about)}</span></div><div class="fine-amount">${usd(t.amount)}</div><div class="fine-acts">${viewOnly ? '' : (t.retired ? b('back', 'Bring back') : b('edit', 'Edit') + b('retire', 'Retire')) + b('delete', 'Delete', 'bad', t.given)}</div></li>`; };
  const sort = (a, b) => a.name.localeCompare(b.name);
  const live = templates.filter((t) => !t.retired).sort(sort); const old = templates.filter((t) => t.retired).sort(sort);
  main.innerHTML = head('List of Fines', 'What staff can choose from when they give a fine', `<a class="neba-btn neba-btn-secondary" href="management-fines.html">Back to fines</a>${viewOnly ? '' : '<button type="button" class="neba-btn neba-btn-primary" data-t="add">Add a fine</button>'}`)
    + `<section class="fines-block"><div class="fines-head"><h2>In use</h2><span class="sum" id="why-delete">A fine that has been given can’t be deleted. Retire it instead.</span></div><ul class="mgmt-sheet">${live.map(line).join('')}</ul></section>`
    + (old.length ? `<section class="fines-block"><div class="fines-head"><h2>Retired</h2><span class="sum">Can’t be given. Fines already given keep them.</span></div><ul class="mgmt-sheet">${old.map(line).join('')}</ul></section>` : '');
  for (const b of main.querySelectorAll('[data-t]')) b.onclick = () => listAct(b.dataset.t, templates[b.dataset.i]);
}
function listAct(act, t) {
  if (act === 'retire' || act === 'back') { t.retired = act === 'retire'; last = t; draw(); toast(act === 'retire' ? `${t.name} retired.` : `${t.name} brought back.`); return; }
  if (act === 'delete') { confirmBox('Delete this fine from the list?', `${t.name} has never been given, so it can be deleted.`, 'Delete', () => { templates.splice(templates.indexOf(t), 1); return 'Fine deleted.'; }); return; }
  form(act === 'add' ? 'Add a fine' : 'Edit fine', `<div class="field"><label for="n">Name ${need}</label><input id="n" class="neba-input" maxlength="63" value="${esc(t?.name)}"></div><div class="field"><label for="d">Description ${need}</label><textarea id="d" class="neba-textarea" rows="4" maxlength="500">${esc(t?.about)}</textarea></div><div class="field"><label for="a">Default amount ${need}</label><div class="money" style="max-width:9rem"><input id="a" class="neba-input" inputmode="decimal" value="${t ? t.amount.toFixed(2) : ''}"></div>${t ? '<p class="hint">Fines already given keep their name and amount.</p>' : '<p class="hint">Staff can change the amount for each bowler.</p>'}</div>`, act === 'add' ? 'Add fine' : 'Save changes', (d) => {
    const bad = missing(d, [['#n', 'Enter a name.'], ['#d', 'Enter a description.'], ['#a', 'Enter an amount over $0.00.', money]]); if (bad) return null;
    const v = { name: val(d, '#n'), about: val(d, '#d'), amount: money(val(d, '#a')) };
    if (t) Object.assign(t, v); else templates.push(t = { ...v, given: false });
    last = t; return act === 'add' ? 'Fine added.' : 'Changes saved.';
  });
}

/* ---- Dialogs ---- */
const need = '<span class="form-label-required-tag">(required)</span>';
const val = (d, s) => d.querySelector(s).value.trim();
const money = (s) => { const n = Number(s.replace(/[$,]/g, '')); return n > 0 && n < 10000 ? n : 0; };
const toast = (text) => { document.querySelector('.toast')?.remove(); document.body.insertAdjacentHTML('beforeend', `<div class="toast" role="status">${esc(text)}</div>`); setTimeout(() => document.querySelector('.toast')?.remove(), 3500); };
function missing(d, rules) {
  d.querySelectorAll('.field-bad').forEach((e) => e.remove()); let first;
  for (const [s, text, test = (v) => v] of rules) { const el = d.querySelector(s); if (!test(el.value.trim())) { (el.closest('.field')).insertAdjacentHTML('beforeend', `<p class="field-bad" role="alert">${text}</p>`); first ??= el; } }
  first?.focus(); return first;
}
function dialog(title, body, foot, compactWidth = 480) {
  const from = document.activeElement; const box = document.createElement('div'); box.className = 'neba-modal-backdrop'; if (document.querySelector('#dialogs > div')) box.style.zIndex = 1100;
  box.innerHTML = `<div class="neba-modal-container neba-modal-container--compact" style="max-width:${compactWidth}px"><div class="neba-modal-content" role="dialog" aria-modal="true" aria-label="${title}" tabindex="-1"><div class="neba-modal-header"><h2 class="neba-modal-title">${title}</h2><button type="button" class="neba-modal-close" aria-label="Close modal">✕</button></div><div class="neba-modal-body" style="display:block">${body}</div><div class="neba-modal-footer">${foot}</div></div></div>`;
  document.querySelector('#dialogs').append(box); (box.querySelector('.neba-modal-body :is(input, select, textarea)') ?? box.querySelector('.neba-modal-footer button')).focus();
  box.close = () => { box.remove(); from?.focus?.(); };
  const ask = () => (box.dirty ? sure(box) : box.close());
  box.querySelector('.neba-modal-close').onclick = ask; box.onclick = (e) => { if (e.target === box) ask(); };
  box.onkeydown = (e) => { if (e.key === 'Escape') { e.stopPropagation(); ask(); } };
  box.addEventListener('input', () => { box.dirty = true; }); box.querySelector('[data-cancel]').onclick = ask;
  return box;
}
function sure(box) { const d = dialog('Discard unsaved changes?', '<p>You have unsaved changes. If you close this dialog now, they will be lost.</p>', '<button type="button" class="neba-btn neba-btn-secondary" data-cancel>Keep editing</button><button type="button" class="neba-btn neba-btn-danger" data-go>Discard</button>'); d.querySelector('[data-go]').onclick = () => { d.remove(); box.close(); }; }
function finish(box, save) {
  const how = document.querySelector('#outcome'); box.querySelector('.says')?.remove();
  if (how.value !== 'ok') {
    const text = { refused: { t: 'This tournament is complete. Reload the page to see what can still be done.', m: 'A fine can’t be paid before the tournament where it was given.', l: 'Another fine already has this name.' }[page[0]], stale: 'Someone else changed this fine. Reload it and try again.', silent: 'This may or may not have been saved. Reload and check the list.' }[how.value];
    box.querySelector('.neba-modal-body').insertAdjacentHTML('afterbegin', `<div class="says" role="alert">${text}${how.value === 'refused' ? '' : '<button type="button" class="neba-btn neba-btn-sm neba-btn-secondary">Reload</button>'}</div>`);
    if (how.value !== 'refused') { box.querySelector('[data-go]').disabled = true; box.querySelector('.says button').onclick = () => { box.close(); draw(); }; }
    how.value = 'ok'; return;
  }
  const done = save(box); if (done) { box.close(); draw(); toast(done); }
}
const form = (title, body, go, save, width) => { const d = dialog(title, body, `<button type="button" class="neba-btn neba-btn-secondary" data-cancel>Cancel</button><button type="button" class="neba-btn neba-btn-primary" data-go>${go}</button>`, width); d.querySelector('[data-go]').onclick = () => finish(d, save); return d; };
const confirmBox = (title, text, go, save, kind = 'danger') => { const d = dialog(title, `<p>${text}</p>`, `<button type="button" class="neba-btn neba-btn-secondary" data-cancel>Cancel</button><button type="button" class="neba-btn neba-btn-${kind}" data-go>${go}</button>`); d.querySelector('[data-go]').onclick = () => finish(d, save); };
const what = (f) => `<div class="paying"><strong>${esc(f.who)}</strong><span>${esc(f.name)}${f.where === HERE && inTournament ? '' : `, ${f.where}`}</span><div class="fine-amount">${usd(f.amount)}</div></div>`;
const dateField = (iso) => { const [y, m, d] = iso ? iso.split('-') : ['', '', '']; return `<div class="field"><div class="fine-legend">Date paid ${need}</div><div class="date"><input aria-label="Month" inputmode="numeric" maxlength="2" placeholder="mm" value="${m}">/<input aria-label="Day" inputmode="numeric" maxlength="2" placeholder="dd" value="${d}">/<input aria-label="Year" inputmode="numeric" maxlength="4" placeholder="yyyy" value="${y}"></div></div>`; };
const readDate = (d) => { const [m, dd, y] = [...d.querySelectorAll('.date input')].map((i) => i.value.padStart(2, '0')); return `${y}-${m}-${dd}`; };

function wire() {
  for (const b of main.querySelectorAll('[data-act]')) b.onclick = () => { if (b.getAttribute('aria-disabled') !== 'true') act(b.dataset.act, fines.find((f) => f.id === +b.dataset.id)); };
  for (const b of main.querySelectorAll('.desk-pick')) b.onclick = () => { open = b.dataset.who; draw(); main.querySelector('.desk-pick[aria-pressed="true"]').focus(); };
  main.querySelector('#find')?.addEventListener('input', (e) => { for (const b of main.querySelectorAll('.desk-pick')) b.hidden = !b.dataset.who.toLowerCase().includes(e.target.value.trim().toLowerCase()), b.style.display = b.hidden ? 'none' : ''; });
}
function act(name, f) {
  if (name === 'give' || name === 'change') return fineForm(f);
  if (name === 'delete') return confirmBox('Delete this fine?', `Delete ${esc(f.who)}’s ${usd(f.amount)} fine for ${esc(f.name.toLowerCase())}? Do this only for a fine entered by mistake. To let a bowler off, waive it.`, 'Delete fine', () => { fines = fines.filter((x) => x !== f); return 'Fine deleted.'; });
  if (name === 'undo') return confirmBox('Undo this payment?', `${esc(f.who)}’s ${usd(f.amount)} fine for ${esc(f.name.toLowerCase())} goes back to unpaid${inTournament ? ', and comes off this tournament’s income' : ''}.`, 'Undo payment', () => { f.state = 'Unpaid'; delete f.paidOn; last = f.id; return 'Payment undone.'; }, 'primary');
  if (name === 'waive') return form('Waive fine', `${what(f)}<div class="field"><label for="r">Reason ${need}</label><textarea id="r" class="neba-textarea" rows="3" maxlength="500"></textarea><p class="hint">A waive can’t be undone.</p></div>`, 'Waive fine', (d) => { if (missing(d, [['#r', 'Enter a reason.']])) return null; Object.assign(f, { state: 'Waived', reason: val(d, '#r') }); last = f.id; return 'Fine waived.'; });
  const d = form('Mark paid', `${what(f)}${inTournament ? `<fieldset class="field" id="where"><legend class="fine-legend">Paid on ${need}</legend>${[...squads.map(([n, w]) => [n, `Squad ${n}`, w]), ['Finals', 'Finals', '']].map(([v, n, w]) => `<label class="choice"><input type="radio" name="sq" value="${v}"><b>${n}</b>${w}</label>`).join('')}</fieldset>` : '<p class="field">For a payment between tournaments. Mark one made at a tournament on that tournament’s fines page.</p>'}${dateField(inTournament ? '' : '2027-01-20')}`, 'Mark paid', (d) => {
    const sq = d.querySelector('[name=sq]:checked')?.value; d.querySelectorAll('.field-bad').forEach((e) => e.remove());
    if (inTournament && !sq) { d.querySelector('#where').insertAdjacentHTML('beforeend', '<p class="field-bad" role="alert">Choose a squad or Finals.</p>'); d.querySelector('[name=sq]').focus(); return null; }
    Object.assign(f, { state: 'Paid', paidOn: readDate(d), paidAt: inTournament ? HERE : null, paidSquad: sq }); last = f.id; return `${f.who}’s fine marked paid.`;
  });
  d.querySelectorAll('[name=sq]').forEach((r) => { r.onchange = () => { d.querySelector('#where .field-bad')?.remove(); const iso = r.value === 'Finals' ? (status === 'running' ? '2027-01-16' : '2027-01-17') : squads[r.value - 1][2]; const [y, m, dd] = iso.split('-'); [m, dd, y].forEach((v, i) => { d.querySelectorAll('.date input')[i].value = v; }); }; });
}
function fineForm(f) {
  let who = f?.who; const options = templates.filter((t) => !t.retired || t.name === f?.name);
  const d = form(f ? 'Change fine' : 'Give a fine', `<div class="field" id="who"></div>
    <div class="field"><label for="t">Fine ${need}</label><select id="t" class="neba-select"><option value="">Choose a fine</option>${options.map((t) => `<option${t.name === f?.name ? ' selected' : ''}>${esc(t.name)}</option>`).join('')}</select></div>
    <div class="two-up"><div class="field"><label for="a">Amount ${need}</label><div class="money"><input id="a" class="neba-input" inputmode="decimal" value="${f ? f.amount.toFixed(2) : ''}"></div></div>
    <div class="field"><label for="s">Squad</label><select id="s" class="neba-select"><option value="">No squad</option>${squads.map(([n, w]) => `<option value="${n}"${n === f?.squad ? ' selected' : ''}>Squad ${n}, ${w}</option>`).join('')}</select></div></div>
    <div class="field"><label for="o">Note</label><textarea id="o" class="neba-textarea" rows="2" maxlength="500">${esc(f?.note)}</textarea><p class="hint">Staff who can see fines can read it.</p></div>`, f ? 'Save changes' : 'Give fine', (d) => {
    const bad = missing(d, [['#t', 'Choose a fine.'], ['#a', 'Enter an amount over $0.00.', money]]);
    if (!who) { d.querySelector('#who').insertAdjacentHTML('beforeend', '<p class="field-bad" role="alert">Choose a bowler.</p>'); d.querySelector('#b').focus(); }
    if (bad || !who) return null;
    const v = { who, name: val(d, '#t'), amount: money(val(d, '#a')), squad: val(d, '#s') || null, note: val(d, '#o') };
    if (f) Object.assign(f, v); else { f = fine(v.who, v.name, v.amount, HERE, v.squad, v.note); fines.push(f); }
    last = f.id; open = f.who; return d.querySelector('.neba-modal-title').textContent === 'Change fine' ? 'Changes saved.' : `Fine given to ${f.who}.`;
  }, 500);
  const spot = d.querySelector('#who'); let all = false;
  const showWho = () => {
    if (f) { spot.innerHTML = `<div class="fine-legend">Bowler</div><strong>${esc(who)}</strong><p class="hint">Wrong bowler? Delete this fine and give it again.</p>`; return; }
    if (who) { spot.innerHTML = `<div class="fine-legend">Bowler</div><div class="picked">${esc(who)}<button type="button" class="link-btn">Choose another</button></div>`; spot.querySelector('button').onclick = () => { who = null; showWho(); spot.querySelector('input').focus(); }; return; }
    spot.innerHTML = `<label for="b">Bowler ${need}</label><div class="pick"><input id="b" class="neba-input" autocomplete="off" placeholder="${all ? 'Type at least 3 letters' : 'Search bowlers registered here'}"><ul hidden></ul></div><button type="button" class="link-btn" style="margin:.25rem 0 0 -.5rem">${all ? 'Show only bowlers registered here' : 'Not registered here? Search all bowlers'}</button>`;
    const input = spot.querySelector('input'); const ul = spot.querySelector('ul');
    const list = () => { const s = input.value.trim().toLowerCase(); const hits = (all ? everyone : registered).filter((n) => n.toLowerCase().includes(s)); ul.hidden = false; ul.innerHTML = all && s.length < 3 ? '<li><span>Type at least 3 letters to search.</span></li>' : hits.length ? hits.map((n) => `<li><button type="button">${n}</button></li>`).join('') : `<li><span>${all ? 'No bowler found.' : 'No bowler registered here has that name.'}</span></li>`; ul.querySelectorAll('button').forEach((b) => { b.onclick = () => { who = b.textContent; d.dirty = true; showWho(); d.querySelector('#t').focus(); }; }); };
    input.oninput = list; input.onclick = list; spot.querySelector('.link-btn').onclick = () => { all = !all; showWho(); spot.querySelector('input').focus(); };
  };
  showWho(); d.querySelector(f ? '#t' : '#b').focus();
  d.querySelector('#t').onchange = (e) => { const t = templates.find((x) => x.name === e.target.value); if (t) d.querySelector('#a').value = t.amount.toFixed(2); };
}
const draw = { t: drawTournament, m: drawYear, l: drawList }[page[0]];
draw(); addEventListener('resize', phoneTable);
