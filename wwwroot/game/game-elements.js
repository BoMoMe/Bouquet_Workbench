import { cut, legalPath } from './rules.js?v=57';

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
  const chosen=[];
  const cells=new Set();
  const targets=new Set();
  function search(start) {
    if (board.solution.length-1-targets.size<count-chosen.length) return null;
    for (let i=start;i<options.length && remainingChecks>0;i++) {
      const option=options[i];
      if (cells.has(option.cell) || targets.has(option.target)) continue;
      remainingChecks--;
      chosen.push(option);
      const candidate=check(chosen);
      if (candidate) {
        if (chosen.length===count) return candidate;
        cells.add(option.cell);
        targets.add(option.target);
        const result=search(i+1);
        if (result) return result;
        cells.delete(option.cell);
        targets.delete(option.target);
      }
      chosen.pop();
    }
    return null;
  }
  return search(0);
}


export function addLabElements(board, rainbowCount, pivotCount, seed, emptyPivotsOnly = false) {
  if (!rainbowCount && !pivotCount) return board;
  const { cells, width, solution } = board;
  const buds = board.buds || cells.map(() => 0);
  const rainbows = cells.map(() => false);
  const pivots = [];
  const order = cells.map((_, index) => (index + seed) % cells.length);

  function replay() {
    const states = [{ cells, buds, rainbows, pivots }];
    for (const [start, end] of solution) {
      const next = cut(states.at(-1), width, start, end);
      if (!next) return null;
      states.push(next);
    }
    const last = states.at(-1);
    return last.cells.some(Boolean) || last.buds.some(Boolean) ? null : states;
  }

  let added = 0;
  for (const index of order) {
    if (added === rainbowCount) break;
    if (!cells[index]) continue;
    rainbows[index] = true;
    if (replay()) added++;
    else rainbows[index] = false;
  }
  if (added !== rainbowCount) return null;
  if (pivotCount) {
    const states = replay();
    const pivotCells = emptyPivotsOnly ? order.filter(index => !cells[index]) : order;
    const useful = pivotCells.filter(index => states.some(state => {
      const withPivot = { ...state, pivots: [index] };
      return state.cells.some((type, start) => type && state.cells.some((other, end) =>
        other && end > start && legalPath(withPivot, width, start, end)?.points.length === 3));
    }));
    for (const index of [...useful, ...pivotCells.filter(index => !useful.includes(index))]) {
      if (pivots.length === pivotCount) break;
      pivots.push(index);
      pivots.sort((a, b) => a - b);
      if (!replay()) pivots.splice(pivots.indexOf(index), 1);
    }
  }
  if (pivots.length !== pivotCount || !replay()) return null;
  return { ...board, rainbows, pivots };
}
