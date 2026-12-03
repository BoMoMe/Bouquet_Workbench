import { cut, legalPath } from './rules.js?v=84';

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
  let state={...board,cells:original,buds:emptyBuds};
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
    let state={...board,cells:original,buds};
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


export function addLabElements(board, rainbowCount, pivotCount, seed, emptyPivotsOnly = false, pivotMode = 'full') {
  if (!rainbowCount && !pivotCount) return board;
  const { cells, width, solution } = board;
  const buds = board.buds || cells.map(() => 0);
  const rainbows = cells.map(() => false);
  const pivots = [...(board.pivots || [])];
  const targetPivots = pivots.length + pivotCount;
  if (!pivotCount) pivotMode = board.pivotMode || pivotMode;
  const order = cells.map((_, index) => (index + seed) % cells.length);

  function replay() {
    const states = [{ ...board, cells, buds, rainbows, pivots, pivotMode }];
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
    const pivotCells = order.filter(index => !pivots.includes(index) && (!emptyPivotsOnly || !cells[index]));
    const useful = pivotCells.filter(index => states.some(state => {
      const withPivot = { ...state, pivots: [index] };
      return state.cells.some((type, start) => type && state.cells.some((other, end) =>
        other && end > start && legalPath(withPivot, width, start, end)?.points.length === 3));
    }));
    for (const index of [...useful, ...pivotCells.filter(index => !useful.includes(index))]) {
      if (pivots.length === targetPivots) break;
      pivots.push(index);
      pivots.sort((a, b) => a - b);
      if (!replay()) pivots.splice(pivots.indexOf(index), 1);
    }
  }
  if (pivots.length !== targetPivots || !replay()) return null;
  return { ...board, rainbows, pivots, pivotMode: targetPivots && pivotMode !== 'full' ? pivotMode : undefined };
}


export function addGlassTiles(board, maximum, seed) {
  return addCrossingTiles(board, maximum, seed, 'glass');
}

export function addTrellises(board, maximum, seed) {
  return addCrossingTiles(board, maximum, seed, 'trellis');
}

function addCrossingTiles(board, maximum, seed, kind) {
  if (!maximum) return board;
  const { width } = board;
  const order = board.cells.map((_, index) => (index + seed) % board.cells.length)
    .filter(index => {
      const row = Math.floor(index / width);
      const column = index % width;
      return row > 0 && row < width - 1 && column > 0 && column < width - 1;
    });
  let current = {
    ...board, buds: board.buds || board.cells.map(() => 0), [kind]: board.cells.map(() => 0),
  };

  function replay(layout) {
    const steps = [];
    let state = layout;
    for (const move of layout.solution) {
      const path = legalPath(state, width, ...move);
      if (!path) return null;
      steps.push({ state, path });
      state = cut(state, width, ...move, path);
    }
    if (state.cells.some(Boolean) || state.buds.some(Boolean)) return null;
    return { steps, end: state };
  }

  function hasCompetingCut({ state, path }, cell) {
    const onRoute = new Set(path.cells.filter(index => state.cells[index]));
    for (let start = 0; start < state.cells.length; start++) {
      if (!state.cells[start]) continue;
      for (let end = start + 1; end < state.cells.length; end++) {
        if (!state.cells[end] || (onRoute.has(start) && onRoute.has(end))) continue;
        if (legalPath(state, width, start, end)?.cells.includes(cell)) return true;
      }
    }
    return false;
  }

  let route = replay(current);
  if (!route) return null;
  for (let added = 0; added < maximum; added++) {
    let best = null;
    let bestScore = -1;
    for (const cell of order) {
      if (current.glass?.[cell] || current.trellis?.[cell] || current.buds[cell] || current.rainbows?.[cell]) continue;
      const candidate = { ...current, cells: [...current.cells], [kind]: [...current[kind]], solution: [...current.solution] };
      if (candidate.cells[cell]) {
        const step = route.steps.findIndex(({ state, path }) => state.cells[cell] && path.cells.includes(cell));
        if (step === -1) continue;
        const { state, path } = route.steps[step];
        const survivors = path.cells.filter(index => index !== cell && state.cells[index]);
        if (survivors.length < 2) continue;
        candidate.cells[cell] = 0;
        candidate.solution[step] = [survivors[0], survivors.at(-1)];
      }
      for (const orientation of kind === 'trellis' ? [1, 2] : [1]) {
        candidate[kind][cell] = orientation;
        const verified = replay(candidate);
        if (!verified || verified.end[kind].some((value, index) =>
          candidate[kind][index] && (kind === 'trellis' ? value < 3 : value !== 2))) continue;
        const uses = verified.steps.flatMap(({ path }, index) => path.cells.includes(cell) ? [index] : []);
        const competing = hasCompetingCut(verified.steps[uses[0]], cell);
        const score = (uses.length > 1 ? 4 : 0) + (competing ? 2 : 0) + (uses[0] < 3 ? 1 : 0);
        if (score > bestScore) {
          best = { candidate: { ...candidate, [kind]: [...candidate[kind]] }, verified };
          bestScore = score;
        }
      }
      if (bestScore === (kind === 'trellis' ? 7 : 3)) break;
    }
    if (!best) return added ? current : null;
    current = best.candidate;
    route = best.verified;
  }
  return current;
}
