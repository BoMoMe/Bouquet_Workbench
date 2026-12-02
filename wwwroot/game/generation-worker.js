import { addLinkedBuds } from './game-elements.js?v=1';
import { generateBoard } from './runtime-generator.js?v=2';

self.onmessage = ({data: {candidates,seed,previous}}) => {
  try {
    for (const candidate of candidates) {
      const base=generateBoard(candidate,seed,previous);
      const board=base && addLinkedBuds(base,candidate.budCount ?? 0);
      if (board) { self.postMessage({board}); return; }
    }
    self.postMessage({error:candidates.some(candidate=>candidate.budCount)
      ? 'No verified linked buds fit this board. Try another seed, fewer buds, or more chain groups.'
      : 'Could not verify a new board. Try again.'});
  } catch {
    self.postMessage({error:'Could not prepare the next board. Try again.'});
  }
};
