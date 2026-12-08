import fs from 'node:fs/promises';
import { addGlassTiles, addLabElements, addLinkedBuds, addTrellises } from '../wwwroot/game/game-elements.js';
import { encodeBoard } from '../wwwroot/game/board-code.js';
import { findRoute, legalPath } from '../wwwroot/game/rules.js';
import { generateBoard } from '../wwwroot/game/runtime-generator.js';

const output = new URL('../wwwroot/game/element-showcase.json', import.meta.url);
const api = process.env.BLOOMLINE_MG_API || 'http://127.0.0.1:5187/api/generate';
const chapters = ['bud', 'rainbow', 'glass', 'trellis', 'lateral'];
const tutorials = JSON.parse(await fs.readFile(new URL('../wwwroot/game/campaign-tutorials.json', import.meta.url), 'utf8'));
const teaching = (title, width, cells, solution, tip, elements = {}) => ({ title, width, cells, solution, tip, ...elements });
const mark = (length, index, value) => Array.from({ length }, (_, cell) => cell === index ? value : 0);
const lessons = [
  tutorials.find(board => board.id === 'intro-line'),
  teaching('Cross a gap', 3, [0,0,0,1,0,1,0,0,0], [[3,5]], 'A cut can cross empty cells.'),
  tutorials.find(board => board.id === 'intro-diagonal'),
  tutorials.find(board => board.id === 'intro-block'),
  teaching('Keep the trio', 4, [0,0,0,0,1,1,1,0,0,0,0,0,0,2,0,2], [[4,6],[13,15]], 'Use the outer matches to clear all three blue pieces in one cut.'),
];

const intro = {
  bud: tutorials.find(board => board.id === 'intro-bud'),
  rainbow: teaching('One shared flower', 3, [0,0,0,2,0,1,0,0,0], [[3,5]], 'The Rainbow matches the blue flower across the gap.',
    {rainbows:mark(9,3,true).map(Boolean)}),
  glass: teaching('Save the crossing', 4, [0,1,0,0,4,0,4,0,0,1,3,3,4,0,4,0],
    [[1,9],[10,11],[6,14],[4,12]], 'Glass cracks after one cut. Which pair needs this crossing?',
    {glass:mark(16,5,1)}),
  trellis: tutorials.find(board => board.id === 'intro-trellis'),
  lateral: teaching('Clear the bend', 4, [1,0,0,4,3,3,0,3,1,0,4,0,1,0,0,0],
    [[4,7],[0,12],[3,10]], 'Clear the yellow line to open the + Pivot. Then drag the red cut around the corner.',
    {pivots:[11], requiredPivots:[11], pivotMode:'lateral'}),
};
const budPractice = {
  ...teaching('Follow the bud', 4, [0,0,0,0,1,0,1,0,3,3,0,0,0,0,2,0],
    [[4,6],[6,14],[8,9]], 'Clear the blue pair to open the bud. Look for its new match.',
    {buds:mark(16,6,2)}),
  role:'relief', elements:['bud'],
};

// A negative-space ramp lets the player learn each mechanic before scanning a dense board.
const profiles = [
  [5,'relief',4], [5,'steady',5], [6,'challenge',7],
  [5,'relief',5], [6,'steady',8], [7,'challenge'],
  [5,'relief',5], [6,'steady'], [7,'challenge'],
];
const budProfiles = [
  [4,'relief'], [5,'relief',4], [5,'steady',5],
  [5,'relief',4], [5,'steady',6], [6,'challenge',7],
  [5,'relief',5], [6,'steady',8], [6,'challenge',9],
];
const rampOnly = process.argv.includes('--ramp-only');
const previousLevels = rampOnly ? JSON.parse(await fs.readFile(output,'utf8')) : [];
const fingerprints = new Set(lessons.map(board => board.cells.join(',')));

