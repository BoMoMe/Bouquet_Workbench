import { readFileSync, writeFileSync } from 'node:fs';
import { cut, legalTargets, findRoute } from '../wwwroot/game/rules.js';

const root = new URL('../Data/RuntimeLevelBanks/progression-v1/', import.meta.url);
const families = ['5x5-relief-2a-6types', '6x6-relief-2a-8types', '7x7-steady-2a-8types'];

function findSplit(state, width, reference) {
  for (let start = 0; start < state.cells.length; start++) {
    for (const end of legalTargets(state, width, start)) {
      if (end < start) continue;
      const full = cut(state, width, start, end);
      const removed = state.cells.flatMap((type, index) => type && !full.cells[index] ? [index] : []);
      if (removed.length !== 3) continue;
      // Pieces never move on these bud-free boards. One with no aligned
      // same-type partner is stranded regardless of future blocker removals.
      const stranded = full.cells.some((type, a) => type && !full.cells.some((other, b) => {
        if (a === b || type !== other) return false;
        const dx = b % width - a % width;
        const dy = Math.floor(b / width) - Math.floor(a / width);
        return !dx || !dy || Math.abs(dx) === Math.abs(dy);
      }));
      if (!stranded) continue;
      const middle = removed[1];
      for (const keep of [[start, middle], [middle, end]]) {
        const afterShort = cut(state, width, ...keep);
        const safe = findRoute(afterShort, width, reference, performance.now() + 35);
        if (!safe.route) continue;
        return { longCut: [start, end], shortCut: keep, solution: [keep, ...safe.route] };
      }
    }
  }
  return null;
}

const levels = [];
for (const family of families) {
  const folder = new URL(family + '/', root);
  const index = JSON.parse(readFileSync(new URL('index.json', folder)));
  let splitCount = 0;
  let baselineCount = 0;
  for (const id of index.levels) {
    const bytes = [...readFileSync(new URL(id + '.bytes', folder))];
    const cells = bytes.slice(0, index.cellCount);
    const solution = [];
    for (let i = index.cellCount; i < bytes.length; i += 2) solution.push(bytes.slice(i, i + 2));
    const board = { id, width: index.width, cells, solution };
    let state = { cells, buds: cells.map(() => 0) };
    let split = null;
    for (let step = 0; step < Math.min(solution.length, 6); step++) {
      const candidate = findSplit(state, board.width, solution.slice(step));
      if (candidate) {
        split = { ...candidate, cells: state.cells, setupCuts: step };
        break;
      }
      state = cut(state, board.width, ...solution[step]);
    }
    if (split && splitCount < 12) {
      levels.push({ ...board, ...split, variant: 'split' });
      splitCount++;
    } else if (!split && baselineCount < 12) {
      levels.push({ ...board, variant: 'baseline' });
      baselineCount++;
    }
    if (splitCount === 12 && baselineCount === 12) break;
  }
  if (!splitCount || !baselineCount) throw Error('Incomplete sample for ' + family + ': ' + splitCount + '/' + baselineCount);
  console.log(family, splitCount, 'verified splits and', baselineCount, 'comparison boards');
}

writeFileSync(new URL('../wwwroot/game/split-lab-boards.json', import.meta.url), JSON.stringify(levels));
