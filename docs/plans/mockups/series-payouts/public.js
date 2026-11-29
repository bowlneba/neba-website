// Public Series page. LAYOUT 1: standings section above the tournament cards. LAYOUT 2: Amount column in the Placement card.
(function () {
  const open = new Set();
  let state = 'finale';
  const $ = id => document.getElementById(id);

  function data() {
    const all = M.positions();
    const n = state === 'nofinale' ? 0 : M.FINALISTS;
    // Finale result: finishing order differs from the Placement order.
    const order = [2, 0, 3, 1].map((from, i) => ({ ...all[from], amount: M.AMOUNTS[i], shown: i + 1 }));
    const below = all.slice(n).map(r => ({ ...r, shown: r.pos }));
    const finalists = n === 0 ? [] : state === 'finale' ? order
      : all.slice(0, n).sort((a, b) => M.last(a.name).localeCompare(M.last(b.name))).map(r => ({ ...r, shown: null, amount: null, place: null, bowled: null }));
    return { finalists, below };
  }

  function table(rows, champion, label) {
    return `<div class="scroll"><table class="data compact" aria-label="${label}"><thead><tr><th>Position</th><th>Bowler</th><th class="amt">Amount</th><th>Tournament place</th><th>Bowled</th></tr></thead><tbody>${rows.map(r => `
      <tr class="${champion && r.shown === 1 ? 'champ' : ''}">
        <td class="num">${r.shown ? M.ord(r.shown) : '—'}</td>
        <td>${r.name}${r.shown ? '' : '<span class="tag in-finale">In the Finale</span>'}</td>
        <td class="amt">${M.money(r.amount)}</td>
        <td class="num" data-label="Tournament place">${r.place ? M.ord(r.place) : '—'}</td>
        <td data-label="Bowled">${r.bowled == null ? '—' : r.bowled ? 'Yes' : 'No'}</td>
      </tr>`).join('')}</tbody></table></div>`;
  }

  function group(key, title, note, sum, body) {
    const isOpen = open.has(key);
    return `<div class="grp"><button type="button" aria-expanded="${isOpen}" data-toggle="${key}">
      <span class="chev">${M.chev}</span><span><b>${title}</b><small>${note}</small></span><span class="sum">${sum}</span></button>
      ${isOpen ? `<div class="grp-body">${body}</div>` : ''}</div>`;
  }

  function groups() {
    const { finalists, below } = data();
    if (state === 'nofinale') return group('all', 'All positions', '1st to 20th, 20 bowlers', M.money(M.total(below)), table(below, true, 'Final standings'));
    const done = state === 'finale';
    return group('fin', done ? 'Finale' : 'In the Finale', done ? '1st to 4th, 4 bowlers' : '4 bowlers, listed by last name',
        done ? M.money(M.total(finalists)) : 'Not decided', table(finalists, done, 'Finalists'))
      + group('below', '5th to 20th', '16 bowlers', M.money(M.total(below)), table(below, false, 'Positions 5th to 20th'));
  }

  const totals = () => { const d = data(); return state === 'placement'
    ? ['Standings', 'Total paid so far', M.total(d.below)]
    : ['Final standings', 'Total paid', M.total(d.below) + M.total(d.finalists)]; };

  function placementAsToday() {
    return `<div class="scroll capped"><table class="data"><thead><tr><th>Position</th><th>Bowler</th><th>Tournament place</th><th>Bowled</th></tr></thead><tbody>${
      M.positions().map(r => `<tr><td class="num">${M.ord(r.pos)}</td><td>${r.name}</td><td class="num">${M.ord(r.place)}</td><td>${r.bowled ? 'Yes' : 'No'}</td></tr>`).join('')}</tbody></table></div>`;
  }

  function card(st) {
    const placement = st.kind === 'Placement';
    const waiting = placement && state === 'before';
    const key = 'st' + st.order;
    const isOpen = open.has(key);
    let body = '';
    if (isOpen) {
      if (!placement) body = M.stageTable(st);
      else if (window.LAYOUT === 2) {
        const [, label, sum] = totals();
        body = `<div class="card">${groups()}</div><div class="sumline"><span>${label}</span><span>${M.money(sum)}</span></div>`;
      } else body = placementAsToday();
    }
    const adv = placement && state === 'nofinale' ? 'Final standings' : st.adv;
    return `<li class="card pub"><div class="pub-top">
      <div><span class="kind-chip kind-${st.kind.toLowerCase()}">${st.kind}, tournament ${st.order}</span><h3><a href="#">${st.tournament}</a></h3><p class="meta">${st.date}</p></div>
      <div class="facts">${adv}</div>
      ${waiting ? '<span></span>' : `<button type="button" class="chev" aria-expanded="${isOpen}" aria-label="Results for tournament ${st.order}" data-toggle="${key}">${M.chev}</button>`}
    </div>${isOpen ? `<div class="panel-body">${body}</div>` : ''}</li>`;
  }

  function render() {
    const d = data();
    const champ = state === 'finale' ? d.finalists[0] : state === 'nofinale' ? d.below[0] : null;
    $('champion').innerHTML = champ ? `<div class="champion"><p>2025 Series Champion<strong>${champ.name}</strong></p><span class="money">${M.money(champ.amount)}</span></div>` : '';
    const [title, label, sum] = totals();
    $('standings').innerHTML = window.LAYOUT === 1 && state !== 'before'
      ? `<h2 class="group">${title}<span class="total">${label}<b>${M.money(sum)}</b></span></h2><div class="card">${groups()}</div>` : '';
    $('stages').innerHTML = [['Qualifying', 'Qualifying events', 'Top finishers enter the Series'], ['Survivor', 'Survivor rounds', 'Cut by the designated squad score'], ['Placement', 'Placement round', 'Ranked by tournament position']]
      .map(([kind, h, note]) => `<h2 class="group">${h} <span>${note}</span></h2><ol class="stack">${M.stages.filter(s => s.kind === kind).map(card).join('')}</ol>`).join('');
    $('finale').innerHTML = state === 'nofinale' ? '' : `<h2 class="group">Finale <span>Top 4 of the Placement Round</span></h2><div class="card pub"><b>Sat 9/27 at 2:00 PM</b>&ensp;<span class="muted">Callahan's Bowl-O-Rama, Seekonk, MA</span></div>`;
  }

  function reset() {
    open.clear();
    // With a Champion, only the Finale group is open. Layout 2 also opens the Placement card that holds it.
    if (state === 'finale') open.add('fin');
    if (state === 'nofinale') open.add('all');
    if (state === 'placement') open.add('below');
    if (window.LAYOUT === 2 && state !== 'before') open.add('st11');
    render();
  }

  document.addEventListener('click', e => {
    const b = e.target.closest('[data-toggle]');
    if (!b) return;
    const k = b.dataset.toggle;
    open.has(k) ? open.delete(k) : open.add(k);
    render();
    document.querySelector(`[data-toggle="${k}"]`)?.focus({ preventScroll: true });
  });
  $('state').addEventListener('change', e => { state = e.target.value; reset(); });
  reset();
})();
