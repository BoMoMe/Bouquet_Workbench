'use strict';
const names={random:'Random legal cut',rare_type:'Rare-type greedy',lookahead_2:'Two-step planner',lookahead_4:'Four-step planner'};
const percent=x=>(100*x).toFixed(1)+'%';
let data;
function render(){
  let rows=data.boards.filter(b=>document.querySelector('#size').value==='all'||b.size===Number(document.querySelector('#size').value));
  const mode=document.querySelector('#sort').value;
  rows.sort((a,b)=>mode==='hard'?a.policies.lookahead_4.successRate-b.policies.lookahead_4.successRate:mode==='gap'?(b.policies.lookahead_4.successRate-b.policies.rare_type.successRate)-(a.policies.lookahead_4.successRate-a.policies.rare_type.successRate):a.size-b.size||a.seed-b.seed);
  document.querySelector('#boards').innerHTML=rows.map(b=>`<tr><td><a href="/?boards=${encodeURIComponent(b.id)}" target="_blank" rel="noopener">${b.size}×${b.size} · seed ${b.seed}</a></td><td>${percent(b.fillRate)}</td><td>${b.types}</td>${Object.keys(names).map(p=>`<td title="${b.policies[p].wins}/${b.policies[p].trials} clears; mean ${b.policies[p].meanRemaining.toFixed(1)} flowers left"><span class="meter"><i style="width:${100*b.policies[p].successRate}%"></i></span>${percent(b.policies[p].successRate)}</td>`).join('')}<td><button data-replay="${b.id}">Watch</button></td></tr>`).join('');
}
fetch('summary.json',{cache:'no-store'}).then(r=>{if(!r.ok)throw Error('Study results are not ready yet.');return r.json();}).then(result=>{
  data=result;
  document.querySelector('#status').textContent=`${data.boards.length} recorded boards · ${data.botVersion} · ${data.complete?'Complete':'Partial run'}`;
  document.querySelector('#conditions').textContent=`${data.countPerSize} boards each at 5×5, 6×6 and 7×7. Seeds 10000–10049; node 1; 5–6 types; all three biases 0.5; 200,000 construction nodes; 60-second safety deadline. Every certified result is included, regardless of fill. Each bot has ${data.trialsPerPolicy} reproducible tie-breaking trials per board. Planners consider all immediate moves, then a five-move beam per future step. No boosters, undo or certificate access.`;
  document.querySelector('#warning').textContent=data.warning;
  document.querySelector('#summary').innerHTML=data.summary.map(s=>`<tr><td>${s.size}×${s.size}</td><td>${names[s.policy]}</td><td>${s.boards}</td><td>${percent(s.successRate)}</td><td>${s.conservativeBoardMean95Interval.map(percent).join(' – ')}</td></tr>`).join('');
  render();
}).catch(e=>{document.querySelector('#status').textContent=e.message;});
document.querySelectorAll('select').forEach(s=>s.addEventListener('change',()=>{if(data)render();}));

let replay, replayStep=0;
const palette=['#eee8f4','#f2949f','#d5ba68','#8eb8eb','#ad8bd2','#90c6a0','#e992c0','#80c8c6','#b5bb70','#cca385','#9ca3db','#e6a278','#bfa1ca'];
const policySelect=document.querySelector('#policy');
for(const [key,label] of Object.entries(names)){const option=new Option(label,key);policySelect.add(option);}
function showReplay(){
  if(!replay)return;
  const trial=replay.results.policies[policySelect.value][Number(document.querySelector('#trial').value)];
  replayStep=Math.max(0,Math.min(replayStep,trial.trace.length));
  let cells=[...replay.cells], removed=new Set();
  for(let k=0;k<replayStep;k++){
    const m=trial.trace[k], n=replay.size, t=cells[m.start];
    const dx=Math.sign(m.end%n-m.start%n),dy=Math.sign(Math.floor(m.end/n)-Math.floor(m.start/n));
    const length=Math.max(Math.abs(m.end%n-m.start%n),Math.abs(Math.floor(m.end/n)-Math.floor(m.start/n)));
    removed=new Set();
    for(let j=0;j<=length;j++){const i=m.start+j*(dx+n*dy);if(cells[i]===t){cells[i]=0;removed.add(i);}}
  }
  const grid=document.querySelector('#replayBoard');grid.style.gridTemplateColumns=`repeat(${replay.size},1fr)`;
  grid.replaceChildren(...cells.map((t,i)=>{const tile=document.createElement('div');tile.textContent=t||'';tile.style.cssText=`aspect-ratio:1;display:grid;place-items:center;border-radius:10px;font-weight:700;background:${palette[t]};outline:${removed.has(i)?'2px solid #9871c9':'none'};color:#342446`;return tile;}));
  document.querySelector('#step').textContent=`Cut ${replayStep} / ${trial.trace.length}`;
  document.querySelector('#replayOutcome').textContent=`${trial.cleared?'Cleared':'Stopped with no legal cuts'} · ${trial.remaining} flowers left at the end · ${trial.expanded} forecast states evaluated`;
  document.querySelector('#prev').disabled=!replayStep;document.querySelector('#next').disabled=replayStep===trial.trace.length;
}
document.querySelector('#boards').addEventListener('click',async e=>{
  const button=e.target.closest('[data-replay]');if(!button)return;
  button.disabled=true;
  try{const response=await fetch(`boards/${encodeURIComponent(button.dataset.replay)}.json`);if(!response.ok)throw Error('Replay unavailable');replay=await response.json();replayStep=0;
    const select=document.querySelector('#trial');select.replaceChildren(...Array.from({length:replay.results.trials},(_,i)=>new Option(`Trial ${i+1}`,i)));
    document.querySelector('#replayTitle').textContent=`${replay.size}×${replay.size} · bot replay`;
    document.querySelector('#replay').hidden=false;showReplay();document.querySelector('#replay').scrollIntoView({behavior:'smooth'});
  }catch(error){document.querySelector('#status').textContent=error.message;}finally{button.disabled=false;}
});
policySelect.addEventListener('change',()=>{replayStep=0;showReplay();});
document.querySelector('#trial').addEventListener('change',()=>{replayStep=0;showReplay();});
document.querySelector('#prev').addEventListener('click',()=>{replayStep--;showReplay();});
document.querySelector('#next').addEventListener('click',()=>{replayStep++;showReplay();});
