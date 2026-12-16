/* Mockup only: sample data, a state switcher and simulated actions for the three 1099 Filing options (#299). Not how the page is built. */
(() => {
const $ = (s, r = document) => r.querySelector(s);
const money = n => '$' + n.toLocaleString('en-US', { minimumFractionDigits: 2 });
const layout = document.documentElement.dataset.layout;

const names = ['Alvarez, Maria', 'Bennett, Chris', 'Caruso, Dana', 'DeLuca, Frank', 'Ellison, Jo', 'Fontaine, Ray', 'Gallagher, Sam', 'Hwang, Alex', 'Ibarra, Luis', 'Jarvis, Kim', 'Kowalski, Pat', 'Larose, Devon', 'Mendes, Carla', 'Nguyen, Tri'];
const amounts = [6420, 5180, 4975, 4310, 3890, 3450, 3125, 2980, 2760, 2540, 2410, 2275, 2150, 2040];

const candidates = names.slice(0, 8).map((n, i) => ({ name: n, total: amounts[i], needsReason: i === 2 || i === 5, verifyFirst: i === 2 || i === 5, mail: i === 2 || i === 5 ? 'Address not verified' : 'Address verified' }));
const blocked = [
  { name: 'Ortiz, Ben', total: 3010, why: 'No SSN on file', link: 'Tax record' },
  { name: 'Vance, Toni', total: 2860, why: 'Name and SSN are not verified', link: 'Tax record' },
  { name: 'Pruitt, Lee', total: 2620, why: 'No mailing address', link: 'Fix address' },
  { name: 'Quinlan, Robin', total: 2200, why: 'SSN is shared with another bowler', link: 'Tax record' },
  { name: 'Santangelo-Fitzgerald, Morgan', total: 2090, why: 'Last name is over 20 characters', link: 'Tax record' }];
const leftOut = [['Tran, Vic', 2300, 'Deceased'], ['Unger, Max', 2050, 'Not a U.S. person']];

const drafts = names.slice(0, 10).map((n, i) => ({ name: n, total: amounts[i], stale: [] }));
const staleDrafts = drafts.map((d, i) => i === 1 ? { ...d, stale: ['Amount changed: now $5,430.00'] } : i === 4 ? { ...d, stale: ['Address changed', 'Email changed'] } : d);

const R = (i, status, tone, sub, acts = []) => ({ name: names[i], total: amounts[i], status, tone, sub, acts });
const filed = [
  R(0, 'Filed', 'info', 'Email sent; waiting for consent', ['mail']),
  R(1, 'Filed', 'info', 'Email sent; waiting for consent', ['mail']),
  R(2, 'Filed', 'info', 'Mail ordered Jan 18'),
  R(3, 'Accepted', 'good', 'Consented online'),
  R(4, 'Accepted', 'good', 'Mail ordered Jan 25'),
  R(5, 'Rejected', 'bad', 'IRS rejected the SSN (R00-000024). Fix it, then prepare again.', ['record']),
  R(6, 'Error', 'bad', 'TaxBandits refused the first name. Prepare again after fixing it.', ['record']),
  R(7, 'Checking with TaxBandits', 'warn', 'The website asks again every few minutes'),
  R(8, 'Accepted', 'good', 'Correct in TaxBandits: earnings changed to $2,910.00', ['corrected']),
  R(9, 'Accepted', 'good', 'Consented online')];

const S = {
  notready:  { label: '1. Year not ready / before Jan 1', today: 'Dec 16', cand: candidates, blocked, ready: false, open: false, drafts: [], filed: [] },
  ready:     { label: '2. Ready to prepare', today: 'Jan 8', cand: candidates, blocked, drafts: [], filed: [] },
  preparing: { label: '3. Preparing (progress)', today: 'Jan 8', cand: candidates, blocked, drafts: [], filed: [], running: { verb: 'Preparing', done: 7, of: 12 } },
  prepared:  { label: '4. Prepared, with 2 errors', today: 'Jan 8', cand: [{ ...candidates[2], error: 'TaxBandits refused the last name' }, { ...candidates[5], error: 'TaxBandits refused the ZIP code' }], blocked, drafts, filed: [], note: ['warn', '10 prepared, 2 had errors.'] },
  drafts:    { label: '5. Drafts all current', today: 'Jan 12', cand: [], blocked, drafts, filed: [] },
  stale:     { label: '6. Some drafts out of date', today: 'Jan 14', cand: [], blocked, drafts: staleDrafts, filed: [] },
  nocredit:  { label: '7. Send failed: no credit', today: 'Jan 15', cand: [], blocked, drafts: drafts.slice(4), filed: filed.slice(0, 4), note: ['bad', 'TaxBandits credit ran out. Some may already have been sent. Add credit in TaxBandits, then file the drafts that are left.'] },
  unknown:   { label: '8. Send result unknown', today: 'Jan 15', cand: [], blocked, drafts: [], filed: drafts.map((d, i) => R(i, 'Checking with TaxBandits', 'warn', 'Sent; no answer yet')), note: ['warn', 'TaxBandits did not answer. The website is checking what was sent. Do not send again; you do not need to do anything.'] },
  after:     { label: '9. After filing, mixed results', today: 'Jan 26', cand: [{ ...candidates[5], error: 'Rejected: the IRS did not accept the SSN (R00-000024)' }, { ...candidates[6], error: 'Error: TaxBandits refused the first name', needsReason: false }], blocked: blocked.slice(0, 2), drafts: [], filed: filed.filter(f => f.tone !== 'bad') },
  late:      { label: '10. Filed, plus late bowlers', today: 'Jan 28', cand: [{ name: names[10], total: amounts[10], mail: 'Address verified' }, { name: names[11], total: amounts[11], mail: 'Address verified' }], blocked: [], drafts: [], filed: filed.slice(0, 5) },
  nobody:    { label: '11. Nobody to file', today: 'Jan 8', cand: [], blocked: [], drafts: [], filed: [], empty: true },
  error:     { label: '12. Page fails to load', today: 'Jan 8', fail: true }
};

let key = 'ready', viewOnly = false, needCode = true, tab = null, stage = null;
const st = () => S[key];
const stateReason = () => st().ready === false ? '2026 is not ready: 2 checks fail.' : st().open === false ? 'Preparing opens January 1.' : st().running ? 'Wait for the current action to finish.' : '';

const btn = (label, act, { pri, off, small } = {}) => `<button type="button" class="btn${pri ? ' pri' : ''}${small ? ' rowbtn' : ''}" data-act="${act}"${off ? ' aria-disabled="true"' : ''}>${label}</button>`;
const pill = (t, tone) => `<span class="pill ${tone}">${t}</span>`;

function dates() {
  const d = st().today, n = d.startsWith('Dec') ? 0 : +d.split(' ')[1];
  const sent = st().filed && st().filed.length && !st().drafts.length;
  const li = (date, what, cls) => `<li class="${cls}"><b>${date}</b><span>${what}</span></li>`;
  return `<ol class="dates" aria-label="Deadlines for tax year 2026">
    ${li('Jan 25, 2027', 'Copies are mailed to anyone who has not consented', n > 25 ? 'done' : n > 0 && sent ? 'next' : '')}
    ${li('Jan 31, 2027, 10:00 AM EST', 'Send to TaxBandits by this time', sent ? 'done' : 'next')}
    ${li('Mar 31, 2027', 'IRS filing deadline', '')}</ol>`;
}

function progress() {
  const r = st().running; if (!r) return '';
  return `<section class="sheet progress" aria-live="polite"><h2>${r.verb} ${r.of} returns</h2><div class="lane" role="progressbar" aria-valuemin="0" aria-valuemax="${r.of}" aria-valuenow="${r.done}" aria-label="${r.verb}"><i style="width:${r.done / r.of * 100}%"></i></div><p class="muted small">${r.done} of ${r.of} done. You can leave this page; the work carries on.</p></section>`;
}
const banner = () => st().note ? `<div class="note ${st().note[0]}" role="status">${st().note[1]}</div>` : '';

function prepare() {
  const c = st().cand, off = stateReason();
  if (!c.length) return '';
  const acts = !viewOnly;
  const rows = c.map((r, i) => `<tr class="${r.error ? 'flag' : ''}">
    <td><a href="#">${r.name}</a>${r.error ? `<span class="sub bad">${r.error}${viewOnly ? '' : '. <a href="#" target="_blank">Tax record</a>'}</span>` : r.verifyFirst ? '<span class="sub warn">Address not verified. <a href="#">Verify it first?</a></span>' : ''}</td>
    <td class="r">${money(r.total)}</td>
    <td>${pill('Verified', 'good')}</td>
    <td class="wide">${r.mail}</td>
    <td class="wide">${r.needsReason && acts ? `<input type="text" class="reason" data-dirty aria-label="Reason for filing ${r.name} without a verified SSN" placeholder="Why is this address right?">` : '<span class="muted">Not needed</span>'}</td></tr>`).join('');
  const phoneReasons = acts ? c.filter(r => r.needsReason).map(r => `<p><label class="small">Why is the address for ${r.name} right?<br><input type="text" data-dirty style="width:100%"></label></p>`).join('') : '';
  return `<section class="sheet" aria-labelledby="h-prep"><div class="sec-head"><h2 id="h-prep">Ready to prepare <span class="count">${c.length}</span></h2><p>Preparing makes a draft in TaxBandits. Nothing goes to the IRS or the bowler yet.</p></div>
    <div class="scroll"><table class="t"><thead><tr><th>Bowler</th><th class="r">Total</th><th>SSN</th><th class="wide">Address</th><th class="wide">Reason</th></tr></thead><tbody>${rows}</tbody></table></div>
    ${phoneReasons ? `<div class="only-phone pad">${phoneReasons}</div>` : ''}
    ${acts ? `<div class="sec-foot"><span class="why">${off}</span><span class="acts">${btn(`Prepare ${c.length} ${c.length === 1 ? 'return' : 'returns'}`, 'prepare', { pri: true, off: !!off })}</span></div>` : ''}</section>`;
}

function blockedSec() {
  const b = st().blocked;
  const left = st().empty ? '' : `<details class="left"><summary>${leftOut.length} bowlers are left out</summary><ul>${leftOut.map(l => `<li>${l[0]}, ${money(l[1])}: ${l[2]}</li>`).join('')}</ul></details>`;
  if (!b.length) return '';
  return `<section class="sheet" aria-labelledby="h-block"><div class="sec-head"><h2 id="h-block">Cannot be prepared yet <span class="count bad">${b.length}</span></h2><p>Fix each one, then prepare. Links open in a new tab, so typed reasons stay here.</p></div>
    <div class="scroll"><table class="t"><thead><tr><th>Bowler</th><th class="r">Total</th><th>What is wrong</th></tr></thead><tbody>${b.map(r => `<tr><td>${r.name}</td><td class="r">${money(r.total)}</td><td>${r.why}. ${viewOnly ? '' : `<a href="#" target="_blank">${r.link}<span class="sr"> for ${r.name}, opens in a new tab</span></a>`}</td></tr>`).join('')}</tbody></table></div>${left}</section>`;
}

function draftsSec() {
  const d = st().drafts; if (!d.length) return '';
  const stale = d.filter(x => x.stale.length).length, off = stale ? `${stale} drafts are out of date. Discard them and prepare again.` : st().running ? 'Wait for the current action to finish.' : '';
  return `<section class="sheet" aria-labelledby="h-draft"><div class="sec-head"><h2 id="h-draft">Drafts, not sent <span class="count">${d.length}</span></h2><p>Check names and amounts. Filing sends them to the IRS and each bowler.</p></div>
    <div class="scroll"><table class="t"><thead><tr><th>Bowler</th><th class="r">Total</th><th>Status</th>${viewOnly ? '' : '<th class="wide"><span class="sr">Actions</span></th>'}</tr></thead><tbody>${d.map(r => `<tr class="${r.stale.length ? 'flag' : ''}"><td><a href="#">${r.name}</a></td><td class="r">${money(r.total)}</td><td>${r.stale.length ? pill('Out of date', 'warn') + r.stale.map(s => `<span class="sub warn">${s}</span>`).join('') : pill('Prepared', 'info')}</td>${viewOnly ? '' : `<td class="acts wide">${btn('Discard', 'discard', { small: true })}</td>`}</tr>${viewOnly ? '' : `<tr class="more"><td colspan="3">${btn('Discard', 'discard', { small: true })}</td></tr>`}`).join('')}</tbody></table></div>
    ${viewOnly ? '' : `<div class="sec-foot">${btn('Discard all drafts', 'discardall')}<span class="acts"><span class="why">${off}</span>${btn(`File ${d.length} returns`, 'file', { pri: true, off: !!off })}</span></div>`}</section>`;
}

function filedSec() {
  const f = st().filed; if (!f.length) return '';
  const act = (a, r) => viewOnly ? '' : a === 'mail' ? btn('Mail a copy', 'mail', { small: true }) : a === 'corrected' ? btn('Marked corrected', 'corrected', { small: true }) : `<a href="#">Tax record</a>`;
  return `<section class="sheet" aria-labelledby="h-filed"><div class="sec-head"><h2 id="h-filed">Sent <span class="count">${f.length}</span></h2><p>Bowlers who have not consented to online delivery by January 25 are mailed a copy.</p></div>
    <div class="scroll"><table class="t"><thead><tr><th>Bowler</th><th class="r">Total</th><th>Status</th><th class="wide"><span class="sr">Actions</span></th></tr></thead><tbody>${f.map(r => { const a = r.acts.map(x => act(x, r)).join(''); return `<tr><td><a href="#">${r.name}</a></td><td class="r">${money(r.total)}</td><td>${pill(r.status, r.tone)}<span class="sub ${r.sub.startsWith('Correct in') ? 'warn' : ''}">${r.sub}</span></td><td class="acts wide">${a}</td></tr>${a ? `<tr class="more"><td colspan="3">${a}</td></tr>` : ''}`; }).join('')}</tbody></table></div></section>`;
}

const nothing = () => `<section class="sheet empty"><h2>Nobody needs a 1099 for 2026</h2><p>No bowler reached the threshold. <a href="#">See Earnings</a>.</p></section>`;
const none = text => `<section class="sheet empty"><p>${text}</p></section>`;
const problems = () => (st().drafts || []).filter(d => d.stale.length).length + (st().cand || []).filter(c => c.error).length + (st().filed || []).filter(f => f.sub.startsWith('Correct in')).length;

function body() {
  const s = st();
  if (s.fail) return `<section class="sheet empty"><h2>The filing page did not load</h2><p>Nothing was changed or sent. Try again.</p><p style="margin-top:12px">${btn('Try again', 'retry')}</p></section>`;
  const top = dates() + banner();
  if (s.empty) return top + nothing();
  if (layout === 'stacked') return top + `<div class="stack-y">${progress()}${prepare()}${blockedSec()}${draftsSec()}${filedSec()}</div>`;
  const toPrepare = s.cand.length + s.blocked.length;
  const def = s.drafts.length ? 'drafts' : s.filed.length && !s.running && !s.cand.length ? 'sent' : 'prepare';
  const panes = {
    prepare: () => prepare() + blockedSec() || none('Nothing is waiting to be prepared.'),
    drafts: () => draftsSec() || none('There are no drafts. Prepare returns first.'),
    sent: () => filedSec() || none('Nothing has been sent for 2026.')
  };
  if (layout === 'tabs') {
    const t = tab || def;
    const tb = (k, label, n, bad) => `<button type="button" role="tab" aria-selected="${t === k}" data-tab="${k}">${label}<span class="count${bad ? ' bad' : ''}">${n}</span></button>`;
    return top + progress() + `<div class="tabs" role="tablist">${tb('prepare', 'Review', toPrepare, s.blocked.length)}${tb('drafts', 'Drafts', s.drafts.length, s.drafts.some(d => d.stale.length))}${tb('sent', 'Sent', s.filed.length, false)}</div><div class="stack-y">${panes[t]()}</div>`;
  }
  const g = stage || def;
  const stg = (k, n, label, sum) => `<button type="button" role="tab" aria-selected="${g === k}" data-stage="${k}"><span class="corner">${n}</span><b>${label}</b><span class="s">${sum}</span></button>`;
  const stale = s.drafts.filter(d => d.stale.length).length, bad = s.cand.filter(c => c.error).length;
  return top + progress() + `<div class="stages" role="tablist">
    ${stg('prepare', 1, 'Prepare', toPrepare ? `${s.cand.length} ready${bad ? ` (${bad} failed)` : ''}, ${s.blocked.length} blocked` : 'Nothing waiting')}
    ${stg('drafts', 2, 'Check and file', s.drafts.length ? `${s.drafts.length} drafts${stale ? `, ${stale} out of date` : ''}` : 'No drafts')}
    ${stg('sent', 3, 'Follow up', s.filed.length ? `${s.filed.length} sent` : 'Nothing sent')}</div><div class="stack-y">${panes[g]()}</div>`;
}

function render() {
  $('#page').innerHTML = body();
  const s = st(), p = problems();
  $('#ready').innerHTML = s.fail ? '' : s.ready === false ? '<span class="pill bad">Not ready: 2 checks</span>' : '<span class="pill good">Ready</span>';
  $('#today').textContent = `Sample date: ${s.today || ''}. Home line for this state: "${p ? `${p} 1099 ${p === 1 ? 'return needs' : 'returns need'} attention` : 'no line'}".`;
}

function modal(html, onOk) {
  const v = document.createElement('div'); v.className = 'veil';
  v.innerHTML = `<div class="modal" role="dialog" aria-modal="true" aria-label="Confirm">${html}</div>`;
  document.body.append(v);
  const close = () => v.remove();
  v.addEventListener('click', e => { const a = e.target.closest('[data-m]'); if (!a || a.getAttribute('aria-disabled') === 'true') return; close(); if (a.dataset.m === 'ok') onOk(); });
  v.addEventListener('keydown', e => e.key === 'Escape' && close());
  (v.querySelector('input') || v.querySelector('button')).focus();
  return v;
}
const buttons = (ok, cls = 'pri', off) => `<div class="btns"><button type="button" class="btn" data-m="no">Cancel</button><button type="button" class="btn ${cls}" data-m="ok"${off ? ' aria-disabled="true"' : ''}>${ok}</button></div>`;
/* Asks for a code only when the last one is older than 15 minutes. */
function withCode(run) {
  if (!needCode) return run();
  modal(`<h2>Enter your two-factor code</h2><p class="small muted">Your last code was more than 15 minutes ago.</p><input type="text" inputmode="numeric" maxlength="6" aria-label="Six-digit code">${buttons('Continue')}`, () => { needCode = false; $('#code').checked = false; run(); });
}
const go = k => { key = k; tab = stage = null; $('#state').value = k; render(); };

const actions = {
  prepare: () => withCode(() => { go('preparing'); setTimeout(() => key === 'preparing' && go('prepared'), 2500); }),
  file: () => {
    const n = st().drafts.length;
    const v = modal(`<h2>File ${n} returns for 2026?</h2><p class="small">This sends them to the IRS. Bowlers with an email get one; the rest are mailed a copy. It cannot be undone here.</p><label class="small">Type ${n} to confirm<input type="text" inputmode="numeric"></label>${buttons(`File ${n} returns`, 'danger', true)}`,
      () => withCode(() => go('after')));
    v.querySelector('input').addEventListener('input', e => v.querySelector('[data-m=ok]').setAttribute('aria-disabled', e.target.value.trim() !== String(n)));
  },
  discard: () => modal(`<h2>Discard this draft?</h2><p class="small">It is removed from TaxBandits. The bowler can be prepared again.</p>${buttons('Discard draft', 'danger')}`, () => withCode(() => {})),
  discardall: () => modal(`<h2>Discard all ${st().drafts.length} drafts?</h2><p class="small">They are removed from TaxBandits. Nothing has been sent.</p>${buttons('Discard all drafts', 'danger')}`, () => withCode(() => go('ready'))),
  mail: () => modal(`<h2>Mail a paper copy?</h2><p class="small">TaxBandits charges for each mailed copy. It goes to the address on the return.</p>${buttons('Mail a copy')}`, () => withCode(() => {})),
  corrected: () => modal(`<h2>Mark this return corrected?</h2><p class="small">Do this only after you have filed the correction in TaxBandits.</p>${buttons('Marked corrected')}`, () => withCode(() => {})),
  retry: () => go('ready')
};

document.addEventListener('DOMContentLoaded', () => {
  const sel = $('#state');
  sel.innerHTML = Object.entries(S).map(([k, v]) => `<option value="${k}">${v.label}</option>`).join('');
  sel.value = key;
  sel.addEventListener('change', () => go(sel.value));
  $('#viewonly').addEventListener('change', e => { viewOnly = e.target.checked; render(); });
  $('#code').addEventListener('change', e => { needCode = e.target.checked; });
  document.addEventListener('click', e => {
    if (e.target.closest('.veil')) return;
    const a = e.target.closest('[data-act],[data-tab],[data-stage]');
    if (a) { if (a.getAttribute('aria-disabled') === 'true') return; if (a.dataset.tab) { tab = a.dataset.tab; render(); } else if (a.dataset.stage) { stage = a.dataset.stage; render(); } else actions[a.dataset.act](); return; }
    if (e.target.closest('a[href="#"]')) e.preventDefault();
  });
  render();
});
})();
