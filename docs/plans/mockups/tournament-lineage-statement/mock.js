const squads=[['Sat 9:00 AM',34,5,0],['Sat 1:00 PM',36,5,2],['Sat 5:00 PM',32,5,0],['Sun 9:00 AM',28,5,0]];
let s={final:false,rate:3,don:50,dirty:false,official:null,team:false};
const n=v=>v.toLocaleString('en-US'), $$=v=>v==null?'–':v.toLocaleString('en-US',{style:'currency',currency:'USD'});
function calc(){const entries=squads.reduce((a,q)=>a+q[1],0), nf=squads.reduce((a,q)=>a+q[3],0),
 qual=entries*5-nf, finals=62, total=qual+finals, lin=s.rate?total*s.rate:null, owed=lin==null?null:Math.max(lin-(s.don||0),0);
 return{entries,nf,qual,finals,total,lin,owed}}
const tr=(l,v,c='')=>`<tr class="${c}"><td>${l}</td><td>${v}</td></tr>`;
function statement(){const c=calc();return `<table aria-label="Statement">${[
 tr('Entries',n(c.entries)),tr('Qualifying games per squad',5),tr('Less games not finished',c.nf),
 tr('Qualifying games',n(c.qual)),tr('Finals games'+(s.final?'':' (projected, 32 finalists)'),c.finals),
 tr('Total games',n(c.total),'sum'),tr('Lineage rate',$$(s.rate)),tr('Lineage',$$(c.lin)),
 tr('Less trophy donation',$$(s.don)),tr('Total to center',$$(c.owed),'owed')].join('')}</table>`}
function squadRows(){return squads.map((q,i)=>{const p=!s.final&&i==3;
 return `<tr class="${p?'proj':''}"><td>${q[0]}${p?' (projected)':''}</td><td>${q[1]}</td><td>5</td><td>${q[3]}</td><td>${q[1]*5-q[3]}</td></tr>`}).join('')}
const squadTable=()=>`<table class="squads"><thead><tr><th>Squad</th><th>Entries</th><th>Games each</th><th>Not finished</th><th>Games</th></tr></thead><tbody>${squadRows()}</tbody></table>`;
const field=(id,label,v)=>`<div><label class="f" for="${id}">${label}</label><input type="text" id="${id}" inputmode="decimal" value="${v??''}" oninput="edit()"></div>`;
const amounts=()=>`<div class="row">${field('rate','Lineage rate',s.rate?.toFixed(2))}${field('don','Trophy donation',s.don?.toFixed(2))}${s.team?field('finals','Finals games',62):''}<button class="btn" id="save" onclick="save()" disabled>Save amounts</button></div>`;
const actions=()=>`<div class="row" style="align-items:center"><label class="check"><input type="checkbox"> Include games by squad</label>
 <button class="btn act">${s.final?'Print':'Print estimate'}</button><button class="btn primary act" onclick="official()">Make official</button></div><p class="hint" id="dirty" hidden>Save the amounts before you print or make it official.</p>`;
const officialBlock=()=>!s.official?'':`<section class="panel official"><h2>Official statement</h2>
 <div>Made Oct 18, 2026 at 2:14 PM. ${n(s.official.total)} games, <strong>${$$(s.official.owed)}</strong> to the center. <a href="#">Open PDF</a></div>
 ${s.official.total!=calc().total||s.official.owed!=calc().owed?`<p class="differs" role="status">The figures are now ${n(calc().total)} games and ${$$(calc().owed)}. Make it official again to replace the saved copy.</p>`:''}</section>`;
const head=()=>`<div class="head"><h1>Lineage</h1><span class="state ${s.final?'final':'est'}">${s.final?'Final':'Estimate'}</span><span class="why">${s.final?'Every squad is bowled and the finals games are in.':'1 squad not bowled, finals not decided.'}</span></div>`;
function render(){document.getElementById('app').innerHTML=head()+layout();s.dirty=false}
function edit(){s.dirty=true;save.id;document.getElementById('save').disabled=false;document.getElementById('dirty').hidden=false;document.querySelectorAll('.act').forEach(b=>b.disabled=true)}
function save(){const r=document.getElementById('rate').value,d=document.getElementById('don').value;s.rate=r?+r:null;s.don=d?+d:null;render()}
function make(){const c=calc();s.official={total:c.total,owed:c.owed};render()}
function official(){if(!s.rate)return alert('Set the lineage rate first.');s.final?make():document.getElementById('warn').showModal()}
function toggle(){s.final=!s.final;render()}
function change(){squads[3][1]=squads[3][1]==28?31:28;render()}
document.body.insertAdjacentHTML('beforeend',`<dialog id="warn"><h2>This statement includes projected games</h2>
 <p>1 squad not bowled, finals not decided. The center may be paid this amount. If the games change, you will need to make it official again.</p>
 <div class="row" style="justify-content:flex-end"><button class="btn" onclick="warn.close()">Cancel</button><button class="btn primary" onclick="warn.close();make()">Make official anyway</button></div></dialog>
 <div class="demo"><button class="btn" onclick="toggle()">Estimate / Final</button><button class="btn" onclick="change()">Change entries</button><button class="btn" onclick="s.team=!s.team;render()">Finals box</button><button class="btn" onclick="document.documentElement.classList.toggle('dark')">Dark</button></div>`);
render();
