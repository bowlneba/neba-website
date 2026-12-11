// Throwaway mockup script. The real chart is Blazor-ApexCharts and the numbers are made up.
const TYPES = [['New Member', .13], ['Renewal', .76], ['Military Service', .02], ['Honorary Member', .03], ['Time Honored Member', .05], ['Courtesy', .01]];
const MONTHS = ['Nov', 'Dec', 'Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];
const YEARS = {
  2027: { now: [214, 268], was: [192, 268, 390, 452, 505, 551, 583, 602, 615, 624, 631, 636, 639, 640], priorSameDate: 255,
          states: [96, 61, 43, 34, 19, 8, 5, 2], newMembers: 31, returned: null },
  2026: { now: [192, 268, 390, 452, 505, 551, 583, 602, 615, 624, 631, 636, 639, 640], was: [180, 255, 372, 431, 489, 540, 571, 590, 603, 612, 619, 624, 627, 629], priorSameDate: 628,
          states: [224, 148, 101, 84, 48, 19, 11, 5], newMembers: 84, returned: 31 }
};
const STATES = ['MA', 'CT', 'RI', 'NH', 'ME', 'VT', 'Other', 'Unknown'];
const LAPSED = [['Boyd, Alex', 9], ['Marsh, Rae', 7], ['Devlin, Pat', 6], ['Okafor, Sam', 6], ['Pell, Marcus', 5]];
let year = 2026;
const el = id => document.getElementById(id);
const put = (id, html) => { if (el(id)) el(id).innerHTML = html; };
const share = () => [...document.querySelectorAll('.types input')].reduce((sum, box) => sum + (box.checked ? +box.value : 0), 0);

function draw() {
  const data = YEARS[year], k = share(), scale = v => Math.round(v * k);
  const now = data.now.map(scale), was = data.was.map(scale);
  const total = now[now.length - 1], diff = total - scale(data.priorSameDate);
  put('figure', k === 0 ? '<span class="muted">No members to show. Turn on a membership type.</span>'
    : `<b>${total}</b><span>members in ${year}, ${Math.abs(diff)} ${diff >= 0 ? 'ahead of' : 'behind'} ${year - 1} on the same date</span>`);

  const W = 760, H = 270, left = 36, bottom = 34, max = 700;
  const x = i => left + i * (W - left - 12) / 13, y = v => 8 + (H - bottom - 8) * (1 - v / max);
  const line = v => v.map((n, i) => `${i ? 'L' : 'M'}${x(i).toFixed(1)} ${y(n).toFixed(1)}`).join('');
  put('chart', k === 0 ? '' : `<svg viewBox="0 0 ${W} ${H}" role="img" aria-label="Members by month, ${year} and ${year - 1}">
    ${[0, 175, 350, 525, 700].map(v => `<line x1="${left}" x2="${W}" y1="${y(v)}" y2="${y(v)}" stroke="var(--neba-border)"/><text x="0" y="${y(v) + 4}" font-size="11" fill="currentColor" opacity=".7">${v}</text>`).join('')}
    ${MONTHS.map((m, i) => `<text x="${x(i)}" y="${H - 16}" font-size="11" text-anchor="middle" fill="currentColor" opacity=".7">${m}</text>`).join('')}
    <text x="${x(0)}" y="${H - 2}" font-size="11" fill="currentColor" opacity=".7">${year - 1}</text><text x="${x(2)}" y="${H - 2}" font-size="11" fill="currentColor" opacity=".7">${year}</text>
    <path d="${line(was)}" fill="none" stroke="var(--prior)" stroke-width="2.5" stroke-dasharray="7 5"/>
    <path d="${line(now)}" fill="none" stroke="var(--this)" stroke-width="3"/>
    ${now.map((n, i) => `<circle cx="${x(i)}" cy="${y(n)}" r="4" fill="var(--this)"><title>${MONTHS[i]}: ${n}</title></circle>`).join('')}</svg>`);
  put('legend', `<span><i></i>${year}</span><span><i class="p"></i>${year - 1}</span>`);
  put('table', `<table><thead><tr><th>End of month</th><th>${year}</th><th>${year - 1}</th></tr></thead><tbody>${MONTHS.map((m, i) =>
    `<tr><td>${m} ${i < 2 ? year - 1 : year}</td><td>${now[i] ?? '<span class="muted">not yet</span>'}</td><td>${was[i]}</td></tr>`).join('')}</tbody></table>`);

  const states = data.states.map(scale), top = Math.max(...states, 1);
  put('states', k === 0 ? '<p class="muted">No members to show.</p>' : STATES.map((s, i) =>
    `<div class="state"><span>${s}</span><span><i style="width:${states[i] / top * 100}%"></i></span><b>${states[i]}</b></div>`).join(''));

  put('lapsed', `<p class="muted small">Members in ${year - 1} who bowled 3 or more tournaments</p><ul class="list">${LAPSED.map(([n, t]) =>
    `<li><span>${n}</span><span class="muted">${t} tournaments</span></li>`).join('')}</ul><a href="not-renewed.html">All 47 not renewed</a>`);
  put('first', `<p class="big">${data.newMembers}</p><p class="muted">new members in ${year}.</p><p>${data.returned === null
    ? `No ${year} tournament statistics yet.` : `${data.returned} have bowled 2 or more tournaments.`}</p>`);
}

addEventListener('DOMContentLoaded', () => {
  put('side', `<strong>Management</strong><a href="#">Home</a><h2>Bowlers</h2><a href="#">Bowler Addresses</a><a href="option-1.html" aria-current="page">Membership</a><h2>Tax Reporting</h2><a href="#">1099 Earnings</a><h2>System</h2><a href="#">Users</a>`);
  put('types', `<legend>Membership types counted</legend>${TYPES.map(([n, v]) => `<label><input type="checkbox" checked value="${v}">${n}</label>`).join('')}`);
  document.querySelector('.types')?.addEventListener('change', draw);
  el('year')?.addEventListener('change', e => { year = +e.target.value; draw(); });
  el('dark')?.addEventListener('click', () => document.documentElement.classList.toggle('dark'));
  draw();
});
