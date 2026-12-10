// Mockup scaffolding for the 1099 Earnings page (#297). Not how the page is built. Every person and amount is made up.
(function () {
  const PAGE_SIZE = 10; // The real page uses 25; 10 shows the pager with this sample.

  const names = [
    'Avery Lindqvist', 'Jordan Pelletier', 'Morgan Okafor', 'Casey Brannigan', 'Riley Santangelo', 'Taylor Whitcombe',
    'Jamie Castellano', 'Quinn Ashworth', 'Drew Halvorsen', 'Reese Mancuso', 'Parker Doucette', 'Skyler Varga',
    'Rowan Pemberton', 'Emerson Kowalczyk', 'Hayden Lafleur', 'Sage Moretti', 'Kendall Bouchard', 'Logan Thibodeau',
    'Cameron Iannucci', 'Blake Szymanski', 'Dana Ferreira', 'Elliot Ouellette', 'Frankie Rossetti', 'Harper Lindgren',
    'Jesse Archambault', 'Kai Nakamura', 'Lane Gallagher', 'Micah Desrosiers', 'Noel Brzezinski', 'Robin Castonguay'
  ];
  const tournaments2026 = [
    ['Tournament of Champions', 'Jan 18, 2026'], ['Mixed Doubles', 'Feb 22, 2026'], ['Senior Classic', 'Mar 29, 2026'],
    ['Masters', 'May 3, 2026'], ['Fall Doubles', 'Sep 27, 2026'], ['Invitational', 'Oct 25, 2026'], ['Holiday Doubles', 'Dec 6, 2026']
  ];

  function rowsFor(year) {
    const scale = year === 2025 ? 0.55 : 1;
    return names.map((name, i) => {
      const tpm = Math.round((4200 - i * 135) * scale / 5) * 5;
      const series = i % 4 === 0 ? Math.round((1500 - i * 30) * scale / 25) * 25 : 0;
      const leftOut = i === 6 ? ['deceased'] : i === 11 ? ['outsideUnitedStates'] : [];
      const ssn = !(i === 3 || i === 9 || i === 14 || i === 22);
      const parts = tournaments2026.filter((_, t) => (i + t) % 3 === 0).slice(0, 3);
      let left = tpm;
      const tournaments = parts.map(([t, d], k) => {
        const amount = k === parts.length - 1 ? left : Math.round(left * 0.6 / 5) * 5;
        left -= amount;
        return { name: t, end: year === 2025 ? d.replace('2026', '2025') : d, place: 1 + ((i + k * 3) % 9), amount };
      });
      const seriesRows = series ? [{
        name: 'Vincent Hall Memorial Series ' + year, date: year === 2025 ? 'Nov 9, 2025' : 'Nov 15, 2026',
        position: 1 + (i % 6), amount: series
      }] : [];
      return { id: 'b' + i, name, tpm, series, total: tpm + series, ssn, leftOut, tournaments, seriesRows };
    }).sort((a, b) => b.total - a.total);
  }

  const YEARS = {
    2027: { threshold: null, current: false, rows: [], readiness: { ready: false, checks: [
      { kind: 'noThreshold', blocking: true, message: 'No threshold is set for this year.' }] } },
    2026: { threshold: 2000, current: true, rows: rowsFor(2026), readiness: { ready: false, checks: [
      { kind: 'tournamentNotFinished', blocking: true, message: 'This tournament is not finished.', subject: 'Holiday Doubles', details: ['Ends Dec 6, 2026'] },
      { kind: 'resultsNotRecorded', blocking: true, message: 'This tournament is finished, but its results are not recorded.', subject: 'Invitational', details: ['Ended Oct 25, 2026'] },
      { kind: 'seriesPayoutNotSettled', blocking: true, message: 'These Series payouts are not settled. The step named here is not Official.', subject: 'Vincent Hall Memorial Series 2026', details: ['Finale, Dec 12, 2026'] },
      { kind: 'skippedResultRows', blocking: true, message: "Some of this tournament's results could not be recorded on the website.", subject: 'Fall Doubles', details: ['Software bowler 48213: No website bowler, 1 row, $150.00', 'Hayden Lafleur: Duplicate rows, 2 rows, $320.00'] },
      { kind: 'seriesPlacementStale', blocking: false, message: "This Series' Placement Round is Official but marked stale. Review it.", subject: 'Vincent Hall Memorial Series 2026' }] } },
    2025: { threshold: 600, current: false, rows: rowsFor(2025), readiness: { ready: true, checks: [] } }
  };

  const LEFT_OUT = { deceased: 'Left out: deceased', outsideUnitedStates: 'Left out: address outside the US' };
  const FILTERS = [['all', 'All with earnings'], ['atOrOver', 'At or over threshold'], ['atOrOverNoSsn', 'At or over, no SSN'], ['leftOut', 'Left out']];

  const money = n => '$' + n.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
  const ordinal = n => n + (n % 100 >= 11 && n % 100 <= 13 ? 'th' : ['th', 'st', 'nd', 'rd'][n % 10] || 'th');
  const esc = s => String(s).replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));

  const state = { year: 2026, filter: 'all', page: 1, open: new Set(), readiness: 'normal' };
  let readinessTimer = null;

  function atOrOver(y, r) { return y.threshold !== null && r.total >= y.threshold; }
  function filtered(y) {
    return y.rows.filter(r => {
      const out = r.leftOut.length > 0;
      if (state.filter === 'atOrOver') return !out && atOrOver(y, r);
      if (state.filter === 'atOrOverNoSsn') return !out && atOrOver(y, r) && !r.ssn;
      if (state.filter === 'leftOut') return out;
      return true;
    });
  }
  function counts(y) {
    const inList = y.rows.filter(r => !r.leftOut.length);
    return {
      all: y.rows.length,
      atOrOver: inList.filter(r => atOrOver(y, r)).length,
      atOrOverNoSsn: inList.filter(r => atOrOver(y, r) && !r.ssn).length,
      leftOut: y.rows.filter(r => r.leftOut.length).length,
      total: y.rows.reduce((s, r) => s + r.total, 0)
    };
  }

  function address() {
    const q = new URLSearchParams();
    q.set('year', state.year);
    if (state.filter !== 'all') q.set('filter', state.filter);
    if (state.page > 1) q.set('page', state.page);
    const el = document.getElementById('addr');
    if (el) el.textContent = '/management/tax/earnings?' + q.toString();
  }

  function summaryHtml(y, layout) {
    const c = counts(y);
    const threshold = y.threshold === null
      ? '<b>No threshold set for this year</b><span class="muted small">Every bowler counts as under it.</span>'
      : '<b class="num">' + money(y.threshold) + '</b><span class="muted small">Threshold</span>';
    const fig = (v, l) => '<div class="fig"><b class="num">' + v + '</b><span class="muted small">' + l + '</span></div>';
    return '<div class="figs ' + (layout || '') + '"><div class="fig">' + threshold + '</div>'
      + fig(c.atOrOver, c.atOrOver === 1 ? 'bowler at or over' : 'bowlers at or over')
      + fig(c.atOrOverNoSsn, 'of them with no SSN on file')
      + fig(c.leftOut, 'left out')
      + fig(money(c.total), 'total earnings') + '</div>';
  }

  function readinessHtml(y) {
    if (state.readiness === 'loading') {
      return '<div class="ready-box" role="status" aria-live="polite"><span class="skel" style="width:40%"></span><span class="skel" style="width:70%;margin-top:8px"></span></div>';
    }
    if (state.readiness === 'fail') {
      return '<div class="ready-box bad" role="status" aria-live="polite"><b>Could not load readiness.</b> <button class="btn" type="button" data-retry>Try again</button></div>';
    }
    const r = y.readiness;
    const blocking = r.checks.filter(c => c.blocking);
    const warnings = r.checks.filter(c => !c.blocking);
    const title = blocking.length
      ? '<span class="pill bad">Not ready</span> <b>' + blocking.length + (blocking.length === 1 ? ' thing keeps' : ' things keep') + ' ' + state.year + ' from being ready to file</b>'
      : warnings.length ? '<span class="pill warn">Ready, with a warning</span>' : '<span class="pill good">Ready</span> <b>' + state.year + ' is ready to file</b>';
    const item = c => '<li class="' + (c.blocking ? 'blk' : 'wrn') + '"><div><b>' + esc(c.subject || '') + '</b>' + (c.subject ? ' ' : '') + esc(c.message) + '</div>'
      + (c.details ? '<ul class="det">' + c.details.map(d => '<li>' + esc(d) + '</li>').join('') + '</ul>' : '') + '</li>';
    return '<div class="ready-box" role="status" aria-live="polite"><div class="ready-title">' + title + '</div>'
      + (r.checks.length ? '<ul class="checks">' + blocking.map(item).join('') + warnings.map(item).join('') + '</ul>' : '')
      + '<p class="muted small note-line">Readiness only matters when you file. You can view earnings at any time.</p></div>';
  }

  function filterSelectHtml(y) {
    const c = counts(y);
    return '<select class="in" id="filter" aria-label="Show">' + FILTERS.map(([v, l]) =>
      '<option value="' + v + '"' + (v === state.filter ? ' selected' : '') + '>' + l + ' (' + c[v] + ')</option>').join('') + '</select>';
  }

  function emptyText(y) {
    if (state.filter === 'atOrOver') return y.threshold === null ? 'No threshold set for this year, so no bowler is over it.' : 'No bowler is at or over the threshold.';
    if (state.filter === 'atOrOverNoSsn') return 'Every bowler at or over the threshold has an SSN on file.';
    if (state.filter === 'leftOut') return 'No bowler with earnings is left out.';
    return 'No bowler has earnings in ' + state.year + ' yet.';
  }

  function sourcesHtml(r) {
    const t = r.tournaments.map(s => '<li><span>' + esc(s.name) + '<span class="muted small"> ended ' + s.end + ', ' + ordinal(s.place) + ' place</span></span><b class="num">' + money(s.amount) + '</b></li>').join('');
    const s = r.seriesRows.map(s => '<li><span>' + esc(s.name) + '<span class="muted small"> paid ' + s.date + ', ' + ordinal(s.position) + ' position</span></span><b class="num">' + money(s.amount) + '</b></li>').join('');
    if (!t && !s) return '<p class="muted">No earnings this year.</p>';
    return (t ? '<h3>Tournaments</h3><ul class="src">' + t + '</ul>' : '') + (s ? '<h3>Series payouts</h3><ul class="src">' + s + '</ul>' : '');
  }

  function tableHtml(y, opts) {
    const rows = filtered(y);
    const pages = Math.max(1, Math.ceil(rows.length / PAGE_SIZE));
    if (state.page > pages) state.page = pages;
    const slice = rows.slice((state.page - 1) * PAGE_SIZE, state.page * PAGE_SIZE);
    if (!slice.length) return '<div class="empty"><b>' + emptyText(y) + '</b></div>';
    let lineDrawn = false;
    const body = slice.map((r, i) => {
      const over = atOrOver(y, r);
      let line = '';
      if (opts && opts.thresholdLine && state.filter === 'all' && y.threshold !== null && !over && !lineDrawn) {
        const prevOver = i > 0 ? atOrOver(y, slice[i - 1]) : (state.page > 1 && atOrOver(y, rows[(state.page - 1) * PAGE_SIZE - 1]));
        if (prevOver || i === 0) {
          lineDrawn = true;
          if (prevOver) line = '<tr class="foul"><td colspan="6"><span>' + money(y.threshold) + ' threshold. Bowlers above this line are at or over it.</span></td></tr>';
        }
      }
      const open = state.open.has(r.id);
      const out = r.leftOut.map(k => '<span class="out">' + LEFT_OUT[k] + '</span>').join('');
      return line + '<tr class="' + (open ? 'is-open' : '') + (r.leftOut.length ? ' left' : '') + '">'
        + '<td><button class="who-btn" type="button" aria-expanded="' + open + '" aria-controls="src-' + r.id + '" data-row="' + r.id + '"><span class="ms" aria-hidden="true">' + (open ? 'expand_less' : 'expand_more') + '</span><span>' + esc(r.name) + out + '</span></button></td>'
        + '<td class="r"><b>' + money(r.total) + '</b></td>'
        + '<td>' + (r.ssn ? 'Yes' : '<span class="no-ssn">No</span>') + '</td>'
        + '<td>' + (r.leftOut.length ? '<span class="muted">Left out</span>' : over ? '<span class="pill info">At or over</span>' : '<span class="muted">Under</span>') + '</td>'
        + '<td class="r">' + money(r.tpm) + '</td>'
        + '<td class="r">' + (r.series ? money(r.series) : '<span class="muted">$0.00</span>') + '</td></tr>'
        + (open ? '<tr class="detail" id="src-' + r.id + '"><td colspan="6"><div class="srcs">' + sourcesHtml(r) + '</div></td></tr>' : '');
    }).join('');
    const from = (state.page - 1) * PAGE_SIZE + 1;
    return '<div class="scroll"><table class="t earn"><thead><tr><th>Bowler</th><th class="r">Total</th><th>SSN on file</th><th>Threshold</th><th class="r">Tournament prize money</th><th class="r">Series payouts</th></tr></thead><tbody>'
      + body + '</tbody></table></div>'
      + '<div class="pager"><button class="btn" type="button" data-page="' + (state.page - 1) + '"' + (state.page === 1 ? ' disabled' : '') + '>Previous</button>'
      + '<span>' + from + '–' + (from + slice.length - 1) + ' of ' + rows.length + '</span>'
      + '<button class="btn" type="button" data-page="' + (state.page + 1) + '"' + (state.page === pages ? ' disabled' : '') + '>Next</button></div>';
  }

  function render() {
    const y = YEARS[state.year];
    const opts = window.EARNINGS_OPTIONS || {};
    document.querySelectorAll('[data-slot]').forEach(el => {
      const slot = el.dataset.slot;
      if (slot === 'summary') el.innerHTML = summaryHtml(y, opts.summaryLayout);
      if (slot === 'readiness') el.innerHTML = readinessHtml(y);
      if (slot === 'filter') el.innerHTML = filterSelectHtml(y);
      if (slot === 'table') el.innerHTML = tableHtml(y, opts);
      if (slot === 'subtitle') {
        const c = counts(y);
        el.textContent = y.threshold === null ? 'No threshold set for ' + state.year
          : c.atOrOver + ' bowlers at or over the ' + money(y.threshold) + ' threshold, ' + c.atOrOverNoSsn + ' with no SSN on file';
      }
      if (slot === 'ready-pill') {
        const r = y.readiness, b = r.checks.filter(c => c.blocking).length;
        el.innerHTML = state.readiness === 'loading' ? '<span class="skel" style="width:110px;height:24px"></span>'
          : state.readiness === 'fail' ? '<span class="pill bad">Readiness did not load</span>'
          : b ? '<span class="pill bad">Not ready: ' + b + (b === 1 ? ' check' : ' checks') + '</span>' : '<span class="pill good">Ready</span>';
      }
    });
    document.querySelectorAll('#year').forEach(s => { s.value = state.year; });
    address();
  }

  function loadReadiness() {
    clearTimeout(readinessTimer);
    const mode = document.getElementById('mode') ? document.getElementById('mode').value : 'normal';
    state.readiness = 'loading';
    render();
    readinessTimer = setTimeout(() => { state.readiness = mode === 'fail' ? 'fail' : 'normal'; render(); }, mode === 'slow' ? 3000 : 600);
  }

  document.addEventListener('change', e => {
    if (e.target.id === 'year') { state.year = +e.target.value; state.page = 1; state.open.clear(); loadReadiness(); }
    if (e.target.id === 'filter') { state.filter = e.target.value; state.page = 1; state.open.clear(); render(); }
    if (e.target.id === 'mode') loadReadiness();
  });
  document.addEventListener('click', e => {
    const row = e.target.closest('[data-row]');
    if (row) { const id = row.dataset.row; state.open.has(id) ? state.open.delete(id) : state.open.add(id); render(); document.querySelector('[data-row="' + id + '"]').focus(); return; }
    const pg = e.target.closest('[data-page]');
    if (pg && !pg.disabled) { state.page = +pg.dataset.page; state.open.clear(); render(); return; }
    if (e.target.closest('[data-retry]')) { document.getElementById('mode').value = 'normal'; loadReadiness(); return; }
    const toggle = e.target.closest('[data-toggle]');
    if (toggle) { const t = document.getElementById(toggle.dataset.toggle); const shown = t.hidden; t.hidden = !shown; toggle.setAttribute('aria-expanded', String(shown)); }
  });

  document.addEventListener('DOMContentLoaded', loadReadiness);
})();
