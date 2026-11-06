'use strict';
const $=id=>document.getElementById(id),KEY='bouquet.progression-trial.v1',palette=['','#f2949f','#e8c365','#8eb8eb','#ad8bd2','#90c6a0','#e992c0','#80c8c6','#b5bb70'];
let size=5,pool=[],refs={},themes=[],session,trial,selected=null,pointerStart=null,busy=false,revision=0,lastTick=performance.now(),clockActive=false;
const uid=()=>crypto.randomUUID();
function persist(){try{localStorage.setItem(KEY,JSON.stringify(session));$('saved').textContent='Playtest data saved in this browser.';return true;}catch{$('saved').textContent='Storage full/unavailable. Export your data before leaving.';return false;}}
function ticking(){return trial&&!trial.finishedAt&&!trial.paused&&!document.hidden&&document.hasFocus();}
function tick(){const now=performance.now();if(clockActive&&trial)trial.activeMilliseconds+=Math.max(0,now-lastTick);lastTick=now;clockActive=ticking();}
function log(type,details={}){tick();const elapsed=Math.round(trial.activeMilliseconds),previous=trial.events.at(-1),lastCut=trial.events.findLast(e=>e.type==='cut');trial.events.push({type,activeMilliseconds:elapsed,sincePreviousActionMilliseconds:elapsed-(previous?.activeMilliseconds||0),...(type==='cut'?{sincePreviousCutMilliseconds:elapsed-(lastCut?.activeMilliseconds||0),cutNumber:trial.events.filter(e=>e.type==='cut').length+1}:{}),at:new Date().toISOString(),...details});timeline();}
function timeline(){if(!trial)return;$('timeline').replaceChildren(...trial.events.map(e=>{const row=document.createElement('tr');for(const value of [(e.activeMilliseconds/1000).toFixed(1)+' s',e.type,e.type==='cut'&&Number.isFinite(e.sincePreviousCutMilliseconds)?(e.sincePreviousCutMilliseconds/1000).toFixed(1)+' s':'—',e.start!==undefined?`${e.start+1} → ${e.end+1}`:e.score!==undefined?String(e.score):'']){const cell=document.createElement('td');cell.textContent=value;row.append(cell);}return row;}));}
function waiting(){$('pauseNotice').hidden=true;selected=null;busy=false;$('board').replaceChildren();$('title').textContent='Ready when you are';$('progress').textContent='';$('status').textContent='Click Next puzzle to start the next board and its timer.';for(const id of ['undo','redo','reset','skip','hint','superUndo','pause'])$(id).disabled=true;$('nextPuzzle').hidden=false;if(trial)timeline();}

