// Made-up squad for review. Computes marks and the cut the way the API will.
(function () {
  let seed = 7;
  const rnd = () => (seed = (seed * 48271) % 2147483647) / 2147483647;
  const first = ['Alex','Sam','Jordan','Casey','Riley','Morgan','Taylor','Drew','Jamie','Quinn','Avery','Parker','Reese','Rowan','Skyler','Emerson'];
  const last = ['Alder','Birch','Cedar','Dunmore','Ellery','Fenwick','Garland','Hollis','Ingram','Juniper','Kestrel','Larkspur','Merritt','Norwood','Oakes','Pemberton','Quimby','Rosewood','Sterling','Thorne','Underhill','Vance','Whitlock','Yardley'];
  const name = i => first[(i * 7) % first.length] + ' ' + last[(i * 5) % last.length] + (i === 3 ? ', III' : '');
  const rows = [];
  for (let i = 0; i < 46; i++) {
    const base = 180 + Math.floor(rnd() * 45);
    rows.push({ name: name(i), games: Array.from({ length: 5 }, () => Math.min(299, Math.max(130, base + Math.floor(rnd() * 90) - 45))) });
  }
  rows[0].games = [268, 279, 265, 241, 236];   // an 800 block
  rows[9].games = [204, 300, 188, 213, 221];   // a 300
  rows[4].cut = 'SR'; rows[15].cut = 'SS'; rows[23].cut = 'W'; rows[1].cut = 'SR';
  const sum = a => a.reduce((t, x) => t + x, 0);
  const order = (a, b) => sum(b.games) - sum(a.games) || [...b.games].sort((x, y) => y - x).join().localeCompare([...a.games].sort((x, y) => y - x).join());
  rows.sort(order);
  rows[2].earlier = 'Sat 9 AM';
  const spots = 8;
  const open = () => rows.filter(r => !r.earlier);
  const e = open();
  e[spots].games = [...e[spots - 1].games].reverse(); // a tie for the last spot
  e[spots].games[0] += 0;
  rows.sort(order);
  const cut = sum(open()[spots - 1].games);
  const dnf = [
    { name: 'Hollis Brandt', games: [247, 231] },
    { name: 'Devon Ashby', games: [176, 190, 168], cut: 'W' },
    { name: 'Marlow Finch', games: [] }
  ];
  const all = rows.concat(dnf);
  const high = [0, 1, 2, 3, 4].map(g => Math.max(...all.map(r => r.games[g] || 0)));
  all.forEach(r => {
    r.total = r.games.length ? sum(r.games) : null;
    const d = r.games.length ? r.total - 200 * r.games.length : null;
    r.pm = d === null ? '' : d > 0 ? '+' + d : d < 0 ? '−' + -d : 'E';
    r.pmClass = d >= 0 ? 'plus' : 'minus';
    r.cells = [0, 1, 2, 3, 4].map(g => {
      const s = r.games[g], block = g < 3 && r.games.length >= 3 && sum(r.games.slice(0, 3)) >= 800;
      return { s, high: s === high[g], perfect: s === 300, block };
    });
  });
  const advancing = open().filter(r => sum(r.games) >= cut).length;
  const cutAfter = rows.map((r, i) => (!r.earlier && r.total >= cut ? i : -1)).reduce((a, b) => Math.max(a, b), -1);
  window.SQUAD = { rows, dnf, cut, cutAfter, spots, advancing, entries: all.length };

  window.cellClass = c => [c.perfect ? 'perfect' : c.high ? 'high' : '', c.block ? 'block' : ''].join(' ').trim();
  window.cellText = c => c.s === undefined
    ? '<span aria-hidden="true">–</span><span class="sr">no score</span>'
    : c.s + (c.high ? '<span class="sr">, high game</span>' : '') + (c.block ? '<span class="sr">, in a block of 800 or more</span>' : '');
  const names = { SR: 'Senior', SS: 'Super Senior', W: 'Women' };
  window.tag = r => r.cut ? `<span class="tag tag--${r.cut}" title="${names[r.cut]}">${r.cut}<span class="sr"> ${names[r.cut]}</span></span>` : '';
})();
