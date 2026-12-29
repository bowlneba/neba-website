const files=[
 ['Final standings and financials','Results','Public','','Jul 12, 2026','PDF, 312 KB'],
 ['Match play bracket','Results','Public','','Jul 12, 2026','PDF, 204 KB'],
 ['Squad results','Results','Public','','Jul 12, 2026','PDF, 188 KB'],
 ['Saturday recap sheets','Results','Staff only','Sat 6:00 PM','Jul 11, 2026','JPEG, 2.4 MB'],
 ['Lineage statement','Financial','Staff only','','Jul 12, 2026','PDF, 96 KB'],
 ['Prize list sent to USBC','USBC','Staff only','','Jul 20, 2026','Excel, 41 KB']];
const who='td@example.org';
const staff=a=>a==='Public'?'Public':'<span class="staff"><span class="icon">lock</span>Staff only</span>';
const actions=n=>`<button class="btn" onclick="openForm('${n}')">Edit</button> <button class="btn danger" onclick="del('${n}')">Delete</button>`;
function sidebar(){return `<nav class="side"><a href="#"><span class="icon">home</span>Overview</a><a class="on" href="#"><span class="icon">folder</span>Artifacts</a>
<h2>Setup</h2><a href="#"><span class="icon">water_drop</span>Lane Pattern</a><a href="#"><span class="icon">groups</span>Side Cuts</a>
<h2>Competition</h2><a href="#"><span class="icon">view_column</span>Lane Assignments</a><a href="#"><span class="icon">scoreboard</span>Scores</a>
<h2>Money</h2><a href="#"><span class="icon">receipt_long</span>Fines</a></nav>`}
function dialogs(){document.body.insertAdjacentHTML('beforeend',`
<button class="btn toggle" onclick="document.documentElement.classList.toggle('dark')">Light / dark</button>
<dialog id="form"><form class="dlg" method="dialog"><h2 id="ft"></h2>
<div id="fw"><button type="button" class="drop" id="drop"><span class="icon">upload_file</span> <span id="fn">Choose a file</span><br><span class="muted">PDF, Word, Excel or image, up to 25 MB</span></button></div>
<div><label for="n">Name (required)</label><input id="n" type="text" aria-describedby="nh"><span id="nh" class="muted">Bowlers see this as the link text.</span></div>
<div><label for="c">Category (required)</label><select id="c"><option>Results</option><option>Financial</option><option>USBC</option></select></div>
<fieldset><legend>Who can see it (required)</legend><label class="choice"><input type="radio" name="a" value="s" checked> Staff only</label><label class="choice"><input type="radio" name="a" value="p"> Public, on the tournament page</label></fieldset>
<div><label for="s">Squad</label><select id="s"><option>None</option><option>Sat 6:00 PM</option><option>Sun 9:00 AM</option><option>Sun 12:30 PM</option></select></div>
<div class="foot"><button class="btn">Cancel</button><button class="btn primary" id="save">Upload</button></div></form></dialog>
<dialog id="conf"><form class="dlg" method="dialog"><h2>Delete this artifact?</h2><p id="cm"></p><div class="foot"><button class="btn">Cancel</button><button class="btn danger">Delete artifact</button></div></form></dialog>`);
 let picked=false;const check=()=>save.disabled=editing?!n.value.trim():!(picked&&n.value.trim());
 drop.onclick=()=>{picked=true;fn.textContent='rip-callahan-standings.pdf';check()};n.oninput=check;
 window.resetForm=()=>{picked=false;fn.textContent='Choose a file';check()}}
let editing=false;
function openForm(name){editing=!!name;const f=files.find(x=>x[0]===name);
 ft.textContent=editing?'Edit artifact':'Upload a file';fw.hidden=editing;save.textContent=editing?'Save changes':'Upload';
 n.value=f?f[0]:'';c.value=f?f[1]:'Results';document.querySelector(`[name=a][value=${f&&f[2]==='Public'?'p':'s'}]`).checked=true;s.value=f&&f[3]?f[3]:'None';
 resetForm();form.showModal()}
function del(name){cm.textContent=`"${name}" and its file are removed. This cannot be undone.`;conf.showModal()}
if(location.hash==='#dark')document.documentElement.classList.add('dark');