function state(){return trial.history[trial.cursor].cells;}
function path(){return trial.history.slice(1,trial.cursor+1).map(s=>s.move);}
function render(){if(!trial)return;const cells=state(),locked=busy||!!trial.finishedAt||!!trial.paused;$('board').style.display=trial.paused?'none':'grid';$('pauseNotice').hidden=!trial.paused;$('pause').textContent=trial.paused?'Resume':'Pause';$('pause').disabled=busy||!!trial.finishedAt;$('hint').disabled=locked;$('superUndo').disabled=locked||!trial.cursor;$('board').style.gridTemplateColumns=`repeat(${size},1fr)`;$('board').replaceChildren(...cells.map((type,i)=>{const tile=document.createElement('button');tile.dataset.cell=i;tile.className=(!type?'empty ':'')+(selected===i?'selected':'');tile.disabled=locked;tile.setAttribute('aria-label',`Row ${Math.floor(i/size)+1}, column ${i%size+1}, ${type?'type '+type:'empty'}`);const theme=themes.find(t=>t.name===$('theme').value);if(type&&theme){const img=document.createElement('img');img.src=theme.images[(type-1)%theme.images.length];img.alt='';img.draggable=false;tile.append(img);}else if(type){const span=document.createElement('span');span.className='flower';span.style.background=palette[type];span.textContent=type;tile.append(span);}return tile;}));$('progress').textContent=`${cells.filter(Boolean).length} left · ${trial.cursor} cuts`;$('undo').disabled=locked||!trial.cursor;$('redo').disabled=locked||trial.cursor===trial.history.length-1;$('reset').disabled=locked;$('skip').disabled=locked;$('title').textContent=`Puzzle ${session.trials.length} · seed ${trial.seed}`;$('sessionCount').textContent=`${session.trials.filter(t=>t.rating).length} rated · ${pool.length} distinct layouts`;drawCutGuides();
}
function drawCutGuides(){
 const grid=$('board');grid.querySelector('.cut-guides')?.remove();
 if(selected===null||trial?.paused||trial?.finishedAt)return;
 const cells=state(),type=cells[selected];if(!type)return;
 const start=grid.querySelector(`[data-cell="${selected}"]`);if(!start)return;
 const bounds=grid.getBoundingClientRect(),origin=start.getBoundingClientRect();
 const svg=document.createElementNS('http://www.w3.org/2000/svg','svg');svg.classList.add('cut-guides');svg.setAttribute('viewBox',`0 0 ${bounds.width} ${bounds.height}`);svg.setAttribute('aria-hidden','true');
 for(let end=0;end<cells.length;end++){
  if(end===selected||cells[end]!==type)continue;
  const dx=end%size-selected%size,dy=Math.floor(end/size)-Math.floor(selected/size);
  if(dx&&dy&&Math.abs(dx)!==Math.abs(dy))continue;
  const step=Math.sign(dx)+size*Math.sign(dy),length=Math.max(Math.abs(dx),Math.abs(dy));
  let blocked=false;for(let k=1;k<length;k++){const v=cells[selected+k*step];if(v&&v!==type){blocked=true;break;}}
  const target=grid.querySelector(`[data-cell="${end}"]`).getBoundingClientRect();
  const line=document.createElementNS(svg.namespaceURI,'line');
  for(const [key,value] of Object.entries({x1:origin.left+origin.width/2-bounds.left,y1:origin.top+origin.height/2-bounds.top,x2:target.left+target.width/2-bounds.left,y2:target.top+target.height/2-bounds.top}))line.setAttribute(key,value);
  line.setAttribute('class',blocked?'blocked':'cuttable');svg.append(line);
 }
 grid.append(svg);
}
window.addEventListener('resize',drawCutGuides);

function next(){revision++;selected=null;busy=false;const seen=new Set(session.trials.map(t=>t.layoutKey)),available=pool.filter(b=>!seen.has(b.layoutKey));if(!available.length){$('nextPuzzle').hidden=true;$('title').textContent='All layouts tested';$('status').textContent='Export your results to review this completed session.';$('board').replaceChildren();trial=null;return;}const coverage=new Map();
 // A layout may represent several requested settings. Credit every membership,
 // including old trials, so duplicates cannot artificially inflate exposure.
 for(const played of session.trials)for(const m of played.memberships||[])coverage.set(m.sample,(coverage.get(m.sample)||0)+1);
 const bySample=new Map();for(const candidate of available)for(const m of candidate.memberships){if(!bySample.has(m.sample))bySample.set(m.sample,[]);bySample.get(m.sample).push(candidate);}
 const lowest=Math.min(...[...bySample.keys()].map(name=>coverage.get(name)||0));
 const due=[...bySample.keys()].filter(name=>(coverage.get(name)||0)===lowest);
 const pick=list=>{const random=new Uint32Array(1);crypto.getRandomValues(random);return list[Math.floor(random[0]/4294967296*list.length)];};
 const selectedSample=pick(due),b=pick(bySample.get(selectedSample));size=b.size||Math.sqrt(b.cells.length);trial={size,id:uid(),selectionSample:selectedSample,selectionPolicy:'least-exposed-available-combination-v1',boardId:b.id,layoutKey:b.layoutKey,seed:b.seed,memberships:b.memberships,cells:b.cells,startedAt:new Date().toISOString(),activeMilliseconds:0,events:[],history:[{cells:[...b.cells]}],cursor:0};session.trials.push(trial);lastTick=performance.now();clockActive=ticking();log('start');persist();$('status').textContent='Find a way to clear the board.';render();}
