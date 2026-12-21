// Scaffolding for the mockups: draws the frame around each page, so every page can be seen in every look. Not how the portal is built.
const params = new URLSearchParams(location.search);
const look = params.get('look') ?? document.body.dataset.look ?? 'b';
const logo = '../../../../src/Neba.Website.Server/wwwroot/images/neba-singles.jpg';
const here = location.pathname.split('/').pop();
const link = (file) => `${file}?look=${look}`;
const overview = here.startsWith('overview') ? here : 'overview-2.html';
const item = (file, icon, name) =>
  `<a href="${link(file)}"${file === here ? ' aria-current="page"' : ''}><span class="icon" aria-hidden="true">${icon}</span>${name}</a>`;
const page = document.querySelector('main').innerHTML;

document.body.dataset.look = look;
document.body.className = `look-${look}`;
document.body.innerHTML = `
<div class="portal">
  <header class="bar">
    <button class="menu-open" aria-label="Open menu"><span class="icon">menu</span></button>
    <div class="band"><img src="${logo}" alt=""><strong>Winter Singles</strong><span>January 16 to 17, 2027, at Riverside Lanes</span></div>
    <span class="where">Winter Singles</span>
    <a class="back" href="#"><span class="icon" aria-hidden="true">arrow_back</span>Back to tournament</a>
    <span class="me icon" aria-label="Account menu">person</span>
  </header>
  <div class="shade"></div>
  <div class="side"><button class="menu-close" aria-label="Close menu"><span class="icon">close</span></button>
    <nav class="side-in" aria-label="Tournament Portal">
      <div class="who"><img src="${logo}" alt=""><strong>Winter Singles</strong><span>January 16 to 17, 2027</span></div>
      ${item(overview, 'home', 'Overview')}
      <h2>Setup</h2>${item('lane-pattern.html', 'water_drop', 'Lane Pattern')}
      <h2>Competition</h2>${item('lane-assignments.html', 'view_column', 'Lane Assignments')}${item('#finals', 'emoji_events', 'Finals')}
      <h2>Money</h2>${item('#fines', 'receipt_long', 'Fines')}
      <h2>Wrap-up</h2>${item('#reports', 'description', 'Reports')}
    </nav>
  </div>
  <main class="main">${page}</main>
  <footer class="foot">v1.6.0</footer>
</div>
<div class="review">Look:
  ${['a', 'b', 'c'].map((l) => `<a href="${here}?look=${l}"${l === look ? ' aria-current="true"' : ''}>${l.toUpperCase()}</a>`).join('')}
  <span>Page:</span>
  ${[['overview-1.html', 'Overview 1'], ['overview-2.html', 'Overview 2'], ['overview-3.html', 'Overview 3'], ['lane-assignments.html', 'Lane Assignments'], ['lane-pattern.html', 'Sample page'], ['no-access.html', 'No access']]
    .map(([file, name]) => `<a href="${link(file)}"${file === here ? ' aria-current="true"' : ''}>${name}</a>`).join('')}
</div>`;

const root = document.querySelector('.portal');
document.querySelector('.menu-open').onclick = () => root.classList.add('open');
for (const part of document.querySelectorAll('.menu-close, .shade')) part.onclick = () => root.classList.remove('open');
