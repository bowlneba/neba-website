/* Mockup scaffolding: draws the chosen frame around #page, and the reviewer bar. Throwaway; not how the portal is built. */
(function () {
  const q = new URLSearchParams(location.search);
  const b = document.body;
  const SHELLS = { a: 'A: navy sidebar', b: 'B: site-blue bar', c: 'C: icon rail', d: 'D: gold line' };
  const WHO = { both: 'People and Tax', people: 'People only', tax: 'Tax only', none: 'No modules' };
  // Group names are placeholders until the product owner settles them.
  const NAV = [
    { g: 'People', i: 'groups', k: 'people', m: [['addresses', 'Addresses', 'home_pin', 'list-1.html']] },
    { g: 'Tax', i: 'receipt_long', k: 'tax', m: [['matching', 'Name and SSN matching', 'how_to_reg', 'detail-1.html'], ['filing', '1099 review and filing', 'task', 'detail-2.html'], ['pay', 'Pay for work', 'payments', 'blocked-actions.html']] },
  ];
  const FUTURE = [
    { g: 'Season', i: 'calendar_month', k: 'both', m: [['season', 'Season overview', 'monitoring', 'dash-season.html'], ['day', 'Tournament day', 'sports_score', 'dash-tournament-day.html']] },
    { g: 'Members', i: 'badge', k: 'both', m: [['members', 'Membership', 'groups', 'dash-members.html']] },
    { g: 'System', i: 'dns', k: 'both', m: [['system', 'System health', 'vital_signs', 'dash-system.html']] },
  ];
  const IMG = '../../../src/Neba.Website.Server/wwwroot/images/neba-logo.png';
  const P = window.P = {
    shell: Object.hasOwn(SHELLS, q.get('shell')) ? q.get('shell') : 'a',
    who: Object.hasOwn(WHO, q.get('who')) ? q.get('who') : 'both',
    state: q.get('state') || (b.dataset.states || '').split(',')[0].split(':')[0],
    esc: s => String(s).replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c])),
    // Home's lines: a count, a label and a link. Nothing else, as the plan requires.
    lines: [
      { g: 'people', m: 'Addresses', n: 12, one: 'address needs verification', many: 'addresses need verification', href: 'list-1.html' },
      { g: 'people', m: 'Addresses', n: 2, one: 'address could not be sent to the software', many: 'addresses could not be sent to the software', href: 'list-1.html' },
      { g: 'tax', m: 'Name and SSN matching', n: 31, one: 'SSN is not checked yet', many: 'SSNs are not checked yet', href: 'detail-1.html' },
      { g: 'tax', m: 'Name and SSN matching', n: 3, one: 'match failed', many: 'matches failed', href: 'detail-1.html' },
      { g: 'tax', m: 'Name and SSN matching', n: 1, one: 'name differs from the software', many: 'names differ from the software', href: 'detail-1.html' },
      { g: 'tax', m: '1099 review and filing', n: 4, one: 'thing keeps 2026 from being ready', many: 'things keep 2026 from being ready', href: 'detail-2.html' },
      { g: 'tax', m: 'Pay for work', n: 5, one: 'person paid last year has no amount for 2026', many: 'people paid last year have no amount for 2026', href: 'blocked-actions.html' },
    ],
    visible() { return this.state === 'none' ? [] : this.lines.filter(l => this.who === 'both' || l.g === this.who); },
    modules() { const m = new Map(); this.lines.filter(l => this.who === 'both' || l.g === this.who).forEach(l => { if (!m.has(l.m)) m.set(l.m, { m: l.m, g: l.g, lines: [] }); m.get(l.m).lines.push(l); }); return [...m.values()]; },
    text: l => l.n === 1 ? l.one : l.many,
    onchange() {},
  };
  const opts = (o, v) => Object.entries(o).map(([k, t]) => `<option value="${k}"${k === v ? ' selected' : ''}>${t}</option>`).join('');
  const page = document.getElementById('page');
  function nav() {
    const groups = (b.dataset.nav === 'future' ? NAV.concat(FUTURE) : NAV).filter(g => P.who !== 'none' && (P.who === 'both' || g.k === P.who));
    const link = ([k, t, i, h]) => `<a class="nav" href="${P.esc(h)}?shell=${P.esc(P.shell)}&who=${P.esc(P.who)}"${b.dataset.active === k ? ' aria-current="page"' : ''}><span class="ms" aria-hidden="true">${i}</span>${t}</a>`;
    const home = P.who === 'none' ? '' : link(['home', 'Home', 'home', b.dataset.home || 'home-1.html']);
    const brand = `<div class="brand"><img src="${IMG}" alt="">Management</div>`;
    if (P.shell === 'c') {
      const cur = groups.find(g => g.m.some(m => m[0] === b.dataset.active)) || groups[0];
      return `${brand}<div class="rail">${groups.map(g => `<button type="button" aria-pressed="${g === cur}" data-g="${g.g}"><span class="ms" aria-hidden="true">${g.i}</span>${g.g}</button>`).join('')}</div><div class="panel">${home}${groups.map(g => `<div data-panel="${g.g}"${g === cur ? '' : ' hidden'}><h2>${g.g}</h2>${g.m.map(link).join('')}</div>`).join('')}</div>`;
    }
    return brand + home + groups.map(g => `<h2>${g.g}</h2>${g.m.map(link).join('')}`).join('');
  }
  const bare = b.dataset.frame === 'none';
  let shell;
  if (!bare) {
    shell = document.createElement('div');
    shell.className = 'shell';
    shell.innerHTML = `<header class="bar"><button class="menu-btn" type="button" aria-label="Open menu" aria-expanded="false"><span class="ms" aria-hidden="true">menu</span></button><img class="brandlet" src="${IMG}" alt="NEBA"><span class="name brandlet">Management</span><a class="back push" href="entry.html"><span class="ms" aria-hidden="true">arrow_back</span><span>Back to BowlNEBA</span></a><button class="who" type="button" aria-label="Account menu"><span class="ms" aria-hidden="true">account_circle</span></button></header><div class="backdrop"></div><nav class="side" aria-label="Management"></nav><main class="main" id="main" tabindex="-1"></main><footer class="foot">v1.5.0</footer>`;
    b.prepend(shell);
    shell.querySelector('.main').append(page);
    if (b.dataset.idea !== undefined) page.insertAdjacentHTML('afterbegin', `<p class="idea"><strong>Idea only.</strong> Not built in #293 and not part of v1.5.0.${b.dataset.idea ? ' ' + b.dataset.idea : ''}</p>`);
    const btn = shell.querySelector('.menu-btn'), side = shell.querySelector('.side');
    const set = o => { b.classList.toggle('drawer-open', o); btn.setAttribute('aria-expanded', o); shell.querySelector('.main').inert = o; if (o) (side.querySelector('a, button') || side).focus(); else btn.focus(); };
    btn.onclick = () => set(true);
    shell.querySelector('.backdrop').onclick = () => set(false);
    document.addEventListener('keydown', e => { if (e.key === 'Escape' && b.classList.contains('drawer-open')) set(false); });
    side.addEventListener('click', e => { const r = e.target.closest('[data-g]'); if (!r) return; side.querySelectorAll('[data-g]').forEach(x => x.setAttribute('aria-pressed', x === r)); side.querySelectorAll('[data-panel]').forEach(x => x.hidden = x.dataset.panel !== r.dataset.g); });
  }
  function draw() { b.dataset.shell = P.shell; if (shell) shell.querySelector('.side').innerHTML = nav(); P.onchange(); }
  const rv = document.createElement('div');
  rv.className = 'review';
  const states = Object.fromEntries((b.dataset.states || '').split(',').filter(Boolean).map(s => s.split(':')));
  rv.innerHTML = `<a href="index.html">All mockups</a><strong>${document.title.split(' - ')[0]}</strong>` + (bare ? '' : `<label>Frame <select data-k="shell">${opts(SHELLS, P.shell)}</select></label><label>Signed in with <select data-k="who">${opts(WHO, P.who)}</select></label>`) + (b.dataset.states ? `<label>Show <select data-k="state">${opts(states, P.state)}</select></label>` : '');
  b.append(rv);
  rv.addEventListener('change', e => { P[e.target.dataset.k] = e.target.value; q.set(e.target.dataset.k, e.target.value); try { history.replaceState(null, '', '?' + q); } catch { /* file pages may refuse; the switch still works */ } draw(); });
  document.addEventListener('click', e => { const t = e.target.closest('[aria-disabled=true]'); if (t) e.preventDefault(); });
  const tip = Object.assign(document.createElement('div'), { id: 'tip' }); b.append(tip);
  const move = (t, x, y) => { tip.textContent = t; tip.style.display = 'block'; tip.style.left = Math.min(x + 14, innerWidth - 270) + 'px'; tip.style.top = (y + 16) + 'px'; };
  document.addEventListener('pointermove', e => { const t = e.target.closest && e.target.closest('[data-tip]'); if (t) move(t.dataset.tip, e.clientX, e.clientY); else tip.style.display = 'none'; });
  document.addEventListener('focusin', e => { const t = e.target.closest && e.target.closest('[data-tip]'); if (t) { const r = t.getBoundingClientRect(); move(t.dataset.tip, r.left, r.bottom); } });

  const C = ['#3E4FD9', '#B98C2D', '#0F8A6B'];
  const fmt = n => n.toLocaleString('en-US');
  const table = (labels, series) => `<details class="tbl"><summary>Show as a table</summary><div class="scroll"><table class="t"><thead><tr><th></th>${series.map(s => `<th>${s.name}</th>`).join('')}</tr></thead><tbody>${labels.map((l, i) => `<tr><td>${l}</td>${series.map(s => `<td class="num">${s.v[i] == null ? '' : fmt(s.v[i])}</td>`).join('')}</tr>`).join('')}</tbody></table></div></details>`;
  const legend = s => s.length < 2 ? '' : `<div class="legend">${s.map((x, i) => `<span><i style="background:${C[i]}"></i>${x.name}</span>`).join('')}</div>`;
  P.bars = (id, labels, series, o = {}) => {
    const W = o.w || 640, H = o.h || 220, L = 44, B = 24, T = 16, max = o.max, x0 = (W - L) / labels.length, bw = Math.min(24, (x0 - 10) / series.length - 2);
    const y = v => T + (H - T - B) * (1 - v / max);
    let s = '';
    for (let i = 0; i <= 4; i++) { const v = max * i / 4; s += `<line x1="${L}" x2="${W}" y1="${y(v)}" y2="${y(v)}" stroke="#e6e9ef"/><text x="${L - 8}" y="${y(v) + 4}" text-anchor="end">${fmt(v)}</text>`; }
    labels.forEach((l, i) => { const cx = L + x0 * i + x0 / 2, tot = series.length * (bw + 2) - 2; s += `<text x="${cx}" y="${H - 6}" text-anchor="middle">${l}</text>`; series.forEach((d, k) => { const v = d.v[i]; if (v == null) return; const x = cx - tot / 2 + k * (bw + 2), h = H - B - y(v), r = Math.min(4, h); s += `<path tabindex="0" data-tip="${fmt(v)} ${d.name}\n${l}" fill="${C[k]}" d="M${x} ${H - B}v${-(h - r)}q0 ${-r} ${r} ${-r}h${bw - 2 * r}q${r} 0 ${r} ${r}v${h - r}z"/>`; if (o.label && o.label.includes(i)) s += `<text class="v" x="${x + bw / 2}" y="${y(v) - 5}" text-anchor="middle">${fmt(v)}</text>`; }); });
    document.getElementById(id).innerHTML = `<div class="chart">${legend(series)}<svg viewBox="0 0 ${W} ${H}" role="img" aria-label="${o.alt || ''}">${s}</svg></div>${table(labels, series)}`;
  };
  P.linesChart = (id, labels, series, o = {}) => {
    const W = o.w || 640, H = o.h || 220, L = 44, R = 46, B = 24, T = 12, max = o.max, min = o.min || 0;
    const x = i => L + (W - L - R) * i / (labels.length - 1), y = v => T + (H - T - B) * (1 - (v - min) / (max - min));
    let s = '';
    for (let i = 0; i <= 4; i++) { const v = min + (max - min) * i / 4; s += `<line x1="${L}" x2="${W - R}" y1="${y(v)}" y2="${y(v)}" stroke="#e6e9ef"/><text x="${L - 8}" y="${y(v) + 4}" text-anchor="end">${fmt(v)}</text>`; }
    labels.forEach((l, i) => { if (i % (o.every || 1) === 0) s += `<text x="${x(i)}" y="${H - 6}" text-anchor="middle">${l}</text>`; });
    series.forEach((d, k) => { const pts = d.v.map((v, i) => v == null ? null : [x(i), y(v)]).filter(Boolean), e = pts[pts.length - 1]; s += `<polyline fill="none" stroke="${C[k]}" stroke-width="2" stroke-linejoin="round" stroke-linecap="round" points="${pts.map(p => p.join()).join(' ')}"/><circle cx="${e[0]}" cy="${e[1]}" r="5" fill="${C[k]}" stroke="#fff" stroke-width="2"/><text class="v" x="${e[0] + 9}" y="${e[1] + 4}">${fmt(d.v.filter(v => v != null).pop())}</text>`; });
    labels.forEach((l, i) => { const w = (W - L - R) / (labels.length - 1); s += `<rect tabindex="0" class="hit" x="${x(i) - w / 2}" y="${T}" width="${w}" height="${H - T - B}" data-tip="${l}${series.map(d => d.v[i] == null ? '' : `\n${fmt(d.v[i])} ${d.name}`).join('')}"/>`; });
    document.getElementById(id).innerHTML = `<div class="chart">${legend(series)}<svg viewBox="0 0 ${W} ${H}" role="img" aria-label="${o.alt || ''}">${s}</svg></div>${table(labels, series)}`;
  };
  // Pages set P.onchange in their own script, which runs after this one.
  addEventListener('DOMContentLoaded', draw);
})();