function complete(){tick();trial.finishedAt=new Date().toISOString();trial.finalCuts=path();trial.deviation=PlaytestMetrics.compare(trial.cells,refs[trial.boardId],trial.finalCuts,size);log('clear');persist();showRating();}
function showRating(){$('score').value=trial.rating||5;$('ratingValue').value=$('score').value;$('completedStats').textContent=`Cleared in ${(trial.activeMilliseconds/1000).toFixed(1)} active seconds. Rate the difficulty you felt.`;if(!$('rating').open)$('rating').showModal();}
async function cut(a,b){if(busy||trial.paused||trial.finishedAt||a===b||!state()[a])return;tick();const version=revision,cells=[...state()];busy=true;render();try{const r=await fetch('/api/preview',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({cells,size,start:a,end:b})});if(!r.ok)throw Error('Cut check unavailable; please retry.');const result=await r.json();if(version!==revision)return;log(result.isValid?'cut':'wrongMove',{start:a,end:b,status:result.status,removed:result.flowers||[]});if(result.isValid){const after=[...cells];for(const i of result.flowers)after[i]=0;trial.history=trial.history.slice(0,trial.cursor+1);trial.history.push({cells:after,move:{start:a,end:b}});trial.cursor++;$('status').textContent=`Collected ${result.flowers.length} flowers.`;if(!after.some(Boolean))complete();}else $('status').textContent=result.status==='Blocked'?'Another flower blocks that line.':'Choose matching flowers in a straight line.';selected=null;persist();}catch(e){if(version===revision){log('requestError',{message:e.message});$('status').textContent=e.message;persist();}}finally{if(version===revision){busy=false;render();}}}
function select(i){if(busy||trial.paused||trial.finishedAt||!state()[i])return;if(selected===null){selected=i;render();}else if(selected===i){selected=null;render();}else cut(selected,i);}
$('board').addEventListener('pointerdown',e=>{const t=e.target.closest('[data-cell]');pointerStart=t?Number(t.dataset.cell):null;});
$('board').addEventListener('pointercancel',()=>pointerStart=null);
$('board').addEventListener('pointerup',e=>{const t=document.elementFromPoint(e.clientX,e.clientY)?.closest('#board [data-cell]'),a=pointerStart;pointerStart=null;if(!t)return;const b=Number(t.dataset.cell);if(a!==null&&a!==b)cut(a,b);else select(b);});
$('board').addEventListener('keydown',e=>{if(e.key==='Enter'||e.key===' '){const t=e.target.closest('[data-cell]');if(t){e.preventDefault();select(Number(t.dataset.cell));}}});
for(const [id,delta] of [['undo',-1],['redo',1]])$(id).addEventListener('click',()=>{if(busy||trial.paused||trial.finishedAt)return;log(id);trial.cursor+=delta;selected=null;persist();render();});
$('reset').addEventListener('click',()=>{if(busy||trial.paused||trial.finishedAt)return;log('reset');trial.history=[{cells:[...trial.cells]}];trial.cursor=0;selected=null;persist();render();});
$('skip').addEventListener('click',()=>{log('skip');trial.finishedAt=new Date().toISOString();trial.skipped=true;persist();waiting();patterns();});

