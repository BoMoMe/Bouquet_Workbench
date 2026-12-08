import { compositeCell, compositeWidth, quadrantOf, quadrantWidth } from './quadrants.js?v=1';

function span(width, start, end) {
  if (start === end) return null;
  const dx = end % width - start % width;
  const dy = Math.floor(end / width) - Math.floor(start / width);
  if (dx && dy && Math.abs(dx) !== Math.abs(dy)) return null;
  const step = Math.sign(dx) + width * Math.sign(dy);
  return Array.from({ length: Math.max(Math.abs(dx), Math.abs(dy)) + 1 }, (_, offset) => start + offset * step);
}

function matchesEnds(state, start, end) {
  return start !== end && state.cells[start] && state.cells[end] &&
    (state.cells[start] === state.cells[end] || state.rainbows?.[start] || state.rainbows?.[end]);
}

function* paths(state, width, start, end, through) {
  if (width === compositeWidth && state.separateQuadrants && quadrantOf(start) !== quadrantOf(end)) return;
  const straight = span(width, start, end);
  if (straight && through === undefined) yield { points: [start, end], cells: straight };
  for (const pivot of state.pivots || []) {
    if (through !== undefined && pivot !== through) continue;
    const first = span(width, start, pivot);
    const second = span(width, pivot, end);
    if (!first || !second) continue;
    const mode = (pivot === state.requiredPivot || state.requiredPivots?.includes(pivot)) ? 'lateral' : state.pivotMode;
    if (mode && mode !== 'full') {
      const diagonalLeg = leg => ![1, width].includes(Math.abs(leg[1] - leg[0]));
      const wantDiagonal = mode === 'diagonal';
      if (diagonalLeg(first) !== wantDiagonal || diagonalLeg(second) !== wantDiagonal) continue;
    }
    const cells = [...first, ...second.slice(1)];
    if (new Set(cells).size !== cells.length || (straight && cells.every(cell => straight.includes(cell)))) continue;
    yield { points: [start, pivot, end], cells };
  }
}

// 1/2 are horizontal/vertical before the turn; 3/4 are the locked axes.
function trellisAllows(state, width, path, index, offset) {
  const slot = state.trellis?.[index];
  if (!slot) return true;
  const axis = slot % 2 ? 1 : width;
  return Math.abs(index - path.cells[offset - 1]) === axis &&
    Math.abs(path.cells[offset + 1] - index) === axis;
}

function* legalPaths(state, width, start, end, through) {
  if (!matchesEnds(state, start, end)) return;
  for (const path of paths(state, width, start, end, through)) {
    let type = 0;
    const clear = path.cells.every((index, offset) => {
      if (!trellisAllows(state, width, path, index, offset)) return false;
      if (state.glass?.[index] === 2) return false;
      const flower = state.cells[index];
      if (!flower || state.rainbows?.[index]) return true;
      if (!type) type = flower;
      return type === flower;
    });
    if (clear) yield path;
  }
}

export function legalPath(state, width, start, end, through) {
  return legalPaths(state, width, start, end, through).next().value ?? null;
}

export function cutMove(state, width, move) {
  const [start, end, through] = move;
  return cut(state, width, start, end, legalPath(state, width, start, end, through));
}

export function cut(state, width, start, end, path = legalPath(state, width, start, end)) {
  if (!path) return null;
  const next = { ...state, cells: [...state.cells], buds: [...state.buds] };
  if (state.rainbows) next.rainbows = [...state.rainbows];
  if (state.glass) next.glass = [...state.glass];
  if (state.trellis) next.trellis = [...state.trellis];
  for (const index of path.cells) {
    if (next.trellis?.[index] >= 5) next.trellis[index] = 11 - next.trellis[index];
    else if (next.trellis?.[index] === 1) next.trellis[index] = 4;
    else if (next.trellis?.[index] === 2) next.trellis[index] = 3;
    if (next.glass?.[index] === 1) next.glass[index] = 2;
    if (!state.cells[index]) continue;
    next.cells[index] = next.buds[index];
    next.buds[index] = 0;
    if (next.rainbows) next.rainbows[index] = false;
  }
  return next;
}

export function dragPath(state, width, start, end, through) {
  return paths(state, width, start, end, through).next().value;
}

export function possiblePath(state, width, start, end) {
  return matchesEnds(state, start, end) ? dragPath(state, width, start, end) : undefined;
}

