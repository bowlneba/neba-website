const LOGO='../../../../src/Neba.Website.Server/wwwroot/images/neba-logo.png';
const sheet=({title,sub,version='',detail='',body,wide,printed,note='',page=1,pages=1})=>`<section class="paper ${wide?'wide':''}">
<header><div><div class="tlogo">Tournament logo</div><img class="neba-l" src="${LOGO}" alt="NEBA"></div>
<div><h1>${title}</h1><p>${sub}</p>${version?`<p class="version"><b>${version}</b>${detail}</p>`:''}</div>
<div><img class="neba-r" src="${LOGO}" alt="NEBA"></div></header>${body}
<footer><span>Printed ${printed}</span>${note?`<span>${note}</span>`:''}<span>Page ${page} of ${pages}</span></footer></section>`;
const $=id=>document.getElementById(id);
const q=new URLSearchParams(location.search);
function controls(draw){
  document.querySelectorAll('.controls select').forEach(s=>{if(q.has(s.id))s.value=q.get(s.id);s.onchange=draw});
  document.querySelectorAll('.controls button').forEach(b=>{if(q.has(b.id))b.setAttribute('aria-pressed','true');
    b.onclick=()=>{b.setAttribute('aria-pressed',b.getAttribute('aria-pressed')!=='true');draw()}});
  draw();
}
const on=id=>$(id).getAttribute('aria-pressed')==='true';
