// Sample states for the Reports page. Each option draws the rows its own way through window.drawRows(rows).
const CHANGED='Scores or match play changed Aug 22, 6:02 PM. A new copy is being made. If this message stays, choose Remake.';
const COPY="Anyone can open the saved copy from the tournament's page.";
const LATER='Saved when the tournament is completed.';
const HOLDS={cut:'Who made the finals from each squad, the side cuts and at large.',bracket:'Seeds, scores and winners on one page.',slips:'One round at a time, with seeds and names filled in.'};
const BIRTH='2 bowlers have no birth date or gender on file, so they are in no side cut.';
const mk=(cut,bracket,slips)=>[{id:'cut',name:'Cut Sheet',...cut},{id:'bracket',name:'Match Play Bracket',...bracket},{id:'slips',name:'Finals Recap Sheet',...slips}].map(r=>({holds:HOLDS[r.id],...r}));
const wait={reason:'Every squad must be scored first.',later:LATER};
const saved=t=>({version:'Final',saved:t});
const STATES={
 squads:['A squad is still to bowl',()=>mk({version:'Projected',warn:BIRTH,later:LATER},wait,{reason:wait.reason})],
 scored:['Every squad is scored',()=>mk({version:'Final',warn:BIRTH,later:LATER},{version:'Before roll call',later:LATER},{version:'Before roll call'})],
 elim:['Every squad is scored, eliminator',()=>mk({version:'Final',later:LATER},{version:'Before roll call',later:LATER,holds:'Each round in score order on one list.'},{version:'Before roll call'})],
 done:['Completed, copies saved',()=>mk(saved('Aug 22, 2027 5:12 PM'),saved('Aug 22, 2027 5:12 PM'),{version:'Final'})],
 stale:['Completed, scores changed',()=>mk({...saved('Aug 22, 2027 5:12 PM'),stale:1},{...saved('Aug 22, 2027 5:12 PM'),stale:1},{version:'Final'})],
 nomatch:['Completed, no match play yet',()=>mk(saved('Aug 22, 2027 5:12 PM'),{version:'Before roll call',later:'Saved once match play comes over.'},{version:'Before roll call'})],
 none:['Completed, no saved copy',()=>mk({version:'Final',canSave:1},{version:'Final',canSave:1},{version:'Final'})],
 refused:['Save refused (409) and save failed',()=>mk({version:'Final',canSave:1,error:'Every squad must be scored first.'},{version:'Final',canSave:1,error:'The copy could not be saved. Try again.'},{version:'Final'})],
 rule:['No cut rule for this tournament',()=>{const r={reason:'The 2027 rule for the Tournament of Champions is not set.'};return mk(r,r,{reason:r.reason})}],
 loading:['Loading','<div class="sheet state" style="display:block" aria-busy="true"><div class="sk" style="width:30%"></div><div class="sk"></div><div class="sk" style="width:70%"></div></div>'],
 failed:['Load failed','<div class="sheet state" role="alert"><p>The reports could not be loaded.</p><button class="btn">Try again</button></div>'],
 access:['Permission removed','<div class="sheet state" role="alert"><p><b>No Access</b><br>You do not have permission to print reports.</p></div>'],
 cancelled:['Cancelled tournament','<div class="sheet state"><p>This tournament was cancelled, so it has no reports.</p></div>'],
 team:['Team tournament','<div class="sheet state"><p>Reports for team tournaments are not available yet.</p></div>']};
const badge=r=>r.version?`<span class="badge ${r.version==='Final'?'':'early'}">${r.version}</span>`:'';
const icon=n=>`<span class="icon" aria-hidden="true">${n}</span>`;
const file={cut:'cut-sheet.html',bracket:'bracket.html',slips:'finals-recap-sheet.html'};
// Rounds: bowlers left, sheets, sheets still waiting on a name.
const ROUNDS={before:[[35,3,0],[32,16,3],[16,8,8],[8,4,4],[4,2,2],[2,1,1]],after:[[35,3,0],[32,16,0],[16,8,0],[8,4,0],[4,2,0],[2,1,0]],elim:[[12,4,0],[8,4,2],[4,2,2],[2,1,1]]};
const roundName=z=>z===2?'Final':st.value==='elim'?`Round ${{12:1,8:2,4:3}[z]}`:`Round of ${z}`;
let slipRound='35',slipAll=true;
const slipCount=(m,open)=>`${m} sheet${m===1?'':'s'}`+(open?`, ${open} not yet determined`:'');
const slipPrint=r=>{const R=ROUNDS[st.value==='elim'?'elim':r.version==='Final'?'after':'before'],[z,m,open]=R.find(x=>x[0]==slipRound)??R[0];const none=open===m&&!slipAll;
 return `<div class="slips"><label for="rd">Round</label><select id="rd">${R.map(([z])=>`<option value="${z}" ${z==slipRound?'selected':''}>${roundName(z)}</option>`).join('')}</select>
 <p class="muted">${slipCount(m,open)}</p>${open?`<label class="tick"><input type="checkbox" id="all" ${slipAll?'checked':''}> Include sheets not yet determined</label>`:''}
 ${none?'<p class="note">No sheet in this round is determined yet.</p>':`<div class="now"><a class="btn primary" href="finals-recap-sheet.html?kind=${st.value==='elim'?'elim':'bracket'}&round=${z}${slipAll?'':'&known'}" target="_blank" rel="noopener">${icon('print')}Print<span class="sr"> Finals Recap Sheet, ${roundName(z)}, opens in a new tab</span></a>${badge(r)}</div>`}</div>`};
const printLink=(r,cls='primary')=>r.reason?'':`<a class="btn ${cls}" href="${file[r.id]}${r.version==='Projected'?'?v=projected':r.version==='Before roll call'?'?v=before':''}" target="_blank" rel="noopener">${icon('print')}Print<span class="sr"> ${r.name}, opens in a new tab</span></a>`;
const saveButton=r=>r.saved?`<button class="btn" data-save="${r.id}" aria-label="Remake ${r.name}" ${r.busy?'disabled':''}>${r.busy?'Saving':'Remake'}</button>`
 :r.canSave?`<button class="btn" data-save="${r.id}" aria-label="Save public copy of ${r.name}" ${r.busy?'disabled':''}>${r.busy?'Saving':'Save public copy'}</button>`:'';
const savedLink=r=>r.saved?`<a href="${file[r.id]}" target="_blank" rel="noopener">Saved ${r.saved}<span class="sr">, ${r.name}, opens in a new tab</span></a>`:'';
const warnNote=t=>`<p class="note warn">${icon('warning')}<span>${t}</span></p>`;
const errNote=t=>`<p class="note err" role="alert">${icon('error')}<span>${t}</span></p>`;
const app=document.getElementById('app');
document.body.insertAdjacentHTML('afterbegin',`<div class="mockbar"><label>Sample state <select id="st">${Object.entries(STATES).map(([k,[n]])=>`<option value="${k}">${n}</option>`).join('')}</select></label><button id="dk">Light / dark</button></div>`);
app.innerHTML=`<nav class="side" aria-label="Tournament Portal"><a href="#">${icon('home')}Overview</a><a href="#">${icon('folder')}Artifacts</a>
<h2>Setup</h2><a href="#">${icon('water_drop')}Lane Pattern</a><a href="#">${icon('groups')}Side Cuts</a>
<h2>Competition</h2><a href="#">${icon('view_column')}Lane Assignments</a><a href="#">${icon('scoreboard')}Scores</a>
<h2>Money</h2><a href="#">${icon('receipt_long')}Fines</a>
<h2>Wrap-up</h2><a class="on" href="#" aria-current="page">${icon('description')}Reports</a></nav>
<main><div class="head"><h1>Reports</h1></div><div id="body"></div></main>`;
let rows;
const render=()=>document.getElementById('body').innerHTML=typeof rows==='string'?rows:drawRows(rows);
const pick=()=>{const s=STATES[st.value][1];rows=typeof s==='string'?s:s();render()};
st.onchange=pick;dk.onclick=()=>document.documentElement.classList.toggle('dark');
const qs=new URLSearchParams(location.search);if(qs.has('st'))st.value=qs.get('st');pick();
app.addEventListener('change',e=>{if(e.target.id==='rd'){slipRound=e.target.value;slipAll=true}else if(e.target.id==='all')slipAll=e.target.checked;else return;const id=e.target.id;render();document.getElementById(id)?.focus()});
app.onclick=e=>{const b=e.target.closest('[data-save]');if(!b)return;const r=rows.find(x=>x.id===b.dataset.save),mine=rows;r.busy=1;r.error='';render();
 setTimeout(()=>{r.busy=0;r.stale=0;r.canSave=0;r.saved='Aug 22, 2027 6:04 PM';if(rows===mine){render();document.querySelector(`[data-save=${r.id}]`).focus()}
  document.querySelector('.toast')?.remove();document.body.insertAdjacentHTML('beforeend',`<div class="toast" role="status">${r.name} saved.</div>`);setTimeout(()=>document.querySelector('.toast')?.remove(),4000)},1400)};
