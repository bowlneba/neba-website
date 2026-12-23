const P=[["2025 PBA Webb", 42, 24.6, 3.1, 3.1, 1, 2], ["Dead Man's Curve V2", 40, 25.35, 2.8, 2.8, 1, 3], ["Badger", 52, 28.5, 2.4, 2.6, 1, 1], ["Beaten Path", 43, 27.9, 3.4, 3.4, 0, 0], ["Boardwalk", 34, 21.0, 6.2, 6.2, 1, 4], ["Easy Street", 39, 23.5, 10.8, 10.2, 1, 5], ["House 2024", 41, 22.0, 12.5, 9.0, 0, 6], ["Main Street", 36, 20.4, 7.5, 7.5, 1, 0], ["Route 66", 47, 31.2, 4.6, 4.9, 1, 2], ["Sunset Strip", 33, 18.8, 8.9, 8.9, 1, 1], ["Typhoon", 45, 33.0, 3.9, 4.2, 0, 2], ["Wolf", 32, 19.6, 2.2, 2.2, 1, 0]];
const rows=document.getElementById('rows');
if(rows){const lane=!!document.querySelector('.lanecol'),q=document.getElementById('q'),clear=document.getElementById('clear');
const lc=l=>l<=37?'Short':l<=42?'Medium':'Long',rc=r=>r<4?'Sport':r<=8?'Challenge':'Recreation';
const sets=[...document.querySelectorAll('.rs')];let sort='name',desc=false;
document.querySelectorAll('.sort').forEach(h=>h.onclick=()=>{desc=sort===h.dataset.s&&!desc;sort=h.dataset.s;draw()});
function range(f){const[a,b]=f.querySelectorAll('input');return[a,b,+a.value>+a.min?+a.value:null,+b.value<+b.max?+b.value:null]}
function draw(){const r={};sets.forEach(f=>{const[a,b,lo,hi]=range(f),u=f.dataset.unit,t=v=>u===':1'?v+':1':v+' '+u;r[f.dataset.k]=[lo,hi];
 f.querySelector('output').textContent=lo===null&&hi===null?'Any':lo===null?'Up to '+t(hi):hi===null?t(lo)+' or more':t(lo)+' to '+t(hi);
 const pc=v=>(v-a.min)/(a.max-a.min)*100,fl=f.querySelector('.fill');fl.style.left=pc(a.value)+'%';fl.style.right=100-pc(b.value)+'%';a.style.zIndex=pc(a.value)>90?2:''});
 const ok=(v,[lo,hi])=>(lo===null||v>=lo)&&(hi===null||v<=hi),s=q.value.toLowerCase();
 const list=P.filter(p=>p[0].toLowerCase().includes(s)&&ok(p[1],r.length)&&ok(Math.max(p[3],p[4]),r.ratio)&&ok(p[2],r.volume));
 const hi=p=>Math.max(p[3],p[4]),key={name:p=>p[0],length:p=>p[1],volume:p=>p[2],ratio:hi,category:p=>(p[1]<=37?1:p[1]<=42?2:3)*10+(hi(p)<4?1:hi(p)<=8?2:3)}[sort];
 list.sort((a,b)=>{const x=key(a),y=key(b),c=x<y?-1:x>y?1:0;return c?(desc?-c:c):a[0].localeCompare(b[0])});
 document.querySelectorAll('.sort').forEach(h=>h.parentElement.setAttribute('aria-sort',h.dataset.s===sort?(desc?'descending':'ascending'):'none'));
 rows.innerHTML=list.map(p=>`<tr><td><a href="pattern.html">${p[0]}</a></td><td>${lane?`<span class="lanecell"><span class="lane" aria-hidden="true"><i style="width:${p[1]/.6}%"></i></span><b class="num">${p[1]} ft</b></span>`:p[1]+' ft'}</td><td class="r">${p[2].toFixed(2)} mL</td><td class="r">${p[3].toFixed(1)} / ${p[4].toFixed(1)}</td><td>${lc(p[1])}, ${rc(Math.max(p[3],p[4]))}</td><td>${p[5]?'<a href="#">View</a>':''}</td></tr>`).join('');
 document.getElementById('count').textContent=list.length+' of '+P.length+' patterns';
 document.getElementById('tbl').hidden=!list.length;document.getElementById('none').hidden=!!list.length;
 clear.hidden=!s&&Object.values(r).every(([a,b])=>a===null&&b===null)}
sets.forEach(f=>{const[a,b]=f.querySelectorAll('input');a.oninput=()=>{if(+a.value>+b.value)a.value=b.value;draw()};b.oninput=()=>{if(+b.value<+a.value)b.value=a.value;draw()}});
q.oninput=draw;clear.onclick=()=>{q.value='';sets.forEach(f=>{const[a,b]=f.querySelectorAll('input');a.value=a.min;b.value=b.max});draw()};
rows.onclick=e=>{if(innerWidth<=700&&!e.target.closest('a'))e.target.closest('tr').classList.toggle('open')};draw()}