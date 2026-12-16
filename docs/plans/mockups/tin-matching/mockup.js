/* Draws the portal frame around #page and a reviewer bar. Throwaway. */
(function () {
  const b = document.body, page = document.getElementById('page');
  const img = '../../../../src/Neba.Website.Server/wwwroot/images/neba-logo.png';
  const link = (i, t, cur) => `<a class="nav" href="#"${cur ? ' aria-current="page"' : ''}><span class="ms" aria-hidden="true">${i}</span>${t}</a>`;
  b.dataset.shell = 'a';
  const shell = document.createElement('div');
  shell.className = 'shell';
  shell.innerHTML = `<header class="bar"><button class="menu-btn" type="button" aria-label="Open menu"><span class="ms">menu</span></button><span class="push small muted">Back to BowlNEBA</span></header><nav class="side" aria-label="Management"><div class="brand"><img src="${img}" alt="">Management</div>${link('home', 'Home')}<h2>Tax Reporting</h2>${link('receipt_long', '1099 Earnings', true)}<h2>Bowlers</h2>${link('home_pin', 'Addresses')}${link('badge', 'Membership')}</nav><main class="main"></main><footer class="foot">Mockup. Every person and number is made up.</footer>`;
  b.prepend(shell);
  shell.querySelector('.main').append(page);
  const toast = Object.assign(document.createElement('div'), { className: 'toast' });
  toast.setAttribute('role', 'status');
  b.append(toast);
  let timer;
  window.say = text => { toast.textContent = text; toast.style.display = 'block'; clearTimeout(timer); timer = setTimeout(() => toast.style.display = 'none', 4500); };
  window.reviewer = controls => {
    const rv = document.createElement('div');
    rv.className = 'review';
    rv.innerHTML = `<strong>${document.title.split(' - ')[0]}</strong>` + controls.map(c => `<label>${c.label} <select data-k="${c.key}">${c.options.map(o => `<option value="${o[0]}">${o[1]}</option>`).join('')}</select></label>`).join('');
    b.append(rv);
    rv.addEventListener('change', e => controls.find(c => c.key === e.target.dataset.k).set(e.target.value));
  };
  window.rows = [
    { n: 'Delgado, Marisol', t: 6420, tin: 'verified', tour: 5820, ser: 600 },
    { n: 'Okonkwo, Daniel', t: 4875, tin: 'unverified', tour: 4875, ser: 0 },
    { n: 'Kowalski, Jim Jr.', t: 3910, tin: 'failed', tour: 3610, ser: 300 },
    { n: 'Pereira, Ana', t: 3150, tin: 'pending', tour: 3150, ser: 0 },
    { n: 'Whitcomb, Carl', t: 2740, tin: 'noSsn', tour: 2740, ser: 0 },
    { n: 'Nguyen, Linh', t: 2305, tin: 'manuallyVerified', tour: 1805, ser: 500, differs: 'Last name' },
    { n: 'Bouchard, Remy', t: 1880, tin: 'unverified', tour: 1880, ser: 0 },
    { n: 'Haverford, Joan', t: 1210, tin: 'verified', tour: 1210, ser: 0, differs: 'SSN' },
    { n: 'Iannucci, Paul', t: 640, tin: 'unverified', tour: 640, ser: 0 },
  ];
  const labels = { noSsn: ['No SSN', 'bad'], unverified: ['Unverified', ''], pending: ['Pending', 'info'], verified: ['Verified', 'good'], manuallyVerified: ['Manually verified', 'good'], failed: ['Failed', 'bad'] };
  window.labels = labels;
  window.pill = k => `<span class="pill ${labels[k][1]}">${labels[k][0]}</span>`;
  window.money = n => '$' + n.toLocaleString('en-US', { minimumFractionDigits: 2 });
  window.table = list => {
    if (!list.length) return '<div class="empty"><b>No bowler matches this filter.</b></div>';
    let line = false;
    const body = list.map(r => {
      let extra = '';
      if (!line && r.t < 2000 && list.some(x => x.t >= 2000)) { line = true; extra = '<tr class="line"><td colspan="6">$2,000.00 threshold. Bowlers above this line are at or over it.</td></tr>'; }
      return extra + `<tr><td><button class="open-btn" type="button" aria-label="Show what ${r.n} was paid"><span class="ms" aria-hidden="true">expand_more</span></button><a class="who" href="tax-record.html">${r.n}</a>${r.differs ? '<span class="tag">Differs from the Software</span>' : ''}</td><td class="r"><b>${money(r.t)}</b></td><td>${pill(r.tin)}</td><td>${r.t >= 2000 ? '<span class="pill info">At or over</span>' : '<span class="muted">Under</span>'}</td><td class="r wide">${money(r.tour)}</td><td class="r wide">${money(r.ser)}</td></tr>`;
    }).join('');
    return `<div class="scroll"><table class="t"><thead><tr><th>Bowler</th><th class="r">Total</th><th>TIN</th><th>Threshold</th><th class="r wide">Tournament prize money</th><th class="r wide">Series payouts</th></tr></thead><tbody>${body}</tbody></table></div>`;
  };
  window.differences = () => `<div class="scroll"><table class="t"><thead><tr><th>Bowler</th><th>TIN</th><th>Differs in</th></tr></thead><tbody>${rows.filter(r => r.differs).map(r => `<tr><td><a href="tax-record.html">${r.n}</a></td><td>${pill(r.tin)}</td><td>${r.differs}</td></tr>`).join('')}</tbody></table></div><p class="pad small muted">All years. A bowler leaves this list when the Software matches again, or is returned to the Software.</p>`;
  window.checkCount = () => rows.filter(r => r.t >= 2000 && r.tin === 'unverified').length + 11;
  window.confirmCheckAll = done => {
    const d = document.createElement('dialog'), n = checkCount();
    d.innerHTML = `<h2>Check unverified bowlers over the threshold?</h2><p>Only bowlers at or over the 2026 threshold of $2,000 are sent. <b>${n} bowlers</b> will be sent to TaxBandits. Bowlers already waiting for a result, verified, or out of tries are skipped.</p><div class="row"><button class="btn" value="no">Cancel</button><button class="btn pri" value="yes">Check ${n} bowlers</button></div>`;
    b.append(d); d.showModal();
    d.addEventListener('click', e => { const v = e.target.value; if (!v) return; d.close(); d.remove(); if (v === 'yes') { say(`${n} bowlers queued for checking.`); done(); } });
  };
})();
