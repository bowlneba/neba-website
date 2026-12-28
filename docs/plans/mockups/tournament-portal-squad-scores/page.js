// Shared page chrome and the review controls.
function chrome() {
  return `<aside class="side" aria-label="Tournament"><strong>Fall Non-Champions</strong>
  <h2>Setup</h2><a href="#">Lane Pattern</a><a href="#">Side Cuts</a>
  <h2>Competition</h2><a href="#">Lane Assignments</a><a href="#" aria-current="page">Scores</a>
  <h2>Money</h2><a href="#">Fines</a></aside>`;
}
function head() {
  return `<div class="head"><h1>Scores</h1><a class="btn" href="score-sheet.html" target="_blank" rel="noopener">Print score sheet <span aria-hidden="true">↗</span><span class="sr">, opens in a new tab</span></a></div>
  <nav class="picker" aria-label="Squads"><a href="#"><span>Squad 1</span><small>Sat 9 AM</small></a><a href="#" aria-current="page"><span>Squad 2</span><small>Sat 1 PM</small></a><a href="#"><span>Squad 3</span><small>Sun 9 AM</small></a></nav>
  <p class="note">Scores are entered in the management software. Reload this page to see a new import.</p>`;
}
const KEY = '';
document.querySelectorAll('[data-toggle]').forEach(b => b.addEventListener('click', () => {
  const on = b.getAttribute('aria-pressed') !== 'true';
  b.setAttribute('aria-pressed', on);
  document.querySelector(b.dataset.target).classList.toggle(b.dataset.toggle, on);
}));