async function lateralBoard(config, seed) {
  const response = await fetch(api, {
    method:'POST', headers:{'Content-Type':'application/json'},
    body:JSON.stringify({
      method:'Manual', seed, node:1, sameTypeCycle:true,
      manual:{seedBias:.75,chainOrientationBias:.75,chainGroupCountBias:.5,minimumGroups:4,
        minimumTypes:config.chainLength ?? config.types,maximumTypes:config.chainLength ?? config.types,
        chainStage:config.fillBoard ? 3 : 2,embeddedPivot:true,embeddedPivotMaximum:1,
        islandsEnabled:config.fillBoard,finalCellsEnabled:config.fillBoard,pocketsEnabled:config.fillBoard},
      tuning:{boardSize:config.width,constructionNodes:60000,timeBudgetMilliseconds:1600},
    }),
    signal:AbortSignal.timeout(10000),
  });
  if (!response.ok) throw Error('The MG API failed with HTTP ' + response.status);
  const result = await response.json();
  if (!result.certified || !result.pivots?.length) return null;
  return { width:config.width, cells:result.cells, pivots:result.pivots, requiredPivots:result.pivots,
    pivotMode:'lateral', solution:result.solution.map(({start,end}) => [start,end]) };
}

async function practice(chapter, index, width, role, elements, chainLength) {
  const config = { width, role, types:width === 5 ? 5 : 6, family:'showcase-'+chapter+'-'+index, chainLength, fillBoard:chainLength === undefined };
  for (let attempt = 0; attempt < 400; attempt++) {
    const seed = 30000 + chapter * 10000 + index * 500 + attempt;
    let board = elements.includes('lateral') ? await lateralBoard(config, seed) : generateBoard(config, seed);
    if (!board) continue;
    if (elements.includes('bud')) board = addLinkedBuds(board, 1);
    if (board && elements.includes('rainbow')) board = addLabElements(board, 1, 0, seed);
    if (board && elements.includes('glass')) board = addGlassTiles(board, 1, seed);
    if (board && elements.includes('trellis')) board = addTrellises(board, 1, seed);
    if (!board) continue;
    if (chainLength && board.cells.filter(Boolean).length > Math.min(width * width - 4, chainLength * 3)) continue;
    if (board.requiredPivots?.length && elements.length > 1) {
      const state = { ...board, buds:board.buds || board.cells.map(() => 0) };
      const pivot = board.requiredPivots[0];
      const without = { ...state, pivots:board.pivots.filter(cell => cell !== pivot) };
      const result = findRoute(without,width,[],performance.now()+500,100000);
      if (result.route || result.limited) continue;
      let trace = state;
      let isBlocked = false;
      for (const [start,end] of board.solution) {
        const path = legalPath(trace,width,start,end);
        if (!path) break;
        if (path.points.length === 3 && path.points[1] === pivot && !legalPath(state,width,start,end)) {
          isBlocked = true;
          break;
        }
        // This check only needs the state at the certified bend.
        trace = cutTrace(trace,width,start,end,path);
      }
      if (!isBlocked) continue;
    }
    const fingerprint = board.cells.join(',');
    if (fingerprints.has(fingerprint)) continue;
    try { encodeBoard(board); } catch { continue; }
    fingerprints.add(fingerprint);
    const { cells, solution, buds, rainbows, glass, trellis, pivots, requiredPivots, pivotMode } = board;
    return { width, cells, solution, buds, rainbows, glass, trellis, pivots, requiredPivots, pivotMode, role, elements };
  }
  throw Error('No verified puzzle for chapter ' + chapter + ', practice ' + index + ' (' + elements.join(', ') + ')');
}

import { cut as cutTrace } from '../wwwroot/game/rules.js';
const boards = lessons.map(board => ({ ...board, role:'intro', elements:[] }));
for (const [chapter, mechanic] of chapters.entries()) {
  boards.push({ ...intro[mechanic], role:'intro', elements:[mechanic] });
  for (const [index, [width, role, length]] of (chapter === 0 ? budProfiles : profiles).entries()) {
    const mix = chapter > 0 && [5,7,8].includes(index);
    const earlier = chapters[(chapter + index - 1) % Math.max(chapter,1)];
    const elements = mix ? [mechanic, earlier] : [mechanic];
    if (chapter === 0 && index === 0) boards.push(budPractice);
    else if (rampOnly && chapter > 0 && length === undefined) boards.push(previousLevels[boards.length]);
    else boards.push(await practice(chapter, index, width, role, elements, length));
  }
  console.log('Verified chapter', chapter + 1, mechanic);
}
const levels = boards.map((board, index) => ({ ...board, id:'elements-v1-'+(index+1) }));
for (const board of levels) encodeBoard(board);
await fs.writeFile(output, JSON.stringify(levels) + '\n');
console.log('Wrote', levels.length, 'verified showcase puzzles.');