function replayProof(cells,solution){let current=[...cells],remaining=[];for(const m of solution){const a=m.start,b=m.end,dx=b%size-a%size,dy=Math.floor(b/size)-Math.floor(a/size),step=Math.sign(dx)+size*Math.sign(dy),span=Array.from({length:Math.max(Math.abs(dx),Math.abs(dy))+1},(_,i)=>a+i*step);if(span.every(i=>!current[i]))continue;const type=current[a];if(!type||current[b]!==type||span.some(i=>current[i]&&current[i]!==type))return null;const removed=span.filter(i=>current[i]===type);if(removed.length<2)return null;for(const i of removed)current[i]=0;remaining.push(m);}return current.some(Boolean)?null:remaining;}
async function proof(cells){const fromReference=replayProof(cells,refs[trial.boardId]);if(fromReference){proof.lastStatus='Found';return fromReference;}const r=await fetch('/api/solve',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({cells,size})});if(!r.ok)throw Error('Solver unavailable.');const result=(await r.json()).result;proof.lastStatus=result.status;return result.status==='Found'?replayProof(cells,result.solution):null;}
$('pause').addEventListener('click',()=>{if(busy||trial.finishedAt)return;tick();trial.paused=!trial.paused;clockActive=ticking();log(trial.paused?'pause':'resume');selected=null;persist();render();$('status').textContent=trial.paused?'Paused — board hidden and timer stopped.':'Resumed.';});
async function assist(kind){if(busy||trial.paused||trial.finishedAt)return;const version=revision;busy=true;selected=null;log(kind+'Requested');render();$('status').textContent='Looking for a verified clearing path…';try{if(kind==='hint'){const solution=await proof(state());if(version!==revision)return;if(solution?.length){const m=solution[0];log('hint',{start:m.start,end:m.end});$('status').textContent='Highlighted flowers begin a verified clearing solution.';render();for(const i of [m.start,m.end])$('board').querySelector(`[data-cell="${i}"]`)?.classList.add('selected');}else{log('hintUnavailable');$('status').textContent='Could not prove a clearing path. Try Super Undo.';}}else{const currentSolution=await proof(state());if(version!==revision)return;if(currentSolution){log('superUndoNotNeeded');$('status').textContent='This board can still be cleared. No moves undone.';persist();return;}if(proof.lastStatus!=='Unsolvable'){log('superUndoUnknown');$('status').textContent='Could not determine whether this board is stuck. No moves undone.';persist();return;}let target=trial.cursor-1,solution=null;for(;target>=0;target--){solution=await proof(trial.history[target].cells);if(version!==revision)return;if(solution)break;}if(target>=0){const undone=trial.cursor-target;trial.cursor=target;trial.history=trial.history.slice(0,target+1);log('superUndo',{undoneCuts:undone,targetCut:target});$('status').textContent=`Rewound ${undone} cut(s) to a verified solvable state.`;}else{$('status').textContent='No verified rewind found.';log('superUndoUnavailable');}}persist();}catch(e){if(version===revision){log('assistError',{message:e.message});$('status').textContent=e.message;persist();}}finally{if(version===revision){busy=false;if(kind==='hint'){const highlighted=[...$('board').querySelectorAll('.selected')].map(t=>t.dataset.cell);render();for(const i of highlighted)$('board').querySelector(`[data-cell="${i}"]`)?.classList.add('selected');}else render();}}}
$('hint').addEventListener('click',()=>assist('hint'));$('superUndo').addEventListener('click',()=>assist('superUndo'));

$('theme').addEventListener('change',render);
$('rating').addEventListener('cancel',e=>e.preventDefault());$('score').addEventListener('input',()=>$('ratingValue').value=$('score').value);
$('nextPuzzle').addEventListener('click',async()=>{if(adActive)return;if(!session.preparedStageBoard&&!await prepareStage())return;session.preparedStageBoard=false;$('nextPuzzle').hidden=true;next();});
$('submitRating').addEventListener('click',()=>{trial.rating=Number($('score').value);trial.ratedAt=new Date().toISOString();log('rate',{score:trial.rating});if(!persist())return;$('rating').close();patterns();waiting();maybeInterstitial();});
$('export').addEventListener('click',()=>{tick();persist();const blob=new Blob([JSON.stringify(session,null,2)],{type:'application/json'}),url=URL.createObjectURL(blob),a=document.createElement('a');a.href=url;a.download=`bouquet-playtest-${session.id}.json`;a.click();setTimeout(()=>URL.revokeObjectURL(url),1000);});
function patterns(){
 const rated=session.trials.filter(t=>t.rating),extremes=rated.filter(t=>t.rating===1||t.rating===10);
 $('analysisNote').textContent=`${rated.length} rated boards · ${extremes.length} extreme ratings (1 or 10). Ratings 2–9 are retained in raw records but excluded here. No averages are calculated. Counts reflect your tested boards, not a balanced experiment.`;
 if(!extremes.length){$('analysis').textContent='No extreme ratings yet. Keep playing; timing and move data are still recorded for every board.';return;}
 const rows=[];
 for(const field of ['diagonalBias','flowerTypes','effectiveMinimumGroups']){
  const groups=new Map();
  for(const t of extremes){const values=[...new Set(t.memberships.map(m=>m[field]))];if(values.length!==1)continue;const value=values[0];if(!groups.has(value))groups.set(value,[]);groups.get(value).push(t);}
  for(const [value,ts] of groups)rows.push(`<tr><td>${field}</td><td>${value}</td><td>${ts.filter(t=>t.rating===1).length}</td><td>${ts.filter(t=>t.rating===10).length}</td></tr>`);
 }
 const details=extremes.map(t=>`<tr><td>${session.trials.indexOf(t)+1}</td><td>${t.rating}</td><td>${(t.activeMilliseconds/1000).toFixed(1)}</td><td>${t.events.filter(e=>e.type==='undo').length}</td><td>${t.events.filter(e=>e.type==='wrongMove').length}</td><td>${t.deviation.differentRemovalGroups}</td></tr>`).join('');
 $('analysis').innerHTML='<h3>Extreme rating counts</h3><table><tr><th>Parameter</th><th>Value</th><th>1 · Very easy</th><th>10 · Very hard</th></tr>'+rows.join('')+'</table><p class="note">Layouts with conflicting parameter memberships are excluded from that parameter’s counts. Counts alone do not establish difficulty patterns.</p><h3>Individual extreme trials</h3><table><tr><th>Puzzle</th><th>Rating</th><th>Active seconds</th><th>Undos</th><th>Wrong moves</th><th>Different groups</th></tr>'+details+'</table>';
}

