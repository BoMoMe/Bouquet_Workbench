import { addGlassTiles, addLabElements, addLinkedBuds, addTrellises } from './game-elements.js?v=17';
import { generateBoard } from './runtime-generator.js?v=2';

self.onmessage = ({data: {candidates,seed,previous}}) => {
  try {
    for (const candidate of candidates) {
      if (candidate.element === 'lateral') continue;
      const attempts = candidate.element ? 5 : 1;
      for (let attempt = 0; attempt < attempts; attempt++) {
        const boardSeed = (seed + attempt * 214013) >>> 0;
        const base = generateBoard(candidate, boardSeed, previous);
        if (!base) continue;
        let board = addLinkedBuds(base, candidate.element === 'bud' ? 1 : candidate.budCount ?? 0);
        if (board && candidate.element === 'rainbow') board = addLabElements(board, 1, 0, boardSeed);
        if (board && candidate.element === 'glass') board = addGlassTiles(board, 1, boardSeed);
        if (board && (candidate.element === 'trellis' || candidate.trellisCount))
          board = addTrellises(board, candidate.trellisCount ?? 1, boardSeed);
        if (board) { self.postMessage({board}); return; }
      }
    }
    self.postMessage({error:candidates.some(candidate=>candidate.budCount)
      ? 'No verified linked buds fit this board. Try another seed, fewer buds, or more chain groups.'
      : 'Could not verify a new board. Try again.'});
  } catch {
    self.postMessage({error:'Could not prepare the next board. Try again.'});
  }
};
