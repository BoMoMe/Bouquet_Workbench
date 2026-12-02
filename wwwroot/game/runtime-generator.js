import { cut } from './rules.js?v=25';

function randomFor(seed) {
  let state = seed >>> 0;
  return () => {
    state = (Math.imul(state,1664525)+1013904223) >>> 0;
    return state / 4294967296;
  };
}
function shuffle(items,random) {
  for (let i=items.length-1;i>0;i--) {
    const j=Math.floor(random()*(i+1));
    [items[i],items[j]]=[items[j],items[i]];
  }
  return items;
}

function geometry(width) {
  const gapped=[];
  const adjacent=[];
  for (let a=0;a<width*width;a++) for (const [dx,dy] of [[1,0],[0,1],[1,1],[-1,1]]) {
    const line=[a];
    for (let distance=1;distance<=4;distance++) {
      const x=a%width+dx*distance, y=Math.floor(a/width)+dy*distance;
      if (x<0 || x>=width || y>=width) break;
      line.push(y*width+x);
      const end=line.at(-1);
      if (distance<=2) adjacent.push({cells:line.slice(),gaps:[]});
      if (distance>1) gapped.push({cells:[a,end],gaps:line.slice(1,-1)});
      if (distance>2) for (const middle of line.slice(1,-1)) {
        gapped.push({cells:[a,middle,end],gaps:line.slice(1,-1).filter(i=>i!==middle)});
      }
    }
  }
  return {gapped,adjacent};
}

// Build from the last cut backwards. A group can occupy a gap in the prior
// group, but its own line must be clear when that group is inserted.
export function generateBoard(config,seed,previous=[]) {
  const {width,role,types}=config;
  const random=randomFor(seed);
  const {gapped,adjacent}=geometry(width);
  const length=config.chainLength ?? {relief:2,steady:4,challenge:6}[role];
  const fillBoard=config.fillBoard ?? true;
  const center=Math.floor(width/2)*(width+1);
  const seeds=gapped.filter(group=>group.cells.length===3 && group.cells.includes(center));
  const filled=new Uint8Array(width*width);
  const groups=[];
  const covering=Array.from(filled,(_,i)=>adjacent.filter(group=>group.cells.includes(i)));
  let budget;
  const clear=group=>group.cells.every(i=>!filled[i]) && group.gaps.every(i=>!filled[i]);

  function place(group,visit) {
    groups.push(group);
    for (const i of group.cells) filled[i]=1;
    if (visit()) return true;
    for (const i of group.cells) filled[i]=0;
    groups.pop();
    return false;
  }
  function fill() {
    if (--budget<0) return false;
    let best;
    for (let i=0;i<filled.length;i++) {
      if (filled[i]) continue;
      const options=covering[i].filter(clear);
      if (!options.length) return false;
      if (!best || options.length<best.length) best=options;
    }
    return best ? shuffle(best,random).some(group=>place(group,fill)) : groups.length>=types;
  }
  function grow() {
    if (--budget<0) return false;
    const previousGroup=groups.at(-1);
    const last=groups.length===length-1;
    const options=(last?adjacent:gapped).filter(group=>clear(group) &&
      group.cells.some(i=>previousGroup.gaps.includes(i)));
    return shuffle(options,random).slice(0,18).some(group=>place(group,last?finish:grow));
  }

  const finish=()=>!fillBoard || fill();
  for (let attempt=0;attempt<24;attempt++) {
    budget=1200;
    const built=length===0 ? finish() : place(seeds[Math.floor(random()*seeds.length)],length===1 ? finish : grow);
    if (!built || !groups.length) continue;
    const cells=Array(filled.length).fill(0);
    const palette=shuffle(Array.from({length:types},(_,i)=>i+1),random);
    let lastType;
    for (const [index,group] of groups.entries()) {
      const adjacentCount=color=>group.cells.reduce((count,cell)=>count+cells.filter((value,other)=>
        value===color && Math.abs(cell%width-other%width)<=1 &&
        Math.abs(Math.floor(cell/width)-Math.floor(other/width))<=1).length,0);
      const type=palette[index] ?? shuffle(palette.filter(color=>color!==lastType),random)
        .sort((a,b)=>adjacentCount(a)-adjacentCount(b))[0];
      for (const cell of group.cells) cells[cell]=type;
      lastType=type;
    }
    const solution=groups.slice().reverse().map(group=>[group.cells[0],group.cells.at(-1)]);
    const fingerprint=cells.join('');
    let proof={cells,buds:cells.map(()=>0)};
    for (const move of solution) { proof=cut(proof,width,...move); if (!proof) break; }
    if (proof && !proof.cells.some(Boolean) && !previous.includes(fingerprint)) {
      return {...config,id:'runtime-'+seed+'-'+config.family,cells,solution,fingerprint};
    }
    filled.fill(0);
    groups.length=0;
  }
  return null;
}