for(const event of ['visibilitychange','pagehide'])document.addEventListener(event,()=>{tick();persist();});window.addEventListener('blur',()=>{tick();persist();});window.addEventListener('focus',()=>{lastTick=performance.now();clockActive=ticking();});window.addEventListener('pagehide',()=>{tick();persist();});setInterval(()=>{tick();if(trial&&!trial.finishedAt)persist();},1000);
Promise.all([fetch('samples.json').then(r=>r.json()),fetch('references.json').then(r=>r.json()),fetch('/api/themes').then(r=>r.json()).catch(()=>[])]).then(([data,references,available])=>{size=data.size||5;refs=references;themes=available.map(t=>t.name==='flowerHeads'?{...t,images:t.images.filter(src=>!src.endsWith('/flower_04.png'))}:t);for(const t of themes)$('theme').add(new Option(t.name,t.name));if(themes.length)$('theme').value=themes[0].name;const layouts=new Map();for(const s of data.samples)for(const b of s.boards){const layoutKey=b.cells.join(','),membership={sample:s.name,diagonalBias:s.diagonalBias,flowerTypes:s.flowerTypes,minimumGroups:s.minimumGroups,effectiveMinimumGroups:s.effectiveMinimumGroups};if(!layouts.has(layoutKey))layouts.set(layoutKey,{...b,layoutKey,memberships:[]});layouts.get(layoutKey).memberships.push(membership);}pool=[...layouts.values()];try{session=JSON.parse(localStorage.getItem(KEY));}catch{}if(!session||session.version!==2)session={version:2,boardSize:size,id:uid(),createdAt:new Date().toISOString(),selection:'Coverage-first parameter combinations; random among least-exposed combinations and their unseen layouts; all duplicate memberships credited; parameter labels hidden',trials:[]};session.boardSize="mixed";Object.assign(refs,session.generatedReferences||{});session.preparedStageBoard=false;session.nextSeed=Math.max(session.nextSeed||30000,30000,...session.trials.map(t=>(t.seed||20000)+1));$('nextSeed').textContent=session.nextSeed;if(session.generationSettings){$('chainStage').value=session.generationSettings.chainStage??({Seed:1,UniqueChain:2}[session.generationSettings.stop]??3);for(const id of ['islandsEnabled','finalCellsEnabled','pocketsEnabled','fullFillOnly'])$(id).checked=session.generationSettings[id]??false;updateStageLabel();$('typeCount').value=session.generationSettings.types;}trial=session.trials.find(t=>!t.skipped&&!t.rating);if(trial){size=trial.size||Math.sqrt(trial.cells.length);lastTick=performance.now();clockActive=ticking();render();timeline();if(trial.finishedAt)showRating();}else{trial=session.trials.at(-1)||null;waiting();}patterns();resumeInterstitial();}).catch(e=>$('title').textContent=`Could not load playtest: ${e.message}`);

