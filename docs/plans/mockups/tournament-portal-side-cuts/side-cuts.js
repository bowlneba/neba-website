// Throwaway: one state, three layouts.
const cuts = [
  { id: 'w', name: 'Women', color: '#f9a6d8', who: 'Female bowlers' },
  { id: 'ss', name: 'Super Senior', color: '#9298fb', who: '60 and over' },
  { id: 'sr', name: 'Senior', color: '#fbf592', who: '50 and over' }];
const make = (w, ss, sr) => Object.fromEntries(Object.entries({ w, ss, sr }).map(([k, v]) =>
  [k, v ? { on: true, pri: v[0], ratio: v[1] } : { on: false, pri: null, ratio: 7 }]));
const presets = {
  'Singles': make([1, 7], [2, 7], [3, 7]), 'Seniors combined': make([1, 7], [2, 7], [2, 7]),
  'All combined': make([1, 7], [1, 7], [1, 7]), 'Empty side cut': make([1, 7], [3, 7], [2, 7]),
  'No Senior': make([1, 7], [2, 7]), 'None': make(), 'Finished': make([1, 7], [2, 7], [3, 7]) };
let preset = location.hash ? decodeURIComponent(location.hash.slice(1)) : 'Singles';
let s = structuredClone(presets[preset] || presets.Singles);
const option = document.body.dataset.option;
const locked = () => preset === 'Finished';
const dis = () => locked() ? 'disabled' : '';
const on = () => cuts.filter(c => s[c.id].on).sort((a, b) => s[a.id].pri - s[b.id].pri || cuts.indexOf(a) - cuts.indexOf(b));
const pools = () => [...new Set(on().map(c => s[c.id].pri))].map(p => on().filter(c => s[c.id].pri === p));
const sw = c => `<span class="sc-swatch" style="--cut:${c.color}"></span>`;
const ratio = (c, label) => `<span class="sc-ratio">1 in <input type="number" min="1" max="100" data-ratio="${c.id}" value="${s[c.id].ratio}" aria-label="${label} ratio" ${dis()}></span>`;
const use = c => `<label class="sc-name"><input type="checkbox" data-use="${c.id}" ${s[c.id].on ? 'checked' : ''} ${dis()}> ${sw(c)}${c.name}</label>`;
const pri = c => `<select data-pri="${c.id}" aria-label="${c.name} priority" ${dis()}>${[1, 2, 3].map(n => `<option ${s[c.id].pri === n ? 'selected' : ''}>${n}</option>`).join('')}</select>`;

function warning() {
  const a = s.ss, b = s.sr;
  return a.on && b.on && b.pri < a.pri
    ? `<p class="sc-warn" role="status"><strong>Super Senior will never have anyone.</strong> Everyone in it goes to ${s.w.on && s.w.pri <= b.pri ? 'Women and Senior' : 'Senior'} first.</p>` : '';
}

const layouts = {
  1: () => `<table class="sc-table"><thead><tr><th>Side cut</th><th>Priority</th><th>Ratio</th></tr></thead><tbody>${
    [...on(), ...cuts.filter(c => !s[c.id].on)].map(c => {
      const pool = s[c.id].on ? on().filter(x => s[x.id].pri === s[c.id].pri) : [];
      const shared = pool.length > 1;
      let cell = '';
      if (s[c.id].on && !shared) cell = `<td>${ratio(c, c.name)}</td>`;
      else if (shared && pool[0] === c) cell = `<td class="sc-shared" rowspan="${pool.length}"><span class="sc-phone">Ratio for ${pool.map(x => x.name).join(' and ')}: </span>${ratio(c, 'Combined')}<br><span class="sc-who">Combined: one pool</span></td>`;
      else if (!s[c.id].on) cell = '<td colspan="2" class="sc-who">Not in this tournament</td>';
      return `<tr class="${s[c.id].on ? '' : 'sc-off'}"><td>${use(c)}<br><span class="sc-who">${c.who}</span>${shared ? `<span class="sc-phone">Combined with ${pool.filter(x => x !== c).map(x => x.name).join(' and ')}</span>` : ''}</td>${s[c.id].on ? `<td class="sc-pri"><span class="sc-phone">Priority</span> ${pri(c)}</td>` : ''}${cell}</tr>`;
    }).join('')}</tbody></table><p class="sc-note">A bowler goes to the lowest priority number they fit. Give side cuts the same number to combine them.</p>`,

  2: () => {
    const list = pools();
    const unused = cuts.filter(c => !s[c.id].on);
    return `<p class="sc-note">A bowler goes to the first box they fit.</p><ol class="sc-pools">${list.map((pool, i) => `
      <li class="sc-pool ${pool.length > 1 ? 'sc-combined' : ''}"><span class="sc-rank">${i + 1}</span>
        <div class="sc-members">${pool.map(c => `<div class="sc-member"><span class="sc-name">${sw(c)}${c.name}</span><span class="sc-who">${c.who}</span>
          ${pool.length > 1 ? `<button type="button" class="sc-btn" data-split="${c.id}" ${dis()}>Separate</button>` : ''}
          <button type="button" class="sc-btn" data-drop="${c.id}" ${dis()}>Remove</button></div>`).join('')}</div>
        <div>${ratio(pool[0], pool.length > 1 ? 'Combined' : pool[0].name)}</div>
        <div class="sc-moves">
          <button type="button" class="sc-btn" data-up="${i}" ${i === 0 || locked() ? 'disabled' : ''}>Move up</button>
          <button type="button" class="sc-btn" data-down="${i}" ${i === list.length - 1 || locked() ? 'disabled' : ''}>Move down</button>
          ${i > 0 ? `<button type="button" class="sc-btn" data-join="${i}" ${dis()}>Combine with the one above</button>` : ''}</div></li>`).join('')}</ol>
      ${list.length ? '' : '<p class="sc-note">This tournament has no side cuts.</p>'}
      ${unused.length ? `<div class="sc-unused">Add: ${unused.map(c => `<button type="button" class="sc-btn" data-add="${c.id}" ${dis()}>${sw(c)}${c.name}</button>`).join('')}</div>` : ''}`;
  },

  3: () => `<div>${cuts.map(c => {
      const shared = s[c.id].on ? on().filter(x => x !== c && s[x.id].pri === s[c.id].pri) : [];
      return `<div class="sc-line">${use(c)}${s[c.id].on ? `<label>Priority ${pri(c)}</label>${ratio(c, c.name)}
        ${shared.length ? `<span class="sc-who">Combined with ${shared.map(x => x.name).join(' and ')}</span>` : ''}` : `<span class="sc-who">${c.who}</span>`}</div>`;
    }).join('')}</div>`
};

function preview() {
  // The real page gets these rows from the server, built from the side cuts' own rules.
  const people = [['Woman, under 50', ['w']], ['Woman, 50 to 59', ['w', 'sr']], ['Woman, 60 and over', ['w', 'ss', 'sr']],
    ['Man, under 50', []],    ['Man, 50 to 59', ['sr']], ['Man, 60 and over', ['ss', 'sr']]];
  return `<aside class="sc-preview"><h2>Who goes where</h2><ul>${people.map(([who, fits]) => {
    const c = on().find(x => fits.includes(x.id));
    const combined = c && on().filter(x => s[x.id].pri === s[c.id].pri).length > 1;
    return `<li><span>${who}</span><strong>${c ? sw(c) + c.name + (combined ? ' (combined)' : '') : 'No side cut'}</strong></li>`;
  }).join('')}</ul></aside>`;
}

function draw() {
  const panel = document.getElementById('panel');
  const body = `${locked() ? '<p class="sc-locked">This tournament is Completed, so its side cuts cannot change.</p>' : ''}${warning()}${layouts[option]()}
    <p class="sc-note">Changes here do not reach the management software.</p>
    ${locked() ? '' : '<div><button type="button" class="neba-btn neba-btn-primary">Save side cuts</button></div>'}`;
  panel.className = 'sc-panel' + (option !== '2' ? ' sc-wide' : '');
  panel.innerHTML = option !== '2' ? `<div class="sc-panel">${body}</div>${preview()}` : body;
  document.querySelectorAll('[data-preset]').forEach(b => b.setAttribute('aria-pressed', b.dataset.preset === preset));
}

// Priorities are box positions in layout 2.
const renumber = list => list.forEach((pool, i) => pool.forEach(c => s[c.id].pri = i + 1));
const share = (c) => { const mate = on().find(x => x !== c && s[x.id].pri === s[c.id].pri); if (mate) s[c.id].ratio = s[mate.id].ratio; };
document.addEventListener('change', e => {
  const d = e.target.dataset;
  if (d.use) { s[d.use].on = e.target.checked; s[d.use].pri = e.target.checked ? Math.min(3, Math.max(0, ...on().filter(c => c.id !== d.use).map(c => s[c.id].pri)) + 1) : null; }
  if (d.pri) { s[d.pri].pri = +e.target.value; share(cuts.find(c => c.id === d.pri)); }
  if (d.ratio) { const p = s[d.ratio].pri; on().filter(c => s[c.id].pri === p).forEach(c => s[c.id].ratio = +e.target.value); s[d.ratio].ratio = +e.target.value; }
  draw();
});
document.addEventListener('click', e => {
  const t = e.target.closest('button'); if (!t) return;
  const d = t.dataset, list = pools();
  if (d.preset) { preset = d.preset; s = structuredClone(presets[preset]); location.hash = preset; }
  else if (d.up) { const i = +d.up;[list[i - 1], list[i]] = [list[i], list[i - 1]]; renumber(list); }
  else if (d.down) { const i = +d.down;[list[i + 1], list[i]] = [list[i], list[i + 1]]; renumber(list); }
  else if (d.join) { const i = +d.join; const r = s[list[i - 1][0].id].ratio; list[i].forEach(c => s[c.id].ratio = r); list[i - 1].push(...list[i]); list.splice(i, 1); renumber(list); }
  else if (d.split) { const c = cuts.find(x => x.id === d.split); const i = list.findIndex(p => p.includes(c)); list[i] = list[i].filter(x => x !== c); list.splice(i + 1, 0, [c]); renumber(list); }
  else if (d.drop) { s[d.drop].on = false; renumber(pools()); }
  else if (d.add) { s[d.add].on = true; s[d.add].pri = list.length + 1; }
  else return;
  draw();
});
document.getElementById('states').innerHTML = 'State: ' + Object.keys(presets).map(p => `<button type="button" data-preset="${p}">${p}</button>`).join('');
draw();
