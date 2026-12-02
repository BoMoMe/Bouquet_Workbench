export function cut(state, width, start, end) {
  const flower = state.cells[start];
  if (start === end || !flower || state.cells[end] !== flower) return null;
  const dx = end % width - start % width;
  const dy = Math.floor(end / width) - Math.floor(start / width);
  if (dx && dy && Math.abs(dx) !== Math.abs(dy)) return null;
  const step = Math.sign(dx) + width * Math.sign(dy);
  const removed = [];
  for (let offset = 0; offset <= Math.max(Math.abs(dx), Math.abs(dy)); offset++) {
    const index = start + offset * step;
    const current = state.cells[index];
    if (current && current !== flower) return null;
    if (current) removed.push(index);
  }
  const next = { cells: [...state.cells], buds: [...state.buds] };
  for (const index of removed) {
    next.cells[index] = next.buds[index];
    next.buds[index] = 0;
  }
  return next;
}

// Potential cuts follow an axis and match the visible starting type.
export function alignedTargets(state, width, start) {
  const type = state.cells[start];
  if (!type) return [];
  return state.cells.flatMap((other, end) => {
    if (end === start || other !== type) return [];
    const dx = end % width - start % width;
    const dy = Math.floor(end / width) - Math.floor(start / width);
    return !dx || !dy || Math.abs(dx) === Math.abs(dy) ? [end] : [];
  });
}

export function legalTargets(state, width, start) {
  if (!state.cells[start]) return [];
  const targets = [];
  for (let end = 0; end < state.cells.length; end++) {
    if (cut(state, width, start, end)) targets.push(end);
  }
  return targets;
}

// Try the reference route first, then search alternate cuts within a small budget.
// Every returned move belongs to a replayable clearing route from this state.
export function findRoute(current, width, reference, deadline) {
  for (let offset = 0; offset < reference.length; offset++) {
    let state = current;
    for (const [a, b] of reference.slice(offset)) {
      state = cut(state, width, a, b);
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
    if (performance.now() > deadline || dead.size >= 4000) {
      limited = true;
      return false;
    }
    const key = state.cells.join('') + '/' + state.buds.join('');
    if (dead.has(key)) return false;
    for (const [a, b, next] of legalCuts(state, width)) {
      const suffix = canClear(next);
      if (suffix) return [[a, b], ...suffix];
      if (limited) return false;
    }
    dead.add(key);
    return false;
  }

  for (const [a, b, next] of legalCuts(current, width)) {
    const suffix = canClear(next);
    if (suffix) return { route: [[a, b], ...suffix], limited: false };
    if (limited) break;
  }
  return { route: null, limited };
}

function* legalCuts(state, width) {
  for (let a = 0; a < state.cells.length; a++) {
    if (!state.cells[a]) continue;
    for (let b = a + 1; b < state.cells.length; b++) {
      if (state.cells[a] !== state.cells[b]) continue;
      const next = cut(state, width, a, b);
      if (next) yield [a, b, next];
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