async function prepareStage(){
 if(busy)return false;
 const decision=ProgressionPolicy.choose(session.trials);session.nextDecision=decision;
 $('chainStage').value=decision.chainStage;$('typeCount').value=decision.types;
 for(const id of ['islandsEnabled','finalCellsEnabled','pocketsEnabled','fullFillOnly'])$(id).checked=true;
 updateStageLabel();
 const button=$('generateStage'),chainStage=Number($('chainStage').value),stop='Chain-'+chainStage,types=Number($('typeCount').value);if(!Number.isInteger(types)||types<2||types>12){$('stageStatus').textContent='Choose a whole number of types from 2 to 12.';return;}button.disabled=true;$('nextPuzzle').disabled=true;for(const id of ['chainStage','typeCount','islandsEnabled','finalCellsEnabled','pocketsEnabled','fullFillOnly'])$(id).disabled=true;
 tick();const wasPaused=trial?.paused;if(trial&&!trial.finishedAt){trial.paused=true;clockActive=false;render();}
 busy=true;render();$('stageStatus').textContent='Preparing selected stage…';
 try{
  const fullOnly=$('fullFillOnly').checked,attempts=[];let b=null;
  for(let attempt=0;attempt<(fullOnly?50:1);attempt++){
   const seed=session.nextSeed;session.nextSeed=seed+1;$('nextSeed').textContent=session.nextSeed;session.generationSettings={chainStage,types,islandsEnabled:$('islandsEnabled').checked,finalCellsEnabled:$('finalCellsEnabled').checked,pocketsEnabled:$('pocketsEnabled').checked,fullFillOnly:$('fullFillOnly').checked};persist();
  const request={method:'Manual',seed,node:1,sameTypeCycle:true,manual:{seedBias:.75,chainOrientationBias:.75,chainGroupCountBias:.5,minimumGroups:4,minimumTypes:types,maximumTypes:types,noFillers:false,stopAfter:'All',chainStage,islandsEnabled:session.generationSettings.islandsEnabled,finalCellsEnabled:session.generationSettings.finalCellsEnabled,pocketsEnabled:session.generationSettings.pocketsEnabled},tuning:{boardSize:decision.size,constructionNodes:200000,timeBudgetMilliseconds:60000}};
  const response=await fetch('/api/generate',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(request)});
  const candidate=await response.json();if(!response.ok)throw Error(candidate.error||'Generation request failed.');
  const filled=candidate.cells?.filter(Boolean).length||0;
  attempts.push({seed,status:candidate.status,filled,total:decision.size**2,boardId:candidate.id||null});
  (session.generationAttempts??=[]).push({...attempts.at(-1),at:new Date().toISOString(),settings:{...session.generationSettings}});persist();
  if(candidate.cells&&(!fullOnly||filled===candidate.cells.length)){b=candidate;break;}
  if(!fullOnly)throw Error(candidate.diagnostic||'Could not generate stage.');
  $('stageStatus').textContent=`Skipped seed ${seed} (${filled}/${decision.size**2}). Trying next seed… ${attempt+1}/50`;

  }
  if(!b)throw Error('No fully filled board found in 50 seeds. Change settings or disable 100% fill only.');
  if(trial&&!trial.finishedAt){log('stageChange',{nextStage:stop});trial.finishedAt=new Date().toISOString();trial.skipped=true;}
  refs[b.id]=b.solution;(session.generatedReferences??={})[b.id]=b.solution;
  pool=[{id:b.id,size:b.size,seed:b.seed,cells:b.cells,layoutKey:b.cells.join(',')+':stage-trial:'+session.trials.length,memberships:[{progression:{...session.nextDecision},sample:'stage-'+stop,boardSize:b.size,diagonalBias:.75,flowerTypes:b.finalTypeCount,minimumGroups:4,effectiveMinimumGroups:Math.max(4,types),requestedTypes:types,fullFillOnly:fullOnly,generationAttempts:attempts,chainStage,islandsEnabled:session.generationSettings.islandsEnabled,finalCellsEnabled:session.generationSettings.finalCellsEnabled,pocketsEnabled:session.generationSettings.pocketsEnabled}]}];
  session.preparedStageBoard=true;persist();waiting();$('stageStatus').textContent=`Board ready · seed ${b.seed} · ${stop} · ${b.finalTypeCount} displayed types (requested ${types}): ${b.cells.filter(Boolean).length} flowers / ${b.cells.length} cells (${b.cells.length-b.cells.filter(Boolean).length} empty) · ${b.solution.length} recorded cuts. Click Next puzzle to play.`;return true;
 }catch(error){$('stageStatus').textContent='Generation failed: '+error.message+' The previous board is still displayed; selected settings were not applied.';if(trial&&!trial.finishedAt){trial.paused=wasPaused;clockActive=ticking();}}
 finally{busy=false;button.disabled=false;$('nextPuzzle').disabled=false;for(const id of ['chainStage','typeCount','islandsEnabled','finalCellsEnabled','pocketsEnabled','fullFillOnly'])$(id).disabled=false;if(trial&&!trial.finishedAt)render();}
}
$('generateStage').addEventListener('click',prepareStage);

