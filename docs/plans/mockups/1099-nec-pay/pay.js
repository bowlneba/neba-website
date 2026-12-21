/* Mockup only: sample data, a state switcher and simulated actions for the Pay page options (#301). Not how the page is built. */
(() => {
const $ = (s, r = document) => r.querySelector(s);
const money = n => '$' + n.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
const esc = s => String(s).replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
const layout = document.documentElement.dataset.layout;
const THRESHOLD = 2000;
const PEOPLE = ['Hwang, Alex', 'Hwang, Jordan', 'Ellison, Jo', 'Fontaine, Ray', 'Gallagher, Sam', 'Mendes, Carla', 'Quinlan, Robin', 'Trujillo, Ana'];

const T = (date, name, type, entries, source, gap) => ({ date, name, type, entries, source, gap });
const tours = [
  T('Jan 10', 'New Year Singles', 'Singles', 48, 'Squad scores'),
  T('Jan 24', 'Winter Doubles', 'Doubles', 62, 'Squad scores'),
  T('Feb 7', 'Valentine Mixed Doubles', 'Doubles', 44, 'Squad scores'),
  T('Feb 21', 'Spring Singles Open', 'Singles', 118, 'Squad scores'),
  T('Mar 7', 'March Madness Singles', 'Singles', 76, 'Squad scores'),
  T('Mar 14', 'Trios Classic', 'Trios', 87, 'Squad scores'),
  T('Mar 28', 'Shamrock Doubles', 'Doubles', 58, 'Squad scores'),
  T('Apr 11', 'Easter Singles', 'Singles', 66, 'Squad scores'),
  T('Apr 18', 'Senior and Super Senior', 'Singles', 54, 'Squad scores'),
  T('May 2', 'Spring Trios', 'Trios', 51, 'Squad scores'),
  T('May 16', 'Baker Open', 'Baker', 40, 'Software check-ins (paid)'),
  T('May 30', 'Memorial Day Singles', 'Singles', 82, 'Squad scores'),
  T('Jun 13', 'Mixed Doubles', 'Doubles', 70, 'Squad scores'),
  T('Jun 27', 'Summer Kickoff Singles', 'Singles', 61, 'Squad scores'),
  T('Jul 11', 'Independence Doubles', 'Doubles', 46, 'Squad scores'),
  T('Jul 25', 'Dog Days Trios', 'Trios', 39, 'Squad scores'),
  T('Aug 8', 'Late Summer Singles', 'Singles', 57, 'Squad scores'),
  T('Aug 22', 'Baker Challenge', 'Baker', 36, 'Software check-ins (paid)'),
  T('Sep 5', 'Labor Day Singles', 'Singles', 73, 'Squad scores'),
  T('Sep 19', 'Harvest Doubles', 'Doubles', 52, 'Squad scores')];
const sumEntries = l => l.reduce((n, t) => n + (t.entries || 0), 0);
const gapTours = [...tours,
  T('Oct 3', 'Fall Singles', 'Singles', 96, 'Squad scores', 'Not finished yet'),
  T('Oct 17', 'Baker Classic', 'Baker', null, 'Software check-ins (paid)', 'Entry count missing')];

const P = (id, name, amount, by, when, extra = {}) => ({ id, name, amount, by, when, count: 1236, ...extra });
const payees = [
  P(1, 'Kowalski, Pat', 4800, 'Dana Reyes', 'Jan 9, 2:14 PM'),
  P(2, 'Nguyen, Tri', 3150, 'Dana Reyes', 'Jan 9, 2:15 PM', { ret: ['Filed', 'info'] }),
  P(3, 'Larose, Devon', 2400, 'Sam Ortega', 'Dec 18, 10:02 AM'),
  P(4, 'Ibarra, Luis', 650, 'Sam Ortega', 'Dec 18, 10:03 AM', { below: true })];
const S = {
  empty:     { label: '1. Empty year, last year has payees', total: sumEntries(tours), tours, payees: [], offer: true, complete: false },
  progress:  { label: '2. In progress, count final', total: sumEntries(tours), tours, payees, complete: false },
  notfinal:  { label: '3. Count not final, one amount marked', total: sumEntries(gapTours), tours: gapTours, payees: payees.map((p, i) => i === 2 ? { ...p, changed: true, count: 1190 } : p), complete: false },
  starters:  { label: '4. Starting from last year (blank rows)', total: sumEntries(tours), tours, payees: [], starters: ['Kowalski, Pat', 'Nguyen, Tri', 'Larose, Devon'], complete: false },
  complete:  { label: '5. Complete', total: sumEntries(tours), tours, payees, complete: { by: 'Dana Reyes', when: 'Jan 10, 9:41 AM' } },
  correction:{ label: '6. Complete, filed return needs a correction', total: sumEntries(tours), tours, payees: payees.map((p, i) => i === 1 ? { ...p, ret: ['Filed', 'info'], needs: true, amount: 3300 } : p), complete: false },
  deceased:  { label: '7. A payee has died', total: sumEntries(tours), tours, payees: payees.map((p, i) => i === 3 ? { ...p, deceased: true } : p), complete: false },
  countfail: { label: '8. Entry count fails to load', total: null, tours: null, payees, complete: false },
  fail:      { label: '9. Page fails to load', fail: true }
};
let key = 'progress', viewOnly = false, rate = '', editing = null, picked = null, addText = '', pickQuery = '', staterText = {}, flash = '';
const st = () => S[key];
const total = () => st().total;
const sugg = () => { const r = parseFloat(rate); return total() != null && r > 0 ? Math.round(r * total() * 100) / 100 : null; };
const pill = (t, tone) => `<span class="pill ${tone}">${t}</span>`;
const btn = (label, act, o = {}) => `<button type="button" class="btn${o.pri ? ' pri' : ''}${o.small ? ' rowbtn' : ''}" data-act="${act}"${o.id != null ? ` data-id="${o.id}"` : ''}${o.off ? ' aria-disabled="true"' : ''}>${label}</button>`;

function gaps() { return (st().tours || []).filter(t => t.gap); }
function warnings() { const g = gaps(), m = st().payees.filter(p => p.changed).length; return { g, m, any: g.length || m }; }

function entryPanel(compact) {
  const s = st();
  if (!s.tours) return `<section class="sheet empty"><h2>The entry count did not load</h2><p>You can still enter amounts, but you cannot mark pay complete until the count loads.</p><p style="margin-top:12px">${btn('Try again', 'noop')}</p></section>`;
  const g = gaps();
  const notice = g.length ? `<div class="note warn" style="margin:14px 18px 0" role="status"><b>Count not final.</b> ${g.map(t => `${t.name} (${t.gap.toLowerCase()})`).join(', ')}.</div>` : '';
  const rows = s.tours.map(t => `<tr><td class="nw">${t.date}</td><td>${t.name}<span class="sub">${t.type}, ${t.source}</span>${t.gap ? `<span class="gap">${t.gap}</span>` : ''}</td><td class="amt">${t.entries == null ? '-' : t.entries}</td></tr>`).join('');
  return `<section class="sheet" aria-labelledby="h-count"><div class="sec-head"><h2 id="h-count">Entries in 2026</h2><p>Doubles and trios count each bowler. A bowler in two squads counts twice.</p></div>${notice}
    <div class="scroll count-scroll" tabindex="0" role="region" aria-label="Tournaments with entry counts"><table class="t"><thead><tr><th>Ended</th><th>Tournament</th><th class="amt">Entries</th></tr></thead><tbody>${rows}</tbody><tfoot><tr class="total-row"><td></td><td>Total</td><td class="amt">${s.total}</td></tr></tfoot></table></div></section>`;
}
function rateBox() {
  if (viewOnly || !total()) return '';
  const x = sugg();
  return `<section class="sheet rate" aria-labelledby="h-rate"><h2 id="h-rate">Pay per entry</h2><label>Rate<input type="text" inputmode="decimal" data-rate placeholder="for example 5.50" value="${esc(rate)}" style="max-width:160px"></label>
    <p class="out">${x == null ? '<span class="muted">Type a rate to see a suggested total. It is not saved.</span>' : `Suggested total: ${esc(rate)} x ${total()} entries = <b>${money(x)}</b>`}</p></section>`;
}
function rowStatus(p) {
  const bits = [];
  if (p.changed) bits.push(pill('Count changed', 'warn') + `<span class="sub warn">Entered with ${p.count} entries; now ${total()}. Save again to confirm.</span>`);
  if (p.ret) bits.push(pill(p.ret[0], p.ret[1]));
  if (p.needs) bits.push(`<span class="sub warn">Filed amount differs. <a href="#">Correct it in TaxBandits</a></span>`);
  if (p.below) bits.push(`<span class="sub">Below ${money(THRESHOLD)}: no 1099-NEC</span>`);
  return bits.join('') || '<span class="muted">Entered</span>';
}
function payeeRow(p) {
  const nm = `<a href="#" class="nm">${esc(p.name)}</a>${p.deceased ? '<span class="tag">Deceased</span>' : ''}`;
  if (editing === p.id) {
    const x = sugg();
    return `<tr><td>${nm}</td><td class="amt"><input class="amount" type="text" inputmode="decimal" aria-label="Amount for ${esc(p.name)}" data-edit value="${esc(editText)}">${x ? ` <button type="button" class="btn rowbtn" data-act="usesug-edit">Use ${money(x)}</button>` : ''}<div style="margin-top:6px;display:flex;gap:6px;justify-content:flex-end">${btn('Save', 'save', { small: true, pri: true, id: p.id })}${btn('Cancel', 'cancel', { small: true })}</div>${editErr ? `<span class="sub bad">${editErr}</span>` : ''}</td><td>${rowStatus(p)}</td><td class="wide">${p.by}</td><td class="wide">${p.when}</td><td class="wide"></td></tr>`;
  }
  return `<tr class="${p.deceased ? 'deceased' : ''}"><td>${nm}</td><td class="amt">${money(p.amount)}</td><td>${rowStatus(p)}</td><td class="wide">${p.by}</td><td class="wide">${p.when}</td><td class="acts wide">${viewOnly ? '' : btn('Edit', 'edit', { small: true, id: p.id }) + ' ' + btn('Remove', 'remove', { small: true, id: p.id })}</td></tr>`;
}
function starterRow(n, i) {
  const x = sugg();
  return `<tr class="starter"><td>${n}<span class="sub">Not saved yet</span></td><td class="amt"><input class="amount" type="text" inputmode="decimal" aria-label="Amount for ${n}" data-starter="${i}" value="${esc(staterText[i] || '')}" placeholder="0.00"></td><td>${x ? `<button type="button" class="btn rowbtn" data-act="usesug-starter" data-id="${i}">Use ${money(x)}</button>` : ''}</td><td class="wide"></td><td class="wide"></td><td class="acts wide">${btn('Save', 'savestarter', { small: true, pri: true, id: i })} ${btn('Skip', 'skip', { small: true, id: i })}</td></tr>`;
}
let editText = '', editErr = '';
function payeeTable() {
  const s = st(), starters = (s.starters || []).map((n, i) => starterRow(n, i)).join('');
  const rows = s.payees.map(payeeRow).join('');
  const empty = !s.payees.length && !starters;
  const offer = s.offer && !viewOnly && !s.payees.length && !starters ? `<div class="pad" style="padding:18px">${empty ? '<p>Nobody has pay entered for 2026.</p>' : ''}<p class="muted small">Last year 3 bowlers were paid.</p><p style="margin-top:8px">${btn('Start from last year', 'start')}</p></div>` : empty ? `<div class="pad" style="padding:18px"><p>Nobody has pay entered for 2026.</p></div>` : '';
  return `<section class="sheet" aria-labelledby="h-pay"><div class="sec-head"><h2 id="h-pay">People paid <span class="count">${s.payees.length}</span></h2><p>One amount per person for the year. 1099-NEC is filed at ${money(THRESHOLD)} or more.</p></div>
    ${flash ? `<div class="note good" style="margin:14px 18px 0" role="status">${flash}</div>` : ''}
    ${rows || starters ? `<div class="scroll"><table class="t"><thead><tr><th>Bowler</th><th class="amt">Amount</th><th>Status</th><th class="wide">Entered by</th><th class="wide">Entered</th><th class="wide"><span class="sr">Actions</span></th></tr></thead><tbody>${starters}${rows}</tbody></table></div>` : ''}${offer}</section>`;
}
function addForm() {
  if (viewOnly) return '';
  const x = sugg(), list = pickQuery.length >= 3 && !picked ? PEOPLE.filter(n => n.toLowerCase().includes(pickQuery.trim().toLowerCase())) : [];
  return `<section class="sheet add" aria-labelledby="h-add"><h2 id="h-add">Add a person</h2>
    <div class="fields"><div class="pick"><label>Bowler <span class="req">(required)</span>${picked ? `<span class="chip">${esc(picked)} <a href="#" data-act="unpick">Choose another</a></span>` : `<input type="search" data-pick placeholder="Type 3 letters, for example hwa, ell or tru" value="${esc(pickQuery)}" autocomplete="off">`}</label>
      ${list.length ? `<ul role="listbox">${list.map(n => `<li role="option" data-act="pick" data-id="${n}">${n}</li>`).join('')}</ul>` : pickQuery.length >= 3 && !picked ? '<ul><li class="muted">No match</li></ul>' : ''}</div>
      <label>Amount <span class="req">(required)</span><input type="text" inputmode="decimal" data-add placeholder="0.00" value="${esc(addText)}"></label></div>
    <p class="small muted">Not on the list? Add the bowler in the Software first. They appear here after the Software's bowler sync.</p>
    <div style="display:flex;gap:8px;flex-wrap:wrap">${btn('Add person', 'add', { pri: true, off: !picked || !(parseFloat(addText) > 0) })}${x ? btn(`Use suggested ${money(x)}`, 'usesug-add') : ''}</div></section>`;
}
function completion() {
  const s = st(), w = warnings();
  if (viewOnly) return '';
  if (s.complete) return `<div class="done-line"><span>${pill('Complete', 'good')} by ${s.complete.by} on ${s.complete.when}. Changing an amount opens it again.</span></div>`;
  const off = !s.tours ? 'The entry count did not load.' : editing != null || addText || picked ? 'Save or cancel your open amounts first.' : '';
  return `<div class="done-line"><span class="why">${off || (w.any ? 'There are warnings. You can still mark complete.' : 'Mark complete when every amount is in. Filing the 1099-NEC needs it.')}</span><span class="acts">${btn('Mark pay complete', 'complete', { pri: true, off: !!off })}</span></div>`;
}
function statusPill() { const s = st(); return s.fail ? '' : s.complete ? pill('Complete', 'good') : pill('In progress', 'warn'); }

function body() {
  const s = st();
  if (s.fail) return `<section class="sheet empty"><h2>The pay page did not load</h2><p>Nothing was changed. Try again.</p><p style="margin-top:12px">${btn('Try again', 'noop')}</p></section>`;
  const comp = completion();
  if (layout === 'stacked') return `<div class="stack-y">${entryPanel()}${rateBox()}${payeeTable()}${addForm()}${comp ? `<section class="sheet">${comp}</section>` : ''}</div>`;
  if (layout === 'side') return `<div class="pay-cols"><div class="stack-y">${payeeTable()}${addForm()}${comp ? `<section class="sheet">${comp}</section>` : ''}</div><div class="side-col">${rateBox()}${entryPanel()}</div></div>`;
  const g = gaps(), t = total();
  const bar = `<section class="sheet"><div class="summary-bar"><span><b>${t == null ? 'Count unavailable' : t + ' entries'}</b> in 2026</span>${g.length ? pill(`Count not final: ${g.length}`, 'warn') : t != null ? pill('Count final', 'good') : ''}${viewOnly || !t ? '' : `<label class="small" style="margin-left:auto">Rate <input type="text" inputmode="decimal" data-rate value="${esc(rate)}" placeholder="5.50" style="width:90px"></label>${sugg() ? `<span class="small">= <b>${money(sugg())}</b></span>` : ''}`}</div>
    ${t != null ? `<details class="count-detail"><summary>Show the ${s.tours.length} tournaments</summary>${entryPanel().replace(/^<section class="sheet"[^>]*>/, '<div>').replace(/<\/section>$/, '</div>')}</details>` : ''}</section>`;
  return `<div class="stack-y">${bar}${payeeTable()}${addForm()}${comp ? `<section class="sheet">${comp}</section>` : ''}</div>`;
}

let keepFocus = null;
function render() {
  const a = document.activeElement, sel = a && a.matches('[data-rate],[data-pick],[data-add],[data-edit],[data-starter]') ? { k: ['data-rate', 'data-pick', 'data-add', 'data-edit', 'data-starter'].find(x => a.hasAttribute(x)), s: a.selectionStart, i: a.dataset.starter } : null;
  $('#page').innerHTML = body();
  $('#status').innerHTML = statusPill();
  $('#sub').textContent = `Pay for work in 2026. Threshold ${money(THRESHOLD)}.`;
  if (sel) { const el = sel.k === 'data-starter' ? $(`[data-starter="${sel.i}"]`) : $(`[${sel.k}]`); if (el) { el.focus(); try { el.setSelectionRange(sel.s, sel.s); } catch {} } }
  $('#dirty').textContent = (editing != null || addText || picked || Object.values(staterText).some(Boolean)) ? 'Unsaved input: leaving this page asks first.' : 'No unsaved input.';
}
function modal(html, onOk) {
  const v = document.createElement('div'); v.className = 'veil';
  v.innerHTML = `<div class="modal" role="dialog" aria-modal="true" aria-label="Confirm">${html}</div>`;
  document.body.append(v);
  const close = () => v.remove();
  v.addEventListener('click', e => { const a = e.target.closest('[data-m]'); if (!a && e.target !== v) return; close(); if (a && a.dataset.m === 'ok') onOk(); });
  v.addEventListener('keydown', e => e.key === 'Escape' && close());
  v.querySelector('button').focus();
}
const buttons = (ok, cls = 'pri') => `<div class="btns"><button type="button" class="btn" data-m="no">Cancel</button><button type="button" class="btn ${cls}" data-m="ok">${ok}</button></div>`;
const go = k => { key = k; editing = null; picked = null; addText = ''; pickQuery = ''; staterText = {}; flash = ''; $('#state').value = k; render(); };
const reopen = () => { if (st().complete) { st().complete = false; flash = 'Saved. Pay is open again. Mark it complete when you are done.'; } else flash = 'Saved.'; };

const actions = {
  noop: () => go('progress'),
  start: () => { st().starters = ['Kowalski, Pat', 'Nguyen, Tri', 'Larose, Devon']; render(); },
  skip: id => { st().starters.splice(+id, 1); delete staterText[id]; render(); },
  savestarter: id => { const v = parseFloat(staterText[id]); if (!(v > 0)) return; const n = st().starters.splice(+id, 1)[0]; staterText = {}; st().payees.push(P(90 + +id, n, v, 'You', 'Just now')); reopen(); render(); },
  'usesug-starter': id => { staterText[id] = String(sugg()); render(); },
  edit: id => { const p = st().payees.find(x => x.id == id); editing = p.id; editText = String(p.amount); editErr = ''; render(); },
  cancel: () => { editing = null; render(); },
  save: id => { const v = parseFloat(editText); if (!(v > 0)) { editErr = 'Enter an amount above $0.00.'; render(); return; } const p = st().payees.find(x => x.id == id); p.amount = v; p.changed = false; p.count = total(); p.by = 'You'; p.when = 'Just now'; editing = null; reopen(); render(); },
  'usesug-edit': () => { editText = String(sugg()); render(); },
  remove: id => modal(`<h2>Remove this amount?</h2>${st().payees.find(x => x.id == id).ret ? '<p class="small">A 1099-NEC was already sent for this bowler. Removing the amount will mark it for correction.</p>' : '<p class="small">The bowler will not get a 1099-NEC for this year unless you add an amount again.</p>'}${buttons('Remove amount', 'danger')}`, () => { st().payees = st().payees.filter(x => x.id != id); reopen(); render(); }),
  pick: id => { picked = id; pickQuery = ''; render(); },
  unpick: () => { picked = null; render(); },
  'usesug-add': () => { addText = String(sugg()); render(); },
  add: () => { st().payees.push(P(99, picked, parseFloat(addText), 'You', 'Just now')); picked = null; addText = ''; pickQuery = ''; reopen(); render(); },
  complete: () => {
    const w = warnings(), done = () => { st().complete = { by: 'You', when: 'Just now' }; flash = ''; render(); };
    if (!w.any) return done();
    modal(`<h2>Mark pay complete with warnings?</h2><ul class="small" style="margin:0;padding-left:18px">${w.g.length ? `<li>Count not final: ${w.g.length} ${w.g.length === 1 ? 'tournament' : 'tournaments'} (${w.g.map(t => t.name).join(', ')}).</li>` : ''}${w.m ? `<li>${w.m} ${w.m === 1 ? 'amount is' : 'amounts are'} marked: the count changed since ${w.m === 1 ? 'it was' : 'they were'} entered.</li>` : ''}</ul>${buttons('Mark complete anyway')}`, done);
  }
};

document.addEventListener('DOMContentLoaded', () => {
  const sel = $('#state');
  sel.innerHTML = Object.entries(S).map(([k, v]) => `<option value="${k}">${v.label}</option>`).join('');
  sel.value = key;
  sel.addEventListener('change', () => go(sel.value));
  $('#viewonly').addEventListener('change', e => { viewOnly = e.target.checked; render(); });
  document.addEventListener('input', e => {
    const t = e.target;
    if (t.matches('[data-rate]')) rate = t.value; else if (t.matches('[data-pick]')) pickQuery = t.value; else if (t.matches('[data-add]')) addText = t.value; else if (t.matches('[data-edit]')) editText = t.value; else if (t.matches('[data-starter]')) staterText[t.dataset.starter] = t.value; else return;
    render();
  });
  document.addEventListener('keydown', e => { if (e.key === 'Escape' && editing != null && !document.querySelector('.veil')) { editing = null; render(); } });
  document.addEventListener('click', e => {
    if (e.target.closest('.veil')) return;
    const a = e.target.closest('[data-act]');
    if (a) { e.preventDefault(); if (a.getAttribute('aria-disabled') === 'true') return; actions[a.dataset.act](a.dataset.id); return; }
    if (e.target.closest('a[href="#"]')) e.preventDefault();
  });
  render();
});
})();
