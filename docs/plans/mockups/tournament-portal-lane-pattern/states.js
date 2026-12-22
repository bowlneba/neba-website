// Review bar, not part of the design: shows one state of the page at a time.
const bar = document.querySelector('.states');
function show(state) {
  for (const part of document.querySelectorAll('[data-show]'))
    part.style.display = part.dataset.show.split(' ').includes(state) ? 'revert' : 'none';
  for (const button of bar.querySelectorAll('button')) button.setAttribute('aria-pressed', button.dataset.state === state);
}
for (const button of bar.querySelectorAll('button')) button.onclick = () => { location.hash = button.dataset.state; show(button.dataset.state); };
show(location.hash.slice(1) || bar.querySelector('button').dataset.state);
