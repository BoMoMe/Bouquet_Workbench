import { cut } from './rules.js?v=25';

function alignedSpan(a,b,width) {
  const dx=b%width-a%width, dy=Math.floor(b/width)-Math.floor(a/width);
  if (a===b || (dx && dy && Math.abs(dx)!==Math.abs(dy))) return [];
  const step=Math.sign(dx)+width*Math.sign(dy);
  return Array.from({length:Math.max(Math.abs(dx),Math.abs(dy))+1},(_,i)=>a+i*step);
}

export function addLinkedBuds(board,count) {
  if (!count) return board;
  const original=board.cells;
  const emptyBuds=original.map(()=>0);
  let state={cells:original,buds:emptyBuds};
  const removedAt=original.map(()=>-1);
  for (const [step,move] of board.solution.entries()) {
    const after=cut(state,board.width,...move);
    if (!after) return null;
    state.cells.forEach((type,i)=>{if (type && !after.cells[i]) removedAt[i]=step;});
    state=after;
  }

  const options=[];
  for (const [cell,opening] of removedAt.entries()) {
    if (opening<0) continue;
    for (let target=opening+1;target<board.solution.length;target++) {
      const [a,b]=board.solution[target], type=original[a];
      if (type===original[cell]) continue;
      for (const move of [[a,b],[cell,b],[a,cell]]) {
        const span=alignedSpan(...move,board.width);
        if ([a,b,cell].every(i=>span.includes(i))) {
          options.push({cell,target,move,type});
          break;
        }
      }
    }
  }

  function check(chosen) {
    const buds=emptyBuds.slice();
    const solution=board.solution.slice();
    for (const option of chosen) {
      buds[option.cell]=option.type;
      solution[option.target]=option.move;
    }
    // The certified partners must be ordinary pieces visible from the start.
    if (chosen.some(({target})=>board.solution[target].some(i=>buds[i]))) return null;
    let state={cells:original,buds};
    for (const [step,move] of solution.entries()) {
      const after=cut(state,board.width,...move);
      if (!after) return null;
      const option=chosen.find(item=>item.target===step);
      if (option) {
        const involved=[option.cell,...board.solution[step]];
        if (involved.some(i=>state.cells[i]!==option.type || after.cells[i])) return null;
      }
      state=after;
    }
    return state.cells.some(Boolean) || state.buds.some(Boolean) ? null : {...board,buds,solution};
  }

  let remainingChecks=2500;
  for (const [index,first] of options.entries()) {
    if (!remainingChecks--) break;
    const single=check([first]);
    if (count===1 && single) return single;
    if (!single) continue;
    for (let i=index+1;i<options.length && remainingChecks>0;i++) {
      const second=options[i];
      if (second.cell===first.cell || second.target===first.target) continue;
      remainingChecks--;
      const pair=check([first,second]);
      if (pair) return pair;
    }
  }
  return null;
}
