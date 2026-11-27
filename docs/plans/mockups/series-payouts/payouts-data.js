// Invented data for the mockups. 20 paid positions, 4 finalists.
(function () {
  const F = ['Marcus','Dana','Priya','Tom','Elena','Jorge','Ruth','Kenji','Sam','Alicia','Nate','Maria','Owen','Leah','Victor','Hannah','Ray','Tessa','Ian','Carla'];
  const L = ['Alvarez','Brennan','Castellano','Doyle','Ferreira','Gallagher','Hartwell','Iverson','Jankowski','Kowalczyk','Lombardi','Mercer','Nakamura','Okafor','Pelletier','Quinlan','Rowe','Sorensen','Tran','Underhill'];
  const name = i => `${F[i % 20]} ${L[(i * 7 + 3 + Math.floor(i / 20)) % 20]}`;
  const AMOUNTS = [5000,2500,1500,1000,750,600,500,450,350,350,350,350,300,300,300,300,250,250,250,250];
  const PLACES = [2,5,1,9,3,11,4,14,6,18,7,8,21,10,12,25,13,15,30,16];
  const M = {
    FINALISTS: 4,
    AMOUNTS,
    positions: () => AMOUNTS.map((amount, i) => ({
      pos: i + 1, computed: i + 1, name: name(i), place: PLACES[i], bowled: ![8, 18].includes(i), amount,
    })),
    money: n => n == null ? '—' : '$' + n.toLocaleString('en-US', { minimumFractionDigits: n % 1 ? 2 : 0, maximumFractionDigits: 2 }),
    ord: n => n + (['th','st','nd','rd'][(n % 100 > 10 && n % 100 < 14) ? 0 : (n % 10 < 4 ? n % 10 : 0)]),
    total: rows => rows.reduce((s, r) => s + (r.amount || 0), 0),
    last: n => n.split(' ').slice(-1)[0],
    chev: '<svg width="12" height="12" viewBox="0 0 12 12" aria-hidden="true"><path d="M4 2l4 4-4 4" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"/></svg>',
  };
  M.stages = [
    ['Qualifying', "Callahan's Bowl-O-Rama", '1/24 to 1/25', 'Top 8', 8], ['Qualifying', 'Trios Team Event', '2/21', 'Top 2 teams', 6],
    ['Qualifying', 'NEBA Doubles, Baker Finals', '2/22', 'Top 4 teams', 8], ['Qualifying', 'Sparetime', '3/22', 'Top 8', 8],
    ['Qualifying', 'BuddiesProShop.com Open', '4/26', 'Top 8', 8], ['Qualifying', 'Westgate Lanes', '5/31', 'Top 8', 8],
    ['Qualifying', 'Over 50 / Under Baker Doubles', '6/13', 'Top 4 teams', 8], ['Qualifying', 'Singles, Cranston', '6/14', 'Top 8', 8],
    ['Survivor', "Callahan's Bowl-O-Rama", '7/12', '40 advance', 40], ['Survivor', "Lang's Singles Open", '8/23', '20 advance', 20],
    ['Placement', 'East Providence Singles', '9/13', 'Top 4 to the Finale', 20],
  ].map(([kind, tournament, date, adv, n], i) => ({ order: i + 1, kind, tournament, date, adv, rows: Array.from({ length: n }, (_, k) => name((k + i * 5) % 60)) }));

  // Today's tables for Qualifying and Survivor cards (unchanged by this feature).
  M.stageTable = st => `<div class="scroll capped"><table class="data"><thead><tr><th>${st.kind === 'Survivor' ? 'Bowler</th><th>Block total</th><th>Advanced' : 'Place</th><th>Bowler</th><th>Source'}</th></tr></thead><tbody>${
    st.rows.map((n, i) => st.kind === 'Survivor'
      ? `<tr><td>${n}</td><td class="num">${(1298 - i * 11).toLocaleString('en-US')}</td><td>Yes</td></tr>`
      : `<tr><td class="num">${M.ord(i + 1)}</td><td>${n}</td><td>Qualifier</td></tr>`).join('')}</tbody></table></div>`;

  document.addEventListener('click', e => {
    const row = e.target.closest('table.compact tbody tr');
    if (row && !e.target.closest('button')) row.classList.toggle('open');
  });
  window.M = M;
})();