export function alignedTargets(state, width, start) {
  return state.cells.flatMap((_, end) => possiblePath(state, width, start, end) ? [end] : []);
}

export function legalTargets(state, width, start) {
  return state.cells.flatMap((_, end) => legalPath(state, width, start, end) ? [end] : []);
}

// Try the reference route first, then search alternate cuts within a small budget.
// Every returned move belongs to a replayable clearing route from this state.
export function findRoute(current, width, reference, deadline, maxStates = 4000) {
  if (width === compositeWidth) {
    const route = [];
    let independent = true;
    for (let quadrant = 0; quadrant < 4; quadrant++) {
      const indices = Array.from({ length: quadrantWidth ** 2 }, (_, cell) => compositeCell(quadrant, cell));
      const cells = indices.map(cell => current.cells[cell]);
      if (!cells.some(Boolean)) continue;
      const local = reference.filter(move => move.every(cell => quadrantOf(cell) === quadrant))
        .map(move => move.map(cell => indices.indexOf(cell)));
      const result = findRoute({ cells, buds: cells.map(() => 0) }, quadrantWidth, local, deadline, maxStates);
      if (!result.route) { independent = false; break; }
      route.push(...result.route.map(move => move.map(cell => indices[cell])));
    }
    if (independent) return { route, limited: false };
  }
  for (let offset = 0; offset < reference.length; offset++) {
    let state = current;
    for (const move of reference.slice(offset)) {
      state = cutMove(state, width, move);
      if (!state) break;
    }
    if (state && !state.cells.some(Boolean)) {
      return { route: reference.slice(offset), limited: false };
    }
  }

  const dead = new Set();
  let limited = false;
  function canClear(state) {
    if (!state.cells.some(Boolean)) return [];
    if (performance.now() > deadline || dead.size >= maxStates) {
      limited = true;
      return false;
    }
    const key = JSON.stringify([state.cells, state.buds, state.rainbows, state.glass, state.trellis]);
    if (dead.has(key)) return false;
    for (const [move, next] of legalCuts(state, width)) {
      const suffix = canClear(next);
      if (suffix) return [move, ...suffix];
      if (limited) return false;
    }
    dead.add(key);
    return false;
  }

  for (const [move, next] of legalCuts(current, width)) {
    const suffix = canClear(next);
    if (suffix) return { route: [move, ...suffix], limited: false };
    if (limited) break;
  }
  return { route: null, limited };
}

// Only flag pieces with no potential route, even if temporary blockers clear.
export function orphanCells(state, width) {
  const occupied = state.cells.flatMap((type, index) => type ? [index] : []);
  const types = state.cells.map((type, index) => [type, state.buds?.[index]].filter(Boolean));
  const reachable = new Set();
  for (const [offset, start] of occupied.entries()) {
    for (let i = offset + 1; i < occupied.length; i++) {
      const end = occupied[i];
      const startWild = state.rainbows?.[start];
      const endWild = state.rainbows?.[end];
      const anyColor = startWild && endWild;
      const matching = startWild ? types[end] : endWild ? types[start] : types[start].filter(type => types[end].includes(type));
      if (!matching.length && !anyColor) continue;
      for (const path of paths(state, width, start, end)) {
        if (path.cells.some(index => state.glass?.[index] === 2)) continue;
        for (const index of path.cells) {
          if (state.cells[index] && (anyColor || state.rainbows?.[index] || matching.includes(state.cells[index]))) {
            reachable.add(index);
          }
        }
      }
    }
  }
  return new Set(occupied.filter(index => !reachable.has(index)));
}

export function hasLegalCut(state, width) {
  return !legalCuts(state, width).next().done;
}

function* legalCuts(state, width) {
  for (let a = 0; a < state.cells.length; a++) {
    if (!state.cells[a]) continue;
    for (let b = a + 1; b < state.cells.length; b++) {
      for (const path of legalPaths(state, width, a, b)) {
        const move = path.points.length === 3 ? [a, b, path.points[1]] : [a, b];
        yield [move, cut(state, width, a, b, path)];
      }
    }
  }
}


export function planAssistance(states, width, reference) {
  const current = states.length - 1;
  const deadline = performance.now() + 95;
  for (let index = current; index >= 0; index--) {
    const result = findRoute(states[index], width, reference, deadline);
    if (result.route) return { index, route: result.route.slice(0, 3) };
    if (index === current && result.limited) break;
  }
  return null;
}