function updateStageLabel(){$('chainStageLabel').value=['Off · fillers only','1 · Seed','2A · Unique types','2B · Repeated types'][Number($('chainStage').value)];}
$('chainStage').addEventListener('input',updateStageLabel);
function resetRecords(all){
 if(busy||!session)return;tick();const backup=JSON.stringify(session),oldTrial=trial;
 const removed=all?[...session.trials]:trial?session.trials.filter(t=>t.id===trial.id):[];
 if(!removed.length){$('status').textContent='No records to reset.';return;}
 (session.recordArchives??=[]).push({at:new Date().toISOString(),scope:all?'all':'current-board',trials:removed});
 session.trials=all?[]:session.trials.filter(t=>!removed.some(r=>r.id===t.id));
 if(!persist()){session=JSON.parse(backup);trial=session.trials.find(t=>t.id===oldTrial?.id)||null;$('status').textContent='Reset cancelled: could not save the archive. Export your data first.';return;}
 revision++;selected=null;clockActive=false;
 if(!all&&oldTrial){pool=[{id:oldTrial.boardId,seed:oldTrial.seed,cells:oldTrial.cells,layoutKey:oldTrial.layoutKey,memberships:oldTrial.memberships}];session.preparedStageBoard=true;}
 else session.preparedStageBoard=false;
 trial=null;persist();$('timeline').replaceChildren();$('analysis').replaceChildren();$('analysisNote').textContent='Records reset. Old trials remain in the session export archive.';
 if($('rating').open)$('rating').close();waiting();patterns();$('sessionCount').textContent=`${session.trials.filter(t=>t.rating).length} rated`;
}
$('resetCurrentRecords').addEventListener('click',()=>resetRecords(false));$('resetAllRecords').addEventListener('click',()=>resetRecords(true));

const AD_KEY='bouquet.global-interstitial.v1',AD_COOLDOWN=180000;
let adActive=false,adInterval=null,activeAd=null;
function readAdState(){try{return JSON.parse(localStorage.getItem(AD_KEY))||{};}catch{return {};}}
function saveAdState(state){try{localStorage.setItem(AD_KEY,JSON.stringify(state));}catch{}}
function adEvent(type,details){const event={type,at:new Date().toISOString(),...details};(session.adEvents??=[]).push(event);if(trial)log(type,details);persist();}
function showInterstitial(ad,resumed=false){
 activeAd=ad;adActive=true;$('nextPuzzle').disabled=true;
 if(!$('interstitial').open)$('interstitial').showModal();
 adEvent(resumed?'interstitialResumed':'interstitialShown',{id:ad.id,durationMilliseconds:ad.durationMilliseconds,cooldownMilliseconds:AD_COOLDOWN,startedAt:ad.startedAt});
 function update(){const remaining=Math.max(0,ad.endsAt-Date.now());$('adCountdown').textContent=`Continues in ${Math.ceil(remaining/1000)} seconds`;
  if(!remaining){clearInterval(adInterval);adInterval=null;adActive=false;$('interstitial').close();$('nextPuzzle').disabled=false;const state=readAdState();if(state.active?.id===ad.id){delete state.active;saveAdState(state);}adEvent('interstitialCompleted',{id:ad.id,durationMilliseconds:ad.durationMilliseconds,observedWallMilliseconds:Date.now()-ad.startedAt});activeAd=null;}
 }
 if(adInterval)clearInterval(adInterval);adInterval=setInterval(update,200);update();
}
function maybeInterstitial(){
 const now=Date.now(),state=readAdState();
 if(state.active&&state.active.endsAt>now){showInterstitial(state.active,true);return;}
 if(state.lastShownAt&&now-state.lastShownAt<AD_COOLDOWN){adEvent('interstitialCooldownSkipped',{remainingCooldownMilliseconds:AD_COOLDOWN-(now-state.lastShownAt)});return;}
 const draw=new Uint32Array(1);crypto.getRandomValues(draw);const durationMilliseconds=(10+Math.floor(draw[0]/4294967296*11))*1000;
 const ad={id:uid(),startedAt:now,endsAt:now+durationMilliseconds,durationMilliseconds};
 saveAdState({lastShownAt:now,active:ad});showInterstitial(ad);
}
function resumeInterstitial(){const state=readAdState();if(state.active&&state.active.endsAt>Date.now())showInterstitial(state.active,true);else if(state.active){delete state.active;saveAdState(state);}}
$('interstitial').addEventListener('cancel',event=>event.preventDefault());
