const $ = id => document.getElementById(id);
const colors = ['#ee888c','#e9ac51','#73a5d5','#9c7bc5','#75ad8a','#d780af','#66bcb8','#b2b962','#a98b70','#8791c4','#dc9771','#b698be'];
const title = s => s.replace(/([a-z])([A-Z])/g,'$1 $2');
const escape = s => String(s ?? '').replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
let cards=[], config, abort, prebuilt=[], themes=[], defaults, methodTunings={}, activeMethod='PushInsert', preferredProfile='FreeFlow', choiceSettings={}, manualSettings={seedBias:null};
async function api(path,data,signal) {
    const r=await fetch('/api/'+path,data===undefined?{signal}:{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(data),signal});
    const json=await r.json(); if(!r.ok) throw Error(json.error||r.statusText); return json;
}
const sharedFields=['candidates','constructionNodes','searchNodes','timeBudgetMilliseconds','rankCandidates'];
const methodFields={
    PushInsert:['pushInsertFlowers','pushInsertPreferredChainDepth','pushInsertMinimumTypes','pushInsertMaximumTypes','pushInsertMinimumFlowersPerType','pushInsertMaximumFlowersPerType'],
    Manual:[],
    ChoiceWeave:['pushInsertFlowers','pushInsertMinimumTypes','pushInsertMaximumTypes','pushInsertMinimumFlowersPerType','pushInsertMaximumFlowersPerType'],
    Spider:['spiderMinimumTypes','spiderMaximumTypes','spiderMaximumFlowersPerType','spiderMinimumCuts','spiderMaximumCuts','spiderMinimumDepth','spiderMaximumDepth','spiderConstraint'],
    PrebuiltStyle:['prebuiltStyleMinimumTypes','prebuiltStyleMaximumTypes','prebuiltStyleMinimumFlowersPerType','prebuiltStyleMaximumFlowersPerType','prebuiltStyleMinimumDepth','prebuiltStyleMaximumDepth','prebuiltStyleExtraGapWeightPercent'],
    Dependency:['dependencyMinimumCuts','dependencyMaximumCuts'],
    ReverseConstruction:['themeIndex','stage','initialFlowers','maximumFlowers','initialTypes','maximumTypes','stagesPerNewType','diagonalStage','gapStage','placementAttempts'],
    InterlockWeave:[],SolvableShuffle:[],Prebuilt:[]
};
function tuning() {
    const result={...defaults,...methodTunings[activeMethod]};
    for(const e of document.querySelectorAll('[data-field]')) result[e.dataset.field]=e.type==='checkbox'?e.checked:e.tagName==='SELECT'&&e.dataset.field!=='boardSize'?e.value:Number(e.value);
    result.pushInsertNoFillers=$('noFillers').checked; return result;
}
function choiceTuning() {
    const result=Object.fromEntries(Object.keys(config.choiceDefaults).map(k=>[k,choiceSettings[k]??config.choiceDefaults[k]]));
    for(const e of document.querySelectorAll('[data-choice]'))result[e.dataset.choice]=Number(e.value);
    return result;
}
const manualFields=['seedBias','chainOrientationBias','chainGroupCountBias','minimumGroups','minimumTypes','maximumTypes'];
function manualTuning() {
    return Object.fromEntries(manualFields.map(k=>{
        const input=document.querySelector(`[data-manual="${k}"]`);
        return [k,input?(input.value.trim()===''?null:Number(input.value)):manualSettings[k]];
    }));
}
function saveSettings() {
    methodTunings[activeMethod]=tuning();choiceSettings=choiceTuning();manualSettings=manualTuning();
    localStorage.setItem('bouquet.workbench.settings.v2',JSON.stringify({method:activeMethod,methodTunings,choiceSettings,manualSettings,seed:$('seed').value,node:$('node').value,count:$('count').value,columns:$('columns').value,profile:preferredProfile,sameTypeCycle:$('sameTypeCycle').checked,fullBoardsOnly:$('fullBoardsOnly').checked,advanceSeed:$('advanceSeed').checked,advanceNode:$('advanceNode').checked,theme:$('theme').value,showTypeNumbers:$('showTypeNumbers').checked}));
}
function renderTuning() {
    const effective={...defaults,...methodTunings[activeMethod]};
    $('boardSize').value=String(effective.boardSize||5);
    $('noFillers').checked=effective.pushInsertNoFillers;
    $('noFillers').closest('label').hidden=!['PushInsert','ChoiceWeave'].includes(activeMethod);
    $('tuning').innerHTML=[['Search budgets',sharedFields],['Method controls',methodFields[activeMethod]||[]]].map(([heading,fields])=>(activeMethod==='Manual'?'':`<div class="tuning-group">${heading}</div>`)+fields.filter(k=>activeMethod==='Manual'?false:!(activeMethod==='ChoiceWeave'&&k==='rankCandidates')).map(k=>{
        const v=effective[k];
        const input=typeof v==='boolean'?`<input data-field="${k}" type="checkbox" ${v?'checked':''}>`:typeof v==='string'?`<select data-field="${k}">${['ExactCutOrder','IndependentCutOrder','MultipleSolutions'].map(x=>`<option value="${x}" ${x===v?'selected':''}>${title(x)}</option>`).join('')}</select>`:`<input data-field="${k}" type="number" value="${v}">`;
        return `<label>${title(k[0].toUpperCase()+k.slice(1)).replace(activeMethod==='ChoiceWeave'?'Push Insert ':'\u0000','')}${input}</label>`;
    }).join('')).join('');
    if(activeMethod==='ChoiceWeave'){
        const choices=Object.fromEntries(Object.keys(config.choiceDefaults).map(k=>[k,choiceSettings[k]??config.choiceDefaults[k]]));
        $('tuning').innerHTML+='<div class="tuning-group">Choice search</div>'+Object.entries(choices).map(([k,v])=>`<label>${title(k[0].toUpperCase()+k.slice(1))}<input data-choice="${k}" type="number" value="${v}"></label>`).join('');
    }
    $('manualSettings').hidden=activeMethod!=='Manual';
    if(activeMethod==='Manual')$('tuning').closest('details').open=true;
    for(const key of manualFields){const input=document.querySelector(`[data-manual="${key}"]`);if(input)input.value=manualSettings[key]??'';}
    profileHint();
}
function profileHint() {
    const forced=['PushInsert','PrebuiltStyle','ChoiceWeave','Manual'].includes(activeMethod);
    $('profile').disabled=forced;
    $('profile').closest('label').hidden=activeMethod==='Manual';
    $('profile').value=forced?'FreeFlow':preferredProfile;
    $('profileHint').textContent=activeMethod==='Manual'?'MG: centered A_A_A seed, then a gapped chain ending with a touching opening. Set the three bias values in Generator tuning. 5×5–7×7; core: center cell, middle 2×2, or middle 3×3 respectively.':activeMethod==='ChoiceWeave'?'Construction cycles through types in order. Same type cycle keeps the palette aligned across boards; turn it off to vary the palette per board. Always Free Flow.':forced?'This method is organically constructed and always uses Free Flow. The chosen profile is retained for other methods.':$('profile').value==='Cycle'?'Cycles Easy → Medium → Hard by level. Enable Advance level / node to cycle within a batch.':$('profile').value==='FreeFlow'?'No difficulty-tier restrictions. Spider uses multiple solutions in Free Flow, matching the MVP.':'Uses the MVP’s '+$('profile').value+' rules. No new difficulty policy is added by the workbench.';
}
const width=c=>c.data.width||c.data.size;
const height=c=>c.data.height||c.data.size;
function trace(w,a,b) {
    const dx=b%w-a%w,dy=Math.floor(b/w)-Math.floor(a/w);
    if(a===b||!(dx===0||dy===0||Math.abs(dx)===Math.abs(dy)))return[];
    return Array.from({length:Math.max(Math.abs(dx),Math.abs(dy))+1},(_,i)=>a+i*(Math.sign(dx)+w*Math.sign(dy)));
}
function derive(data) {
    const w=data.width||data.size, state=[...data.cells], steps=[];
    for(const cut of data.solution||[]) {
        const path=trace(w,cut.start,cut.end),type=state[cut.start];
        const removed=path.filter(i=>state[i]===type);steps.push({cut,path,removed,type});removed.forEach(i=>state[i]=0);
    }
    const construction=steps.reverse(),depths=[],edges=[];
    construction.forEach((g,i)=>{
        const parents=construction.slice(0,i).map((p,j)=>p.path.some(k=>g.removed.includes(k))?j:-1).filter(j=>j>=0);
        depths[i]=1+Math.max(0,...parents.map(j=>depths[j]));parents.forEach(j=>edges.push([j,i]));
    });
    return {version:'geometry-v1',computedAt:new Date().toISOString(),construction,groups:construction.length,depth:Math.max(0,...depths),edges,diagonal:(data.solution||[]).filter(c=>c.start%w!==c.end%w&&Math.floor(c.start/w)!==Math.floor(c.end/w)).length,openings:legalCount(data.cells,w)};
}
function legalCount(cells,w) {
    const seen=new Set();
    for(let a=0;a<cells.length;a++)if(cells[a])for(let b=a+1;b<cells.length;b++)if(cells[a]===cells[b]) {
        const p=trace(w,a,b);if(p.length&&p.every(i=>!cells[i]||cells[i]===cells[a]))seen.add(p.filter(i=>cells[i]).join(','));
    }
    return seen.size;
}
function frame(cells,label,moves=[]) { return {cells:[...cells],label,moves:[...moves]}; }
function resetTimeline(c) {
    if(!c.data.cells)return;
    const g=c.data.analysis.construction;
    const actual=$('timelineSource').value!=='reconstruction'&&c.data.generationHistory?.frames?.length;
    const all=[],state=c.data.cells.map(()=>0);
    if(actual) {
        for(const recorded of c.data.generationHistory.frames) {
            all.push({...frame(recorded.cells,recorded.label),phase:recorded.phase,owners:recorded.owners,operation:recorded});
        }
        c.historySource=c.data.method==='Manual'?'MG · actual construction':'Actual accepted generation';
    } else {
        all.push(frame(state,'Empty board'));
        g.forEach((x,i)=>{x.removed.forEach(k=>state[k]=c.data.cells[k]);all.push(frame(state,`Reconstructed placement ${i+1} / ${g.length}`));});
        if(!g.length)all.push(frame(c.data.cells,'Original board'));
        c.historySource='Reconstructed from certificate · original generation history unavailable';
        if(c.data.generationHistory)c.historySource='Final group reconstruction';
    }
    c.fullIndex=all.length-1;
    const currentCells=[...c.data.cells],moves=[];
    (c.data.method==='Manual'&&c.data.stage==='seed'?[]:[...g].reverse()).forEach((x,i)=>{x.removed.forEach(k=>currentCells[k]=0);moves.push({...x.cut,removed:x.removed});all.push({...frame(currentCells,`Cut ${i+1} / ${g.length}`,moves),phase:'cut'});});
    c.frames=all;c.cursor=c.fullIndex;c.selected=null;
    c.message=c.data.method==='Manual'?(c.data.stage==='seed'?'Seed ready: A_A_A.':`MG chain ready · ${c.data.groupCount} groups${c.data.searchLimited?' · work budget reached':''}.`):actual?'Actual pushes and insertions recorded. From empty begins generation.':'Original push/insert history unavailable; placements are reconstructed.';
}

function newCard(data) {
    if(data.cells){data.width??=data.size;data.height??=data.size;data.analysis??=derive(data);}
    const c={data,busy:false,selected:null,message:''};resetTimeline(c);return c;
}
function current(c){return c.frames[c.cursor];}
function move(c,delta){if(c.busy||!c.frames)return;c.cursor=Math.max(0,Math.min(c.frames.length-1,c.cursor+delta));c.selected=null;c.message=current(c).label;render();}
// Summaries use the complete saved board/certificate, never the current playback frame.
function boardStats(d) {
    const state=[...d.cells],w=d.width||d.size,counts={};let diagonal=0,horizontal=0,vertical=0;
    for(const cut of d.solution||[]){
        const line=trace(w,cut.start,cut.end),type=state[cut.start];
        const removed=line.filter(i=>type&&state[i]===type);counts[removed.length]=(counts[removed.length]||0)+1;
        removed.forEach(i=>state[i]=0);
        if(Math.floor(cut.start/w)===Math.floor(cut.end/w))horizontal++;
        else if(cut.start%w===cut.end%w)vertical++;else diagonal++;
    }
    return {flowers:d.cells.filter(Boolean).length,capacity:d.cells.length,cuts:(d.solution||[]).length,diagonal,horizontal,vertical,counts};
}
function statsMarkup(stats,scope) {
    const pct=(n,total)=>total?(100*n/total).toFixed(1)+'%':'—';
    const cutRate=n=>`${n} · ${pct(n,stats.cuts)}`;
    const fourPlus=Object.entries(stats.counts).filter(([n])=>Number(n)>=4).reduce((sum,[,n])=>sum+n,0);
    const tile=(label,value)=>`<div class="stat"><span>${label}</span><strong>${value}</strong></div>`;
    return `<div class="stat-grid">${tile('Fill rate',pct(stats.flowers,stats.capacity))}${tile('Flowers / cells',`${stats.flowers} / ${stats.capacity}`)}${tile('Solution cuts',stats.cuts)}${tile('Diagonal',cutRate(stats.diagonal))}${tile('Horizontal',cutRate(stats.horizontal))}${tile('Vertical',cutRate(stats.vertical))}${tile('2-flower cuts',cutRate(stats.counts[2]||0))}${tile('3-flower cuts',cutRate(stats.counts[3]||0))}${tile('4+ flower cuts',cutRate(fourPlus))}</div><p class="note">${scope} · cut sizes and directions follow the saved clearing solution.</p>`;
}
function render() {
    const playable=cards.filter(c=>c.frames&&!c.busy);
    $('previousAll').disabled=!playable.some(c=>c.cursor>0);
    $('stepAll').disabled=!playable.some(c=>c.cursor<c.frames.length-1);
    $('empty').hidden=!!cards.length;$('total').textContent=cards.length+' boards';$('boards').style.setProperty('--columns',$('columns').value);
    const theme=themes.find(t=>t.name===$('theme').value),night=$('theme').value==='night',showTypeNumbers=$('showTypeNumbers').checked;
    $('boards').innerHTML=cards.map((c,i)=>{
        const d=c.data;
        if(!d.cells)return `<article class="card"><div class="card-head"><strong>Board ${i+1}</strong><span class="badge error">${escape(d.status)}</span></div><p>${escape(d.diagnostic||d.error)}</p><p class="meta">Seed ${d.seed} · ${escape(d.method)}</p></article>`;
        const choice=d.choiceAnalysis||Object.values(d.researchAnalyses||{}).find(a=>a.status==='Complete'&&a.pressure?.version==='choice-pressure-v1')?.pressure;
        const m=d.analysis,f=current(c),next=c.frames[c.cursor+1],changed=next?f.cells.map((v,k)=>v!==next.cells[k]?k:-1).filter(k=>k>=0):[];
        const nodes=m.construction, owner=new Map();nodes.forEach((g,j)=>g.removed.forEach(k=>owner.set(k,j+1)));
        return `<article class="card"><div class="card-head"><div><strong>${d.source?'Recorded '+d.source.level:'Board '+(i+1)}</strong><div class="meta">${escape(d.source?.pack||`Seed ${d.seed} · Node ${d.node}`)}<br>${escape(title(d.method||'Imported'))} · ${escape(d.effectiveProfile||d.profile||'Recorded')} · ${width(c)}×${height(c)}${d.methodRevision?`<br>${escape(d.methodRevision)}`:''}</div></div><span class="badge">${d.method==='Manual'&&d.stage==='seed'?'SEED':d.certified?'CERTIFIED':'IMPORTED'}</span></div>
        <div class="board ${night?'board-night':''}" style="grid-template-columns:repeat(${width(c)},1fr);aspect-ratio:${width(c)}/${height(c)}">${f.cells.map((v,k)=>`<button class="tile ${c.selected===k?'selected':''} ${$('overlay').value==='next'&&changed.includes(k)?'next':''}" data-card="${i}" data-cell="${k}" aria-label="Row ${Math.floor(k/width(c))+1} column ${k%width(c)+1}, type ${v}" ${!v?'disabled':''}>${v?theme?`<img src="${escape(theme.images[(v-1)%theme.images.length])}" alt="${v}">${showTypeNumbers?`<small>${v}</small>`:''}`:`<span class="flower" style="--color:${colors[(v-1)%colors.length]}">${showTypeNumbers?v:''}</span>`:''}${$('overlay').value==='groups'?`<small>${f.owners?.[k]||owner.get(k)||''}</small>`:''}</button>`).join('')}</div>
        <div class="timeline"><button data-action="previous" data-i="${i}" ${c.cursor===0||c.busy?'disabled':''}>← Previous</button><input type="range" min="0" max="${c.frames.length-1}" value="${c.cursor}" data-timeline="${i}" aria-label="Board ${i+1} timeline"><button data-action="next" data-i="${i}" ${c.cursor===c.frames.length-1||c.busy?'disabled':''}>Next →</button></div><div class="phase"><strong>${escape(c.historySource)}</strong><br>${escape(f.label)} · ${c.cursor} / ${c.frames.length-1}</div>
        <div class="toolbar"><button data-action="empty" data-i="${i}">From empty</button><button data-action="original" data-i="${i}">Original</button><button data-action="reset" data-i="${i}">Reset history</button><button data-action="solve" data-i="${i}">Check solvable</button><button data-action="analyse" data-i="${i}" ${!d.id||(d.method==='Manual'&&!d.certified)||width(c)!==5||height(c)!==5?'disabled':''}>Analyse choices</button><button data-action="export" data-i="${i}">Export</button></div>
        <div class="board-stats">${statsMarkup(boardStats(d),'Original board')}${d.finalPair?.fallback?`<p class="note">Final fill: random type · ${d.finalPair.shortcutSafe?'shortcut check passed':'shortcut safety not guaranteed'}</p>`:''}</div><div class="metrics">${f.cells.filter(Boolean).length} flowers left · ${f.moves.length} cuts<br>${m.openings} initial legal cuts · ${m.groups} certificate groups<br>Depth ${m.depth} · ${m.diagonal} diagonal cuts · ${Math.round(d.elapsedMilliseconds||0)} ms<br>Analysis saved · ${escape(m.version)}${choice?`<br><strong>Choice pressure ${choice.score.toFixed(1)}</strong><br>${choice.decisionStates}/${choice.sampledStates} states with meaningful choices · ${choice.delayedLosingCuts} delayed losing cuts<br>Greedy clears ${choice.greedyClears}/${choice.policyTrials} · cleanup onset ${(100*choice.cleanupOnsetFraction).toFixed(0)}%<br><span class="note">Research heuristic, not a human difficulty rating.</span>`:''}</div><div class="message" role="status">${escape(c.message)}</div>
        <details><summary>Findings & saved statistics (${d.findings?.length||0})</summary><div>${(d.findings||[]).map(n=>`<div class="finding">${escape(n.text)}<div class="meta">${escape(n.at)}</div></div>`).join('')}</div><p class="note">${escape(m.interpretation||'Certificate-relative geometry; not a difficulty score.')}<br>${d.solverResults?.length||0} stored solver positions.</p><textarea data-note="${i}" placeholder="Observation, hypothesis, or playtest finding…" aria-label="Board ${i+1} finding">${escape(c.noteDraft||'')}</textarea><button data-action="note" data-i="${i}" ${!d.id?'disabled':''}>Save finding</button></details></article>`;
    }).join('');
    const good=cards.filter(c=>c.data.cells);
    const aggregate={flowers:0,capacity:0,cuts:0,diagonal:0,horizontal:0,vertical:0,counts:{}};
    for(const c of good){const stats=boardStats(c.data);for(const k of ['flowers','capacity','cuts','diagonal','horizontal','vertical'])aggregate[k]+=stats[k];for(const [k,n] of Object.entries(stats.counts))aggregate.counts[k]=(aggregate.counts[k]||0)+n;}
    $('batchStats').innerHTML=`<h2>Board statistics <span class="meta">${good.length} loaded · ${cards.length-good.length} unsuccessful</span></h2>`+(good.length?statsMarkup(aggregate,'All loaded boards · pooled rates'):'<p class="note">Generate or load boards to compare fill rate, cut directions and cut sizes.</p>');
    $('summary').textContent=good.length?`${good.length}/${cards.length} loaded · mean initial legal cuts ${(good.reduce((s,c)=>s+c.data.analysis.openings,0)/good.length).toFixed(1)} · mean construction depth ${(good.reduce((s,c)=>s+c.data.analysis.depth,0)/good.length).toFixed(1)}.`:'No successful boards yet.';
}
async function choose(i,k) {
    const c=cards[i];if(c.busy)return;
    if(c.selected===null){c.selected=k;render();return;}
    const start=c.selected;c.selected=null;c.busy=true;
    try {
        const f=current(c),p=await api('preview',{cells:f.cells,size:width(c),width:width(c),height:height(c),start,end:k});
        if(!p.isValid)c.message='Cannot cut: '+p.status;
        else{
            const cells=[...f.cells];p.flowers.forEach(j=>cells[j]=0);
            const moves=[...f.moves,{start,end:k,removed:p.flowers,at:new Date().toISOString()}];
            c.frames=c.frames.slice(0,c.cursor+1);c.frames.push(frame(cells,`Manual cut ${moves.length}`,moves));c.cursor++;
            c.message=cells.some(Boolean)?'Cut accepted. Previous / Next now undo and redo your branch.':'Board cleared — well played.';
        }
    }catch(e){c.message=e.message;}finally{c.busy=false;render();}
}
async function solve(c) {
    c.busy=true;c.message='Checking position (100k nodes / 2 seconds)…';render();
    try {
        const envelope=await api('solve',{cells:current(c).cells,size:width(c),width:width(c),height:height(c),id:c.data.id});
        const r=envelope.result;c.lastSolver=r;
        c.message=(envelope.cached?'Saved result · ':'')+(r.status==='Found'?`Clearable · ${r.solution.length} remaining cuts${r.isMinimum?' (minimum proven)':''}.`:r.status==='Unsolvable'?'Cannot clear this position. Try Previous.':r.status==='Unsupported'?'Solver currently supports square 5×5–7×7 only. Playback and manual play still work.':'Budget reached — solvability remains unknown.');
        if(c.data.id){const saved=await api('boards/'+c.data.id);c.data.solverResults=saved.solverResults;}
    }catch(e){c.message=e.message;}finally{c.busy=false;render();}
}
async function analyseChoices(c) {
    c.busy=true;c.message='Analysing original board choices (bounded search)…';render();
    try {
        const response=await api('boards/'+c.data.id+'/choice-analysis',{decisionStates:10,policyTrials:12,searchNodes:50000});
        c.data.researchAnalyses??={};c.data.researchAnalyses['choice-pressure-v1-10-12-50000']=response.analysis;
        c.message=response.analysis.status==='Complete'?(response.cached?'Saved analysis reused.':'Choice analysis saved to this board.'):'Search budget reached — choice analysis is unknown.';
    }catch(e){c.message=e.message;}finally{c.busy=false;render();}
}
function download(items) {
    const payload={schema:2,exportedAt:new Date().toISOString(),sourceSnapshot:JSON.parse(config.snapshot),settings:{method:activeMethod,profile:$('profile').value,tuning:tuning()},boards:items.map(c=>({...c.data,playtest:c.frames?{moves:current(c).moves,cells:current(c).cells,cursor:c.cursor,frames:c.frames}:null}))};
    const url=URL.createObjectURL(new Blob([JSON.stringify(payload,null,2)],{type:'application/json'}));
    const a=document.createElement('a');a.href=url;a.download='bouquet-session-'+Date.now()+'.json';a.click();setTimeout(()=>URL.revokeObjectURL(url),1000);
}
$('boards').onclick=async e=>{
    const tile=e.target.closest('[data-cell]');if(tile){choose(Number(tile.dataset.card),Number(tile.dataset.cell));return;}
    const b=e.target.closest('[data-action]');if(!b)return;const i=Number(b.dataset.i),c=cards[i];if(c.busy)return;
    switch(b.dataset.action){
        case 'previous':move(c,-1);break;case 'next':move(c,1);break;
        case 'empty':c.cursor=0;c.selected=null;c.message=current(c).label;render();break;
        case 'original':if(!c.frames[c.fullIndex]||c.frames[c.fullIndex].cells.some((v,k)=>v!==c.data.cells[k]))resetTimeline(c);c.cursor=c.fullIndex;c.selected=null;c.message=current(c).label;render();break;
        case 'analyse':analyseChoices(c);break;
        case 'reset':resetTimeline(c);render();break;case 'solve':solve(c);break;case 'export':download([c]);break;
        case 'note':{
            const text=document.querySelector(`[data-note="${i}"]`).value;
            try{const saved=await api('boards/'+c.data.id+'/findings',{text});c.data.findings=saved.findings;c.noteDraft='';c.message='Finding saved to this board on disk.';render();}catch(e){c.message=e.message;render();}break;
        }
    }
};
$('boards').oninput=e=>{if(e.target.dataset.note!==undefined)cards[Number(e.target.dataset.note)].noteDraft=e.target.value;};
$('boards').onchange=e=>{if(e.target.dataset.timeline!==undefined){const c=cards[Number(e.target.dataset.timeline)];if(!c.busy){c.cursor=Number(e.target.value);c.selected=null;render();}}};
function busyBatch(value){$('generate').disabled=value;$('loadPrebuilt').disabled=value;$('cancel').disabled=!value;}
$('generate').onclick=async()=>{
    const count=Number($('count').value),seed=Number($('seed').value),node=Number($('node').value);
    if(!Number.isInteger(count)||count<1||count>100||!Number.isInteger(seed)||Math.abs(seed)+count>2147483647||!Number.isInteger(node)||node<1){$('status').textContent='Use 1–100 boards, a 32-bit seed and positive node.';return;}
    const advanceSeed=$('advanceSeed').checked,advanceNode=$('advanceNode').checked;
    const manual=manualTuning();
    if(activeMethod==='Manual'&&['seedBias','chainOrientationBias','chainGroupCountBias'].some(k=>manual[k]===null||!Number.isFinite(manual[k])||manual[k]<0||manual[k]>1)){$('status').textContent='Set all three MG bias values from 0 to 1 in Generator tuning.';return;}
    const options={sameTypeCycle:$('sameTypeCycle').checked,method:activeMethod,profile:['PushInsert','PrebuiltStyle','ChoiceWeave','Manual'].includes(activeMethod)?'FreeFlow':$('profile').value,tuning:tuning(),choice:choiceTuning(),manual};
    saveSettings();abort=new AbortController();busyBatch(true);if(!$('append').checked)cards=[];
    const fullOnly=$('fullBoardsOnly').checked,maxAttempts=fullOnly?Math.min(200,count*20):count;
    let completed=0,attempts=0,rejected=0,lastError='';
    try{
        while(completed<count&&attempts<maxAttempts){
            if(abort.signal.aborted)break;
            const candidateSeed=seed+(advanceSeed?attempts:0),candidateNode=node+(advanceNode?completed:0);
            if(candidateSeed>2147483647){lastError='Seed range exhausted.';break;}
            $('status').textContent=fullOnly?`Picking full boards: ${completed} / ${count} · attempt ${attempts+1} · ${rejected} skipped…`:`Generating ${completed+1} / ${count}…`;
            attempts++;
            try{
                const data=await api('generate',{...options,seed:candidateSeed,node:candidateNode},abort.signal);
                if(fullOnly&&(!data.cells?.length||data.cells.some(v=>v===0))){rejected++;if(!advanceSeed)break;continue;}
                cards.push(newCard(data));completed++;
            }catch(e){
                if(e.name==='AbortError')break;
                if(fullOnly){lastError=e.message;break;}
                cards.push(newCard({status:'Error',seed:candidateSeed,method:options.method,error:e.message}));completed++;
            }
            render();
        }
        render();
        if(advanceSeed)$('seed').value=Math.min(2147483647,seed+attempts);if(advanceNode)$('node').value=node+completed;
        saveSettings();
        $('status').textContent=abort.signal.aborted?'Batch stopped. Completed boards kept.':fullOnly?`Picked ${completed} / ${count} full boards from ${attempts} attempts · ${rejected} skipped.${lastError?' '+lastError:completed<count?advanceSeed?' Attempt limit reached.':' Enable Advance seed to search further.':''}`:'Comparison ready. Boards and analysis saved on disk.';
    }finally{busyBatch(false);}
};
$('cancel').onclick=()=>abort?.abort();
$('loadPrebuilt').onclick=async()=>{
    const start=Number($('prebuiltStart').value),count=Number($('prebuiltCount').value);
    if(!Number.isInteger(start)||start<1||!Number.isInteger(count)||count<1||count>100){$('status').textContent='Use a positive level and 1–100 boards.';return;}
    const picks=prebuilt.filter(b=>b.pack===$('pack').value&&b.level>=start).slice(0,count);
    abort=new AbortController();busyBatch(true);if(!$('append').checked)cards=[];
    try{for(const pick of picks){if(abort.signal.aborted)break;cards.push(newCard(await api('boards/'+pick.id,undefined,abort.signal)));render();}$('status').textContent=`Loaded ${picks.length} recorded boards with saved statistics.`;}catch(e){$('status').textContent=e.name==='AbortError'?'Loading stopped.':e.message;}finally{busyBatch(false);}
};
$('resetAll').onclick=()=>{cards.filter(c=>c.frames&&!c.busy).forEach(resetTimeline);render();};
function stepAll(delta) {
    cards.filter(c=>c.frames&&!c.busy).forEach(c=>{
        c.cursor=Math.max(0,Math.min(c.frames.length-1,c.cursor+delta));
        c.selected=null;c.message=current(c).label;
    });
    render();
}
$('previousAll').onclick=()=>stepAll(-1);
$('stepAll').onclick=()=>stepAll(1);
$('timelineSource').onchange=()=>{cards.filter(c=>c.frames&&!c.busy).forEach(resetTimeline);render();};
$('boardSize').onchange=saveSettings;
$('fullBoardsOnly').onchange=saveSettings;
$('sameTypeCycle').onchange=saveSettings;
$('showTypeNumbers').onchange=()=>{render();saveSettings();};
$('overlay').onchange=render;$('columns').onchange=()=>{render();saveSettings();};$('export').onclick=()=>download(cards);
$('method').onchange=()=>{methodTunings[activeMethod]=tuning();choiceSettings=choiceTuning();manualSettings=manualTuning();activeMethod=$('method').value;renderTuning();saveSettings();};
$('profile').onchange=()=>{preferredProfile=$('profile').value;profileHint();saveSettings();};
$('resetTuning').onclick=()=>{methodTunings[activeMethod]={...defaults};if(activeMethod==='ChoiceWeave')choiceSettings={...config.choiceDefaults};if(activeMethod==='Manual')manualSettings={seedBias:null,chainOrientationBias:null,chainGroupCountBias:null,...config.manualDefaults};renderTuning();saveSettings();};
$('theme').onchange=()=>{render();saveSettings();};
async function refreshThemes(){const previous=$('theme').value;themes=(await api('themes')).map(t=>t.name==='flowerHeads'?{...t,images:t.images.filter(src=>!src.endsWith('/flower_04.png'))}:t);$('theme').innerHTML='<option value="primitives">Lavender primitives</option><option value="night">Midnight primitives</option>'+themes.map(t=>`<option value="${escape(t.name)}">${escape(t.name)} · ${t.images.length} images</option>`).join('');if([...$('theme').options].some(o=>o.value===previous))$('theme').value=previous;render();}
$('refreshThemes').onclick=async()=>{try{await refreshThemes();$('status').textContent=`Found ${themes.length} image themes. Drop image folders into Themes, then refresh.`;}catch(e){$('status').textContent=e.message;}};
$('import').onchange=async e=>{
    try{
        const json=JSON.parse(await e.target.files[0].text()),list=json.boards||[json];if(!Array.isArray(list)||list.length>100)throw Error('Import supports up to 100 boards.');const additions=[];
        for(const d of list){
            const w=d.width||d.size,h=d.height||d.size;
            if(!Number.isInteger(w)||!Number.isInteger(h)||w<2||h<2||w>16||h>16||!Array.isArray(d.cells)||d.cells.length!==w*h||d.cells.some(v=>!Number.isInteger(v)||v<0||v>12))throw Error('Invalid board shape or cells.');
            if(d.solution&&!Array.isArray(d.solution))throw Error('Invalid certificate.');d.certified=false;const cells=[...d.cells];
            for(const cut of d.solution||[]){const p=await api('preview',{cells,size:w,width:w,height:h,...cut});if(!p.isValid)throw Error('Invalid recorded cut.');p.flowers.forEach(k=>cells[k]=0);}
            d.certified=!!d.solution?.length&&!cells.some(Boolean);
            // Known boards use their authoritative cached annotations from disk.
            if(d.id){try{Object.assign(d,await api('boards/'+d.id));}catch{delete d.id;}}
            additions.push(newCard(d));
        }
        cards.push(...additions);render();$('status').textContent=`Imported ${additions.length} boards. Playback starts from the original state.`;
    }catch(e){$('status').textContent='Import failed: '+e.message;}e.target.value='';
};
(async()=>{
    try{
        config=await api('config');defaults={...config.tuning,candidates:24,timeBudgetMilliseconds:15000};
        $('method').innerHTML=config.methods.filter(m=>m!=='Prebuilt').map(m=>`<option value="${m}">${title(m)}</option>`).join('');
        $('profile').innerHTML=config.profiles.map(p=>`<option value="${p}" ${p==='FreeFlow'?'selected':''}>${title(p)}</option>`).join('');
        let saved;try{saved=JSON.parse(localStorage.getItem('bouquet.workbench.settings.v2'));}catch{}
        preferredProfile=saved?.profile||'FreeFlow';
        activeMethod=saved?.method||'PushInsert';$('method').value=activeMethod;methodTunings=saved?.methodTunings||{};choiceSettings=saved?.choiceSettings||{};manualSettings={seedBias:null,chainOrientationBias:null,chainGroupCountBias:null,...config.manualDefaults,...saved?.manualSettings};
        for(const k of ['seed','node','count','columns','profile'])if(saved?.[k]!=null)$(k).value=saved[k];
        for(const k of ['advanceSeed','advanceNode','showTypeNumbers','sameTypeCycle','fullBoardsOnly'])if(saved?.[k]!=null)$(k).checked=saved[k];
        renderTuning();await refreshThemes();if(saved?.theme&&[...$('theme').options].some(o=>o.value===saved.theme))$('theme').value=saved.theme;
        prebuilt=await api('prebuilt');const packs=[...new Set(prebuilt.map(b=>b.pack))];
        $('pack').innerHTML=packs.map(p=>`<option value="${p}">${escape(p.replace('pck_','').replace('.dat',''))} · ${prebuilt.filter(b=>b.pack===p).length}</option>`).join('');
        $('libraryInfo').textContent=`${prebuilt.length.toLocaleString()} boards · ${packs.length} packs · certified source solutions and cached geometry.`;
        const requestedBoards=(new URLSearchParams(location.search).get('boards')||'').split(',').filter(Boolean).slice(0,100);
        if(requestedBoards.length){
            const loaded=await Promise.allSettled(requestedBoards.map(id=>api('boards/'+encodeURIComponent(id))));
            cards.push(...loaded.filter(r=>r.status==='fulfilled').map(r=>newCard(r.value)));
            $('status').textContent=`Loaded ${cards.length} requested boards.`;
        }
        $('legend').innerHTML=colors.map((c,i)=>`<span class="dot" style="background:${c}">${i+1}</span>`).join('');render();
    }catch(e){$('status').textContent='Initialization failed: '+e.message;}
})();
