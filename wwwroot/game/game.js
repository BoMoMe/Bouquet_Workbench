import { combineQuadrants, compositeWidth, quadrantWidth } from './quadrants.js?v=1';
import { decodeBoard, encodeBoard } from './board-code.js?v=10';
import { addGlassTiles, addLabElements, addLinkedBuds, addTrellises } from './game-elements.js?v=17';
import { choose, interval, record } from './progression.js?v=3';
import { alignedTargets, cut, cutMove, dragPath, findRoute, hasLegalCut, legalPath, legalTargets, orphanCells, possiblePath, planAssistance } from './rules.js?v=98';

const params = new URLSearchParams(location.search);
const look = params.get('look');
const sharedMode = params.get('mode') === 'shared';
const splitLab = params.get('lab') === 'split';
const mgLab = ['mg', 'generator'].includes(params.get('lab'));
if (mgLab) document.documentElement.dataset.lab = 'mg';
const lab = splitLab || mgLab;
const previewLooks = ['paper', 'tracks', 'wells', 'night', 'graphite', 'octagons', 'faceted'];
const elementsShowcase = params.get('mode') === 'elements';
const campaign = !elementsShowcase && !sharedMode && !lab && !previewLooks.includes(look) && params.get('mode') !== 'showcase';
const playerLooks = ['night', 'petals', 'buttons', 'soft-3d', 'graphite', 'octagons', 'faceted'];
const octagonLooks = ['octagons', 'faceted'];
const themeKey = 'bloomline.theme.v1';
let savedLook;
try { savedLook = localStorage.getItem(themeKey); } catch {}
let activeLook = previewLooks.includes(look) ? look : playerLooks.includes(savedLook) ? savedLook : 'night';

const get = id => document.getElementById(id);
const board = get('board');
const orphanHint = get('orphan-hint');
const orphanHintKey = 'bloomline.orphan-hint.v1';
try { orphanHint.checked = localStorage.getItem(orphanHintKey) !== 'off'; } catch {}
orphanHint.addEventListener('change', () => {
  try { localStorage.setItem(orphanHintKey, orphanHint.checked ? 'on' : 'off'); } catch {}
  if (level) render(get('message').textContent);
});
const guides = get('guides');
const tapConnectors = get('tap-connectors');
const reducedMotion = matchMedia('(prefers-reduced-motion: reduce)');
const storageKey = elementsShowcase ? 'bloomline.elements-showcase.v1' : sharedMode ? 'bloomline.shared-board.v1' : campaign ? 'bloomline.generated-campaign.v1' : mgLab ? 'bloomline.mg-lab.v1' : splitLab ? 'bloomline.split-lab.v1' : previewLooks.includes(look) ? 'bloomline.look-preview.v1' : 'bloomline.progress.v1';
const palettes = {
  night: ['', '#5c86f1', '#a36bdf', '#f5c94f', '#ed6264', '#66ad59', '#f4a1cf', '#42d4ca', '#f0ebe3'],
  buttons: ['', '#437de0', '#a668de', '#f6c329', '#ed484d', '#26ad67', '#eb72b1', '#22b9c4', '#f08c31'],
  'soft-3d': ['', '#3289df', '#a468e8', '#ffcc35', '#e95063', '#55ab61', '#e87daa', '#20b6ba', '#fb9136'],
  petals: ['', '#4e83df', '#a35ed5', '#ffd333', '#f6323a', '#53c049', '#f675b4', '#22b9c4', '#f08c31'],
  graphite: ['', '#111111', '#292929', '#414141', '#575757', '#232323', '#373737', '#1b1b1b', '#4b4b4b'],
  other: ['', '#376bb8', '#8150b2', '#c68b21', '#cb514b', '#3f8454', '#b74888', '#278e94', '#7c822d'],
};
const buttonShapes = ['', 'circle', 'square', 'circle', 'rounded square',
  'rounded square', 'circle', 'rounded square', 'square'];
const graphiteShades = ['', 'ink black', 'coal black', 'slate gray', 'ash gray', 'carbon black', 'graphite gray', 'jet black', 'charcoal gray'];
const colorNames = ['', 'blue', 'purple', 'gold', 'red', 'green', 'pink', 'teal'];
let colors;
let pieceNames;
function applyLook() {
  document.documentElement.dataset.look = activeLook;
  document.querySelector('meta[name="theme-color"]').content =
    getComputedStyle(document.documentElement).getPropertyValue('--page').trim();
  colors = palettes[octagonLooks.includes(activeLook) ? 'buttons' : activeLook] ?? palettes.other;
  const lastColor = ['buttons', 'petals', 'soft-3d', ...octagonLooks].includes(activeLook) ? 'orange' : activeLook === 'night' ? 'ivory' : 'olive';
  const swatchNames = activeLook === 'graphite' ? graphiteShades : [...colorNames, lastColor];
  const usesButtonShapes = activeLook === 'buttons' || activeLook === 'graphite';
  pieceNames = swatchNames.map((name, type) =>
    name ? name + ' ' + (usesButtonShapes ? buttonShapes[type] : octagonLooks.includes(activeLook) ? 'octagon' : activeLook === 'petals' ? 'flower' : activeLook === 'soft-3d' ? 'rounded square' : 'circle') : '');
}
applyLook();
const theme = get('theme');
if (!playerLooks.includes(activeLook)) theme.add(new Option('Style preview', activeLook));
theme.value = activeLook;

const showBudColors = get('show-bud-colors');
const budColorsKey = 'bloomline.bud-colors.v1';
try { showBudColors.checked = localStorage.getItem(budColorsKey) === 'on'; } catch {}
showBudColors.addEventListener('change', () => {
  try { localStorage.setItem(budColorsKey, showBudColors.checked ? 'on' : 'off'); } catch {}
  if (level) render(get('message').textContent);
});

const gridStyle = get('grid-style');
const gridKey = 'bloomline.grid-style.v1';
let preferredGridStyle;
try {
  const saved = localStorage.getItem(gridKey);
  const legacy = localStorage.getItem('bloomline.grid-lines.v1');
  if (['lines', 'dots', 'off'].includes(saved)) preferredGridStyle = saved;
  else if (legacy === 'off') preferredGridStyle = 'off';
} catch {}
function applyGridStyle() {
  const style = preferredGridStyle ?? (activeLook === 'soft-3d' ? 'dots' : 'lines');
  gridStyle.value = style;
  document.documentElement.dataset.grid = style;
  get('grid-dot-options').hidden = style !== 'dots';
  get('grid-line-options').hidden = style !== 'lines';
}
applyGridStyle();
gridStyle.addEventListener('change', () => {
  preferredGridStyle = gridStyle.value;
  applyGridStyle();
  try { localStorage.setItem(gridKey, preferredGridStyle); } catch {}
});

for (const kind of ['dot', 'line']) {
  const input = get('grid-' + kind + '-size');
  const key = 'bloomline.grid-' + kind + '-size.v1';
  try {
    const saved = Number(localStorage.getItem(key));
    if (Number.isInteger(saved) && saved >= Number(input.min) && saved <= Number(input.max)) input.value = saved;
  } catch {}
  const update = () => {
    const value = input.value + ' px';
    get(input.id + '-value').value = value;
    input.setAttribute('aria-valuetext', value);
    document.documentElement.style.setProperty('--grid-' + kind + '-size', input.value + 'px');
  };
  input.addEventListener('input', () => {
    update();
    try { localStorage.setItem(key, input.value); } catch {}
  });
  update();
}

const dragConnector = get('drag-connector');
const showDragConnector = get('show-drag-connector');
const dragConnectorKey = 'bloomline.drag-connector.v1';
const connectorWidth = get('connector-width');
const connectorWidthKey = 'bloomline.connector-width.v1';
try {
  const savedWidth = Number(localStorage.getItem(connectorWidthKey));
  if (savedWidth >= Number(connectorWidth.min) && savedWidth <= Number(connectorWidth.max)) {
    connectorWidth.value = savedWidth;
  }
} catch {}
function applyConnectorWidth() {
  const width = connectorWidth.value + ' px';
  get('connector-width-value').value = width;
  connectorWidth.setAttribute('aria-valuetext', width);
  dragConnector.parentElement.style.setProperty('--connector-width', connectorWidth.value + 'px');
}
applyConnectorWidth();
connectorWidth.addEventListener('input', applyConnectorWidth);
connectorWidth.addEventListener('change', () => {
  try { localStorage.setItem(connectorWidthKey, connectorWidth.value); } catch {}
});
try { showDragConnector.checked = localStorage.getItem(dragConnectorKey) !== 'off'; } catch {}
function updateDragConnectorOption() {
  get('drag-connector-option').hidden = !octagonLooks.includes(activeLook);
  get('connector-width-option').hidden = !octagonLooks.includes(activeLook) || !showDragConnector.checked;
  dragConnector.hidden = true;
}
updateDragConnectorOption();
showDragConnector.addEventListener('change', () => {
  updateDragConnectorOption();
  if (level && !get('game').hidden) render(get('message').textContent);
  try { localStorage.setItem(dragConnectorKey, showDragConnector.checked ? 'on' : 'off'); } catch {}
});

const pieceSizeKey = 'bloomline.piece-size.v1';
const pieceSize = get('piece-size');
let customSize;
try {
  const savedSize = Number(localStorage.getItem(pieceSizeKey));
  if (Number.isInteger(savedSize) && savedSize >= Number(pieceSize.min) && savedSize <= Number(pieceSize.max)) {
    customSize = savedSize;
  }
} catch {}

function updatePieceSize() {
  const defaults = { night: 66, petals: 88, buttons: 70, 'soft-3d': 78, graphite: 66, octagons: 70, faceted: 70, paper: 62, tracks: 59, wells: 62 };
  const size = customSize ?? defaults[activeLook];
  pieceSize.value = size;
  get('piece-size-value').value = size + '%';
  pieceSize.setAttribute('aria-valuetext', size + '% of a cell');
  board.style.setProperty('--piece-size', size + '%');
}

pieceSize.addEventListener('input', () => {
  customSize = Number(pieceSize.value);
  updatePieceSize();
});
pieceSize.addEventListener('change', () => {
  try { localStorage.setItem(pieceSizeKey, String(customSize)); } catch {}
});
updatePieceSize();

let levels = [];
let save = { id: null, moves: [], cleared: [] };
try {
  const stored = JSON.parse(localStorage.getItem(storageKey));
  if (stored && Array.isArray(stored.moves) && Array.isArray(stored.cleared)) save = stored;
} catch {}
if (campaign && !save.dda) {
  const seed = crypto.getRandomValues(new Uint32Array(1))[0];
  save.dda = { seed, node:1, since:0, challengeAt:interval(seed), recovery:0,
    consecutiveRelief:0, recent:[], fingerprints:[], board:null, effort:null };
}
let preparing = false;
let activeClock = false;
let lastTick = performance.now();
let lastCheckpoint = lastTick;

function tick() {
  if (!campaign) return;
  const now = performance.now();
  const effort = save.dda.effort;
  if (activeClock && effort) {
    const elapsed = (now - lastTick) / 1000;
    effort.seconds += elapsed;
    effort.sinceCut += elapsed;
    effort.stall = Math.max(effort.stall, effort.sinceCut);
  }
  lastTick = now;
  activeClock = Boolean(effort && level && !save.cleared.includes(level.id) &&
    !preparing && !document.hidden && document.hasFocus() &&
    !get('game').hidden && !get('instructions').open && !get('result').open);
}
function logEffort(field, count = 1, resetStall = false) {
  if (!campaign || !save.dda.effort || save.cleared.includes(level.id)) return;
  tick();
  save.dda.effort[field] += count;
  if (resetStall) save.dda.effort.sinceCut = 0;
  persist();
}

let level;
let states = [];
let selected = null;
let pointer = null;
let traceAnimation;
let assistedCuts = [];
let suppressClick = false;

function persist() {
  try { localStorage.setItem(storageKey, JSON.stringify(save)); }
  catch {}
}

function render(message = '', focus = null) {
  pointer = null;
  clearDragPreview();
  const state = states.at(-1);
  const hint = assistedCuts[0];
  const targets = hint || selected === null ? [] : legalTargets(state, level.width, selected);
  const showGuideSource = !hint && selected !== null && alignedTargets(state, level.width, selected).length > 0;
  const orphans = orphanHint.checked ? orphanCells(state, level.width) : null;
  const left = state.cells.filter(Boolean).length + state.buds.filter(Boolean).length;
  const number = campaign ? save.dda.node : levels.indexOf(level) + 1;
  get('level-number').textContent = sharedMode ? 'Shared puzzle' : lab ? 'Lab board' : 'Level ' + number;
  get('bud-colors-option').hidden = !level.buds?.some(Boolean);
  get('remaining').textContent = left + ' left';
  const chapter = get('element-chapter');
  chapter.hidden = !elementsShowcase;
  if (elementsShowcase) {
    const names = { bud:'Linked Bud', rainbow:'Rainbow', glass:'Glass Tile', trellis:'Turning Trellis', lateral:'Lateral Pivot' };
    chapter.textContent = level.elements.length ? level.elements.map(element => names[element]).join(' + ') : 'Core gameplay';
  }
  get('message').textContent = message || (states.length === 1 && selected === null && !hint ? level.tip?.replaceAll('spheres', 'pieces').replaceAll('sphere', 'piece') : '') || '';
  get('assistant').disabled = left === 0;
  get('dead-end-hint').hidden = left === 0 || hasLegalCut(state, level.width);
  get('undo').disabled = states.length < 2;
  get('restart').disabled = states.length < 2 && selected === null;
  board.style.setProperty('--width', level.width);
  const composite = level.width === compositeWidth;
  get('separate-quadrants-option').hidden = !composite;
  get('separate-quadrants').checked = Boolean(level.separateQuadrants);
  board.toggleAttribute('data-quadrants', composite && Boolean(level.separateQuadrants));
  board.replaceChildren(...state.cells.map((type, index) => {
    const tile = document.createElement('button');
    tile.className = type ? 'tile' : 'tile empty';
    if (composite && index % compositeWidth === quadrantWidth - 1) tile.classList.add('quadrant-right');
    if (composite && Math.floor(index / compositeWidth) === quadrantWidth - 1) tile.classList.add('quadrant-bottom');
    if (showGuideSource && index === selected) tile.classList.add('guide-source');
    if (hint?.includes(index)) tile.classList.add('hint');
    if (orphans?.has(index)) tile.classList.add('orphan-hint');
    if (state.rainbows?.[index]) tile.classList.add('rainbow');
    if (state.pivots?.includes(index)) {
      tile.classList.add('pivot');
      tile.dataset.pivotMode = (index === state.requiredPivot || state.requiredPivots?.includes(index)) ? 'lateral' : state.pivotMode || 'full';
    }
    const glass = state.glass?.[index];
    if (glass) tile.classList.add(glass === 1 ? 'glass-intact' : 'glass-cracked');
    const slot = state.trellis?.[index];
    if (slot) {
      tile.classList.add('trellis');
      tile.dataset.axis = slot % 2 ? 'horizontal' : 'vertical';
      if (slot === 3 || slot === 4) tile.classList.add('trellis-locked');
    }
    tile.disabled = !type;
    tile.dataset.cell = index;
    tile.setAttribute('aria-pressed', String(index === selected));
    tile.setAttribute('aria-label', 'Row ' + (Math.floor(index / level.width) + 1) +
      ', column ' + (index % level.width + 1) + ', ' + (state.rainbows?.[index] ? 'rainbow flower' : pieceNames[type] || 'empty') +
      (state.pivots?.includes(index) ? ', ' + tile.dataset.pivotMode + ' pivot cell' : '') +
      (slot ? ', ' + tile.dataset.axis + ((slot === 3 || slot === 4) ? ' locked trellis' : ' turning trellis') : '') +
      (glass === 1 ? ', intact glass tile' : glass === 2 ? ', cracked glass blocks cuts' : '') +
      (state.buds[index] ? (showBudColors.checked ? ', bud reveals ' + pieceNames[state.buds[index]] : ', hidden bud') : '') +
      (targets.includes(index) ? ', legal cut target' : '') +
      (orphans?.has(index) ? ', no possible cut' : '') +
      (hint?.includes(index) ? ', Assistant target' : ''));
    if (type) {
      tile.style.setProperty('--piece', colors[type]);
      const shape = document.createElement('span');
      shape.className = 'shape';
      shape.dataset.primitive = state.rainbows?.[index] ? 'rounded-square' : buttonShapes[type].replace(' ', '-');
      shape.setAttribute('aria-hidden', 'true');
      shape.dataset.flower = type;
      tile.append(shape);
    }
    if (state.buds[index]) {
      const bud = document.createElement('span');
      bud.className = 'bud';
      if (showBudColors.checked) {
        bud.classList.add('revealed-color');
        bud.style.setProperty('--bud-color', colors[state.buds[index]]);
      }
      bud.setAttribute('aria-hidden', 'true');
      tile.append(bud);
    }
    return tile;
  }));
  drawGuides(targets);
  if (focus !== null) {
    const tile = board.children[focus];
    (tile.disabled ? board.querySelector('button:not([disabled])') || get('undo') : tile).focus();
  }
}

function openLevel(next, resume = false) {
  tick();
  if (campaign && save.id !== next.id) {
    save.dda.effort = { width:next.width, referenceCuts:next.solution.length, family:next.family || 'authored',
      fresh:Boolean(next.role), seconds:0, sinceCut:0, stall:0, undos:0, resets:0, rewinds:0, hints:0 };
  }
  const moves = resume && save.id === next.id ? [...save.moves] : [];
  level = next;
  states = [{ cells: next.cells, buds: next.buds || next.cells.map(() => 0), rainbows: next.rainbows, pivots: next.pivots, pivotMode: next.pivotMode, requiredPivot: next.requiredPivot, requiredPivots: next.requiredPivots, glass: next.glass, trellis: next.trellis, separateQuadrants: next.separateQuadrants }];
  selected = pointer = null;
  dragConnector.hidden = true;
  assistedCuts = [];
  traceAnimation?.cancel();
  save.id = next.id;
  save.moves = [];
  for (const move of moves) {
    if (!Array.isArray(move) || ![2, 3].includes(move.length) || !move.every(i => Number.isInteger(i) && i >= 0 && i < next.cells.length)) break;
    const after = cutMove(states.at(-1), level.width, move);
    if (!after) break;
    states.push(after);
    save.moves.push(move);
  }
  persist();
  get('welcome').hidden = true;
  get('game').hidden = false;
  tick();
  render();
  get('level-number').focus();
  if (!states.at(-1).cells.some(Boolean)) showResult();
}

function showResult() {
  tick();
  if (!save.cleared.includes(level.id)) {
    if (campaign) record(save.dda, save.dda.effort, level.role, save.dda.node);
    save.cleared.push(level.id);
  }
  tick();
  persist();
  const complete = !sharedMode && !campaign && !lab && levels.every(puzzle => save.cleared.includes(puzzle.id));
  get('result-title').textContent = complete ? 'Garden cleared' : 'Puzzle cleared';
  get('result-detail').textContent = save.moves.length + (save.moves.length === 1 ? ' cut' : ' cuts') +
    (complete ? ' · Every puzzle complete' : '');
  get('next').hidden = sharedMode || (elementsShowcase && complete);
  get('next').textContent = campaign ? 'Next puzzle' : lab ? 'Load board' : levels.indexOf(level) + 1 === levels.length ? 'Puzzles' : 'Next puzzle';
  if (!get('result').open) get('result').showModal();
}

function positionLine(line, start, end, container) {
  const a = board.children[start].getBoundingClientRect();
  const b = board.children[end].getBoundingClientRect();
  const tray = container.getBoundingClientRect();
  const dx = b.left + b.width / 2 - a.left - a.width / 2;
  const dy = b.top + b.height / 2 - a.top - a.height / 2;
  line.style.left = a.left + a.width / 2 - tray.left + 'px';
  line.style.top = a.top + a.height / 2 - tray.top + 'px';
  line.style.width = Math.hypot(dx, dy) + 'px';
  line.style.transform = 'rotate(' + Math.atan2(dy, dx) + 'rad)';
}

function guideSegments(points, className, layer, color, blocked = false) {
  return points.slice(1).map((end, index) => {
    const line = document.createElement('span');
    line.className = className;
    if (color) line.style[blocked ? 'borderColor' : 'backgroundColor'] = color;
    positionLine(line, points[index], end, layer);
    return line;
  });
}

function drawGuides(targets) {
  const usePieceColor = octagonLooks.includes(activeLook) && showDragConnector.checked;
  const targetLayer = usePieceColor ? tapConnectors : guides;
  const potential = selected !== null && !assistedCuts.length
    ? alignedTargets(states.at(-1), level.width, selected) : [];
  const state = states.at(-1);
  const targetLines = potential.flatMap(end => {
    const blocked = !targets.includes(end);
    const path = blocked ? possiblePath(state, level.width, selected, end) : legalPath(state, level.width, selected, end);
    const color = usePieceColor ? colors[state.cells[selected]] : null;
    return guideSegments(path.points, blocked ? 'cut-guide blocked-guide' : 'cut-guide', targetLayer, color, blocked);
  });
  tapConnectors.replaceChildren(...(usePieceColor ? targetLines : []));
  const lines = usePieceColor ? [] : targetLines;
  if (assistedCuts.length) {
    const path = legalPath(state, level.width, ...assistedCuts[0]);
    if (path) lines.push(...guideSegments(path.points, 'cut-guide assistant-guide', guides));
  }
  guides.replaceChildren(...lines);
}

new ResizeObserver(() => {
  if (!board.clientWidth || !level) return;
  const targets = assistedCuts.length || selected === null ? [] : legalTargets(states.at(-1), level.width, selected);
  drawGuides(targets);
}).observe(board);

function trace(start, end, success) {
  const line = get('trace');
  positionLine(line, start, end, line.parentElement);
  line.style.background = success ? 'var(--accent)' : 'var(--invalid)';
  traceAnimation?.cancel();
  const fade = [{ opacity: .85 }, { opacity: 0 }];
  const sweep = [
    { opacity: 1, clipPath: 'inset(0 100% 0 0)' },
    { opacity: 1, clipPath: 'inset(0 0 0 0)', offset: .35 },
    { opacity: 0, clipPath: 'inset(0 0 0 0)' },
  ];
  traceAnimation = line.animate(success && !reducedMotion.matches ? sweep : fade, {
    duration: success ? 250 : 170,
    easing: 'ease-out',
  });
}

function playCollectFeedback(before, after) {
  if (reducedMotion.matches) return;
  let collected = 0;
  before.cells.forEach((type, index) => {
    if (!type || (type === after.cells[index] && before.rainbows?.[index] === after.rainbows?.[index])) return;
    const tile = board.children[index];
    const ghost = document.createElement('span');
    ghost.className = before.rainbows?.[index] ? 'shape collected-piece rainbow-piece' : 'shape collected-piece';
    ghost.dataset.primitive = before.rainbows?.[index] ? 'rounded-square' : buttonShapes[type].replace(' ', '-');
    ghost.setAttribute('aria-hidden', 'true');
    if (!before.rainbows?.[index]) ghost.style.setProperty('--piece', colors[type]);
    ghost.style.setProperty('--collect-delay', Math.min(collected++ * 17, 65) + 'ms');
    ghost.addEventListener('animationend', () => ghost.remove(), { once: true });
    ghost.addEventListener('animationcancel', () => ghost.remove(), { once: true });
    ghost.dataset.flower = type;
    tile.append(ghost);
    if (after.cells[index]) tile.classList.add('bloomed');
  });
  get('remaining').animate([{ opacity: .62 }, { opacity: 1 }], 180);
}

function choosePiece(end, start = selected, through) {
  const state = states.at(-1);
  if (!state?.cells[end]) return;
  if (start === null || start === end) {
    selected = start === end ? null : end;
    render('', end);
    board.children[end].classList.add('tap-feedback');
    return;
  }
  const path = legalPath(state, level.width, start, end, through);
  const after = cut(state, level.width, start, end, path);
  if (!path || path.points.length === 2) trace(start, end, Boolean(after));
  selected = null;
  if (!after) {
    render('That cut needs matching ends and a clear line.', end);
    board.children[start].classList.add('cut-rejected');
    board.children[end].classList.add('cut-rejected');
    return;
  }
  const hint = assistedCuts[0];
  const expected = hint && cutMove(state, level.width, hint);
  if (expected && after.cells.every((type, i) => type === expected.cells[i] && after.buds[i] === expected.buds[i] && after.rainbows?.[i] === expected.rainbows?.[i] && after.glass?.[i] === expected.glass?.[i] && after.trellis?.[i] === expected.trellis?.[i])) {
    assistedCuts.shift();
  } else {
    assistedCuts = [];
  }
  states.push(after);
  save.moves.push(path.points.length === 3 ? [start, end, path.points[1]] : [start, end]);
  if (campaign && !save.cleared.includes(level.id)) { tick(); save.dda.effort.sinceCut = 0; }
  persist();
  const opened = state.buds.filter(Boolean).length - after.buds.filter(Boolean).length;
  const cleared = !after.cells.some(Boolean);
  render(cleared ? 'Puzzle cleared.' : opened ? (opened === 1 ? 'A bud opened.' : 'Buds opened.') : '', end);
  after.trellis?.forEach((slot, index) => {
    if (slot !== state.trellis[index]) board.children[index].classList.add('trellis-turn');
  });
  for (const index of path.cells) {
    board.children[index].animate([
      { boxShadow: 'inset 0 0 0 2px var(--accent)', backgroundColor: 'var(--selected)' },
      { boxShadow: 'inset 0 0 0 2px transparent', backgroundColor: 'transparent' },
    ], { duration: reducedMotion.matches ? 90 : 200 });
  }
  playCollectFeedback(state, after);
  if (cleared) showResult();
}

board.addEventListener('click', event => {
  if (suppressClick && event.detail !== 0) return;
  const tile = event.target.closest('[data-cell]');
  if (tile) choosePiece(Number(tile.dataset.cell));
});
board.addEventListener('pointerdown', event => {
  const tile = event.target.closest('[data-cell]');
  if (event.isPrimary && event.button === 0 && tile && !tile.disabled) {
    suppressClick = false;
    const start = Number(tile.dataset.cell);
    pointer = { id: event.pointerId, start, end: start };
    tile.classList.add('drag-path', 'drag-match');
  }
});
function clearDragPreview() {
  dragConnector.hidden = true;
  dragConnector.parentElement.querySelectorAll(".pivot-drag-segment").forEach(line => line.remove());
  for (const tile of board.querySelectorAll('.drag-path, .drag-match')) tile.classList.remove('drag-path', 'drag-match');
}

function dragPivot(state, start, end, pivot) {
  return pivot !== undefined && dragPath(state, level.width, start, end, pivot) ? pivot : undefined;
}

window.addEventListener('pointermove', event => {
  if (pointer?.id !== event.pointerId) return;
  const tile = document.elementFromPoint(event.clientX, event.clientY)?.closest('#board [data-cell]');
  const end = tile ? Number(tile.dataset.cell) : -1;
  if (end === pointer.end) return;
  pointer.end = end;
  clearDragPreview();
  board.children[pointer.start].classList.add('drag-path', 'drag-match');
  if (end === pointer.start) pointer.pivot = undefined;
  if (end < 0 || end === pointer.start) return;

  const state = states.at(-1);
  if (state.pivots?.includes(end)) pointer.pivot = end;
  const through = dragPivot(state, pointer.start, end, pointer.pivot);
  const path = legalPath(state, level.width, pointer.start, end, through);
  const preview = path || dragPath(state, level.width, pointer.start, end, through);
  for (const index of preview?.cells || []) board.children[index].classList.add('drag-path');
  if (!path) return;
  for (const index of path.cells) {
    if (state.cells[index]) board.children[index].classList.add('drag-match');
  }
  if (octagonLooks.includes(activeLook) && showDragConnector.checked) {
    positionLine(dragConnector, pointer.start, path.points[1], dragConnector.parentElement);
    if (path.points.length === 3) {
      const layer = dragConnector.parentElement;
      layer.append(...guideSegments(path.points.slice(1), 'cut-guide pivot-drag-segment', layer, colors[state.cells[pointer.start]]));
    }
    dragConnector.style.backgroundColor = colors[state.cells[pointer.start]];
    dragConnector.hidden = false;
  }
});

window.addEventListener('pointerup', event => {
  if (pointer?.id !== event.pointerId) return;
  const { start, pivot } = pointer;
  pointer = null;
  clearDragPreview();
  const tile = document.elementFromPoint(event.clientX, event.clientY)?.closest('#board [data-cell]');
  if (tile && !tile.disabled && Number(tile.dataset.cell) !== start) {
    suppressClick = true;
    const end = Number(tile.dataset.cell);
    choosePiece(end, start, dragPivot(states.at(-1), start, end, pivot));
  }
});
window.addEventListener('pointercancel', event => {
  if (pointer?.id !== event.pointerId) return;
  pointer = null;
  clearDragPreview();
});
window.addEventListener('blur', () => {
  pointer = null;
  clearDragPreview();
});

function showPicker() {
  const completed = levels.filter(puzzle => save.cleared.includes(puzzle.id)).length;
  get('completion').textContent = completed + ' of ' + levels.length + ' cleared';
  get('level-list').replaceChildren(...levels.map((entry, i) => {
    const button = document.createElement('button');
    const cleared = save.cleared.includes(entry.id);
    const hasBuds = entry.buds?.some(Boolean);
    button.textContent = (i + 1) + (hasBuds ? ' •' : '') + (cleared ? ' ✓' : '');
    button.setAttribute('aria-label', 'Puzzle ' + (i + 1) + (hasBuds ? ', buds' : '') + (cleared ? ', cleared' : ''));
    if (entry.id === save.id) button.setAttribute('aria-current', 'true');
    if (elementsShowcase) {
      const next = levels.findIndex(puzzle => !save.cleared.includes(puzzle.id));
      button.disabled = next !== -1 && i > next && !save.cleared.includes(entry.id);
    }
    button.onclick = () => { get('picker').close(); openLevel(entry, true); };
    return button;
  }));
  get('picker').showModal();
}

function home() {
  pointer = null;
  clearDragPreview();
  selected = null;
  assistedCuts = [];
  guides.replaceChildren();
  tapConnectors.replaceChildren();
  get('game').hidden = true;
  tick();
  persist();
  get('welcome').hidden = false;
  get('play').textContent = save.id ? 'Continue' : 'Play';
  get('play').focus();
}

theme.addEventListener('change', () => {
  pointer = null;
  clearDragPreview();
  activeLook = theme.value;
  applyLook();
  applyGridStyle();
  updatePieceSize();
  updateDragConnectorOption();
  if (playerLooks.includes(activeLook)) {
    try { localStorage.setItem(themeKey, activeLook); } catch {}
  }
  if (level && !get('game').hidden) render(get('message').textContent);
});
get('home').onclick = home;
get('help').onclick = () => { get('instructions').showModal(); tick(); };
get('instructions').addEventListener('close', tick);
get('result').addEventListener('close', tick);
get('result').addEventListener('cancel', event => { if (preparing) event.preventDefault(); });
if (campaign) {
  for (const event of ['blur','focus','pagehide']) window.addEventListener(event, () => { tick(); persist(); });
  document.addEventListener('visibilitychange', () => { tick(); persist(); });
  setInterval(() => {
    tick();
    if (activeClock && lastTick - lastCheckpoint >= 15000) { persist(); lastCheckpoint = lastTick; }
  }, 1000);
}
const codeDialog = get('board-code-dialog');
const codeStatus = get('board-code-status');
const shareCode = get('share-code');
const shareUrl = code => {
  const url = ['localhost', '127.0.0.1'].includes(location.hostname) && !sharedMode
    ? new URL('https://bomome.github.io/Bouquet_Workbench/')
    : new URL('./', location.href);
  url.searchParams.set('mode', 'shared');
  url.hash = 'board=' + code;
  return url.href;
};

get('board-code').onclick = () => {
  shareCode.value = '';
  codeStatus.textContent = '';
  try {
    if (level) shareCode.value = encodeBoard(level);
  } catch (error) {
    codeStatus.textContent = error.message;
  }
  get('share-board').hidden = !shareCode.value;
  codeDialog.showModal();
};

async function copyBoardText(value, message) {
  try {
    await navigator.clipboard.writeText(value);
    codeStatus.textContent = message;
  } catch {
    shareCode.focus();
    shareCode.select();
    codeStatus.textContent = 'Copy the selected text manually.';
    shareCode.value = value;
    shareCode.select();
  }
}

get('copy-board-code').onclick = () => copyBoardText(encodeBoard(level), 'Board code copied.');
get('copy-board-link').onclick = () => copyBoardText(shareUrl(encodeBoard(level)), 'Board link copied.');
get('open-board-code').onsubmit = event => {
  event.preventDefault();
  try {
    const input = get('paste-code').value.trim();
    const code = input.startsWith('http') ? new URLSearchParams(new URL(input).hash.slice(1)).get('board') : input;
    if (!code) throw Error('This link does not contain a board code.');
    decodeBoard(code);
    const local = new URL('./', location.href);
    local.searchParams.set('mode', 'shared');
    local.hash = 'board=' + code;
    if (sharedMode) {
      history.replaceState(null, '', local);
      codeDialog.close();
      openLevel(decodeBoard(code));
    } else location.assign(local);
  } catch (error) {
    codeStatus.textContent = error.message;
  }
};

get('levels').onclick = showPicker;
get('levels').disabled = true;
get('play').onclick = () => {
  const current = (campaign ? save.dda.board : null) || levels.find(entry => entry.id === save.id);
  if (elementsShowcase) {
    const next = levels.find(entry => !save.cleared.includes(entry.id)) || levels[0];
    openLevel(next, next.id === save.id);
  } else openLevel(current || levels[0], Boolean(current));
};
get('separate-quadrants').onchange = event => {
  if (level?.width !== compositeWidth) return;
  const separateQuadrants = event.target.checked;
  level = { ...level, separateQuadrants };
  states = states.map(state => ({ ...state, separateQuadrants }));
  selected = null;
  assistedCuts = [];
  render();
};
get('undo').onclick = () => {
  if (states.length < 2) return;
  logEffort('undos', 1, true);
  states.pop();
  save.moves.pop();
  assistedCuts = [];
  selected = null;
  persist();
  render('Move undone.');
};
get('restart').onclick = () => { logEffort('resets', 1, true); openLevel(level); };
get('assistant').onclick = () => {
  selected = null;
  assistedCuts = [];
  tick();
  activeClock = false;
  const plan = planAssistance(states, level.width, level.solution);
  tick();
  if (!plan?.route.length) {
    render('Assistant could not verify a clearing route. Try undoing a cut.');
    return;
  }
  const rewound = states.length - 1 - plan.index;
  logEffort(rewound ? 'rewinds' : 'hints');
  if (rewound) {
    states.length = plan.index + 1;
    save.moves.length = plan.index;
    traceAnimation?.cancel();
    persist();
  }
  assistedCuts = plan.route;
  render(rewound ? 'Rewound ' + rewound + (rewound === 1 ? ' cut.' : ' cuts.') : '');
};
get('replay').onclick = () => { get('result').close(); openLevel(level); };
get('next').onclick = () => {
  if (campaign) { advanceCampaign(); return; }
  get('result').close();
  if (lab) { loadLabBoard(); return; }
  const next = levels[levels.indexOf(level) + 1];
  if (next) openLevel(next);
  else showPicker();
};

function generateNext(candidates, seed, previous) {
  const worker = new Worker('./generation-worker.js?v=5', { type:'module' });
  return new Promise((resolve,reject) => {
    const timer = setTimeout(() => { worker.terminate(); reject(Error('Generation timed out. Try again.')); }, 8000);
    const finish = action => payload => { clearTimeout(timer); worker.terminate(); action(payload); };
    const done = finish(resolve), fail = finish(reject);
    worker.onmessage = ({data}) => data.board ? done(data.board) : fail(Error(data.error));
    worker.onerror = () => fail(Error('Could not start board generation. Try again.'));
    worker.postMessage({ candidates, seed, previous });
  });
}

async function advanceCampaign() {
  if (preparing) return;
  preparing = true;
  tick();
  const button = get('next');
  button.disabled = true;
  get('replay').disabled = true;
  const closeResult = get('result').querySelector('form button');
  closeResult.disabled = true;
  const detail = get('result-detail');
  try {
    const dda = save.dda;
    const node = dda.node + 1;
    let next = levels[node - 1];
    if (!next) {
      detail.textContent = 'Preparing the next puzzle…';
      const seed = Math.imul(dda.seed ^ node, 2654435761) >>> 0;
      const candidates = choose(dda, node, seed);
      if (candidates[0]?.element === 'lateral') {
        next = await campaignLateralBoard(candidates[0], seed, node).catch(() => null);
      }
      next ||= await generateNext(candidates, seed, dda.fingerprints);
      dda.fingerprints = [...dda.fingerprints,next.fingerprint].slice(-32);
    }
    dda.node = node;
    dda.board = next.role ? next : null;
    get('result').close();
    openLevel(next);
  } catch (error) {
    detail.textContent = error.message;
    // Keep the complete board pinned so Next can be retried safely.
    if (!get('result').open) get('result').showModal();
  } finally {
    preparing = false;
    button.disabled = false;
    get('replay').disabled = false;
    closeResult.disabled = false;
    tick();
  }
}

async function campaignLateralBoard(candidate, seed, node) {
  const { width, types, role, family } = candidate;
  for (let attempt = 0; attempt < 3; attempt++) {
    const boardSeed = (seed + attempt * 214013) % 999999 + 1;
    const result = await generateMg({
      method:'Manual', seed:boardSeed, node, sameTypeCycle:true,
      manual:{ seedBias:.75, chainOrientationBias:.75, chainGroupCountBias:.5,
        minimumGroups:4, minimumTypes:types, maximumTypes:types, chainStage:3,
        embeddedPivot:true, embeddedPivotMaximum:1 },
      tuning:{ boardSize:width, constructionNodes:60000, timeBudgetMilliseconds:1800 },
    });
    if (!result?.certified || !result.pivots?.length) continue;
    const board = { id:result.id, fingerprint:result.id, width, role, family, cells:result.cells,
      pivots:result.pivots, requiredPivots:result.pivots, pivotMode:'lateral',
      solution:result.solution.map(({start,end}) => [start,end]),
      tip:'Clear the blocker to use the + Pivot in a bent cut.' };
    try { encodeBoard(board); return board; } catch { /* Try another certified candidate. */ }
  }
  return null;
}

const glassDemo = {
  id: 'glass-demo-1', width: 4,
  cells: [0, 1, 0, 0, 4, 0, 4, 0, 0, 1, 3, 3, 4, 0, 4, 0],
  glass: Array.from({ length: 16 }, (_, index) => Number(index === 5)),
  solution: [[1, 9], [10, 11], [6, 14], [4, 12]],
  tip: 'Glass lets one cut pass through. Once cracked, it blocks future cuts.',
};

const trellisDemo = {
  id: 'trellis-demo-1', width: 4,
  cells: [0, 1, 0, 0, 4, 0, 4, 0, 0, 1, 0, 0, 4, 0, 4, 0],
  trellis: Array.from({ length: 16 }, (_, index) => index === 5 ? 5 : 0),
  solution: [[4, 6], [1, 9], [12, 14]],
  tip: 'Cut across the horizontal trellis to open the blue column. Each crossing turns the slot.',
};

const lateralTrialCells = [1,0,0,4, 3,3,0,3, 1,0,4,0, 1,0,0,0];
const lateralTrials = {
  early: { label: 'Open bend', pivots: [2], solution: [[3,10],[4,7],[0,12]] },
  delayed: { label: 'Blocked bend', pivots: [11], solution: [[4,7],[0,12],[3,10]] },
  none: { label: 'No Pivot control', pivots: [], solution: [],
    tip: 'Control board. Compare the available cuts with either Pivot placement.' },
};

const mgStages = ['Off · Fillers only','Seed','2A · Unique types','2B · Repeats'];

let browserMg;
let mgWorker;
async function generateMg(request) {
  browserMg ??= fetch('./mg-runtime/_framework/dotnet.js', { method:'HEAD' })
    .then(response => response.ok);
  if (await browserMg) {
    const worker = mgWorker ??= new Worker('./mg-worker.js?v=1', { type:'module' });
    return new Promise((resolve, reject) => {
      const finish = (callback, value) => {
        clearTimeout(timeout);
        if (callback === reject) {
          worker.terminate();
          mgWorker = null;
        }
        callback(value);
      };
      const timeout = setTimeout(() => finish(reject, Error('MG generation timed out.')), 75000);
      worker.onmessage = ({ data }) => data.error ? finish(reject, Error(data.error)) : finish(resolve, data);
      worker.onerror = () => finish(reject, Error('Could not load the browser MG generator.'));
      worker.postMessage(request);
    });
  }
  const response = await fetch('../../api/generate', {
    method:'POST', headers:{'Content-Type':'application/json'}, body:JSON.stringify(request),
    signal:AbortSignal.timeout(65000),
  });
  const result = await response.json().catch(() => null);
  if (!response.ok) throw Error(result?.error || 'Could not reach the MG generator.');
  return result;
}

async function loadQuadBoard(seed, seedInput, manual) {
  const status = get('lab-status');
  const button = get('lab-load');
  const fullOnly = get('mg-full').checked;
  const maxSeed = Number(seedInput.max);
  preparing = true;
  button.disabled = true;
  try {
    const boards = [];
    for (let quadrant = 0; quadrant < 4; quadrant++) {
      for (let attempt = 0; attempt < (fullOnly ? 50 : 12); attempt++) {
        const quadSeed = (seed - 1 + quadrant * 104729 + attempt) % maxSeed + 1;
        status.textContent = 'Generating quadrant ' + (quadrant + 1) + ' of 4 · seed ' + quadSeed + '…';
        const result = await generateMg({
          method:'Manual', seed:quadSeed, node:1, sameTypeCycle:true, manual,
          tuning:{boardSize:quadrantWidth,constructionNodes:200000,timeBudgetMilliseconds:60000},
        });
        if (!result?.certified || !result.cells?.some(Boolean) || (fullOnly && result.cells.includes(0))) continue;
        boards.push({ id:result.id, cells:result.cells, solution:result.solution.map(({start,end})=>[start,end]) });
        break;
      }
      if (boards.length !== quadrant + 1) throw Error('No compatible board for quadrant ' + (quadrant + 1) + '. Try another seed.');
    }
    const next = combineQuadrants(boards);
    openLevel(next);
    status.textContent = '10×10 · seed ' + seed + ' · ' + next.cells.filter(Boolean).length + '/100 cells';
    if (get('lab-advance').checked) seedInput.value = seed % maxSeed + 1;
  } catch (error) {
    status.textContent = error.message;
  } finally {
    preparing = false;
    button.disabled = false;
  }
}

async function loadMgBoard(width, seed, seedInput) {
  const typesInput = get('lab-types');
  if (!typesInput.reportValidity() || !typesInput.value) return;
  const status = get('lab-status');
  const button = get('lab-load');
  const manual = {
    seedBias: Number(get('mg-seed-bias').value) / 100,
    chainOrientationBias: Number(get('mg-chain-bias').value) / 100,
    chainGroupCountBias: Number(get('mg-group-bias').value) / 100,
    minimumGroups: Math.min(width - 1, 4), minimumTypes: Number(typesInput.value), maximumTypes: Number(typesInput.value),
    chainStage: Number(get('mg-stage').value),
    islandsEnabled: get('mg-islands').checked, finalCellsEnabled: get('mg-final').checked,
    pocketsEnabled: get('mg-pockets').checked,
  };
  if (width === compositeWidth) return loadQuadBoard(seed, seedInput, manual);
  manual.embeddedPivot = get('lab-pivots-lateral').checked;
  if (manual.embeddedPivot && manual.chainStage < 2) {
    status.textContent = 'Embedded blocked bend requires chain stage 2A or 2B.';
    return;
  }
  if (manual.embeddedPivot && (width === 3 || manual.chainStage === 2) && manual.minimumTypes < 3) {
    status.textContent = 'Use at least three types for an embedded bend on 3×3 or in stage 2A.';
    return;
  }
  const fullOnly = get('mg-full').checked;
  const budCount = get('lab-buds').checked ? Number(get('lab-bud-count').value) : 0;
  const elementCount = name => get('lab-' + name).checked ? Number(get('lab-' + name + '-count').value) : 0;
  const rainbowCount = elementCount('rainbows');
  const lateralPivots = manual.embeddedPivot;
  const pivotMaximum = lateralPivots ? Number(get('lab-pivots-count').value) : 0;
  const emptyPivotsOnly = pivotMaximum > 0 && get('lab-empty-pivots').checked;
  if (lateralPivots) {
    manual.embeddedPivotMaximum = pivotMaximum;
    manual.emptyEmbeddedPivots = emptyPivotsOnly;
  }
  const glassMaximum = elementCount('glass');
  const trellisMaximum = elementCount('trellis');
  if (fullOnly && emptyPivotsOnly) {
    status.textContent = 'Empty Pivot cells require open spaces. Turn off 100% fill only or allow occupied Pivot cells.';
    return;
  }
  const advance = get('lab-advance').checked;
  const attempts = fullOnly ? 50 : manual.embeddedPivot ? (advance ? 32 : pivotMaximum) : advance && (budCount || rainbowCount || glassMaximum || trellisMaximum) ? 20 : 1;
  preparing = true;
  button.disabled = true;
  try {
    for (let index = 0; index < attempts; index++) {
      const seedOffset = advance || fullOnly ? index : 0;
      const actualSeed = (seed - 1 + seedOffset) % Number(seedInput.max) + 1;
      if (manual.embeddedPivot) {
        const triesPerCap = Math.max(1, Math.floor(attempts / (pivotMaximum + 1)));
        manual.embeddedPivotMaximum = Math.max(1, pivotMaximum - Math.floor(index / triesPerCap));
      }
      status.textContent = 'Generating MG seed ' + actualSeed + '…';
      const request = {method:'Manual',seed:actualSeed,node:1,sameTypeCycle:true,manual,
        tuning:{boardSize:width,constructionNodes:200000,timeBudgetMilliseconds:60000}};
      const result = await generateMg(request);
      if (!result?.certified || !Array.isArray(result.cells) || !result.cells.some(Boolean)) {
        if (attempts > 1) continue;
        throw Error(result?.diagnostic || 'MG could not verify a board for these settings.');
      }
      const occupied = result.cells.filter(Boolean);
      if (fullOnly && occupied.length !== width * width) continue;
      const base = { id:result.id, width, cells:result.cells,
        solution:result.solution.map(({start,end})=>[start,end]), pivots:result.pivots ?? undefined, pivotMode:result.pivotMode ?? undefined, requiredPivots:result.pivots ?? undefined };
      const embeddedCount = base.requiredPivots?.length || 0;
      const withBuds = addLinkedBuds(base,budCount);
      if (!withBuds && attempts > 1) continue;
      if (!withBuds) throw Error('Linked buds did not fit this seed. Try another seed or fewer buds.');
      const withLabElements = addLabElements(withBuds, rainbowCount, 0, actualSeed);
      if (!withLabElements && attempts > 1) continue;
      if (!withLabElements) throw Error('Could not place these elements while preserving a clearing solution.');
      const withGlass = addGlassTiles(withLabElements, glassMaximum, actualSeed);
      if (!withGlass) {
        if (attempts > 1) continue;
        throw Error('No crossing can hold Glass while preserving the solution for this seed. Try another seed.');
      }
      const next = addTrellises(withGlass, trellisMaximum, actualSeed);
      if (!next) {
        if (attempts > 1) continue;
        throw Error('No Turning Trellis placement kept the solution for this seed. Try another seed.');
      }
      const trellisCount = next.trellis?.filter(Boolean).length || 0;
      if (trellisCount) next.id += '-trellis-' + trellisCount;
      if (manual.embeddedPivot) {
        const initial = { ...next, buds: next.buds || next.cells.map(() => 0) };
        const bends = result.solution.filter(move => move.pivot != null);
        const needsOverlayProof = budCount || rainbowCount || glassMaximum || trellisMaximum;
        const lostDependency = bends.some(bend => {
          if (legalPath(initial, width, bend.start, bend.end)) return true;
          if (!needsOverlayProof) return false;
          const withoutPivot = { ...initial, pivots: initial.pivots.filter(cell => cell !== bend.pivot) };
          const alternative = findRoute(withoutPivot, width, [], performance.now() + 500, 100000);
          return alternative.route || alternative.limited;
        });
        let final = initial;
        for (const move of next.solution) {
          final = cut(final, width, ...move);
          if (!final) break;
        }
        if (lostDependency || !final || final.cells.some(Boolean) || final.buds.some(Boolean)) {
          if (attempts > 1) continue;
          throw Error('This seed did not preserve all required blocked bends.');
        }
      }
      const glassCount = next.glass?.filter(Boolean).length || 0;
      if (glassCount) next.id += '-glass-' + glassCount;
      if (budCount) next.id += '-buds-' + budCount;
      if (rainbowCount) next.id += '-rainbows-' + rainbowCount;
      const filledCells = next.cells.filter(Boolean);
      openLevel(next);
      status.textContent = width + '×' + width + ' · seed ' + actualSeed + ' · ' +
        mgStages[manual.chainStage] + ' · ' + (filledCells.length + glassCount + trellisCount) + '/' + base.cells.length +
        ' cells · ' + new Set(filledCells).size + ' types · ' + budCount + ' buds' + (rainbowCount ? ' · ' + rainbowCount + ' rainbows' : '') + (glassCount ? ' · ' + glassCount + ' glass tiles' : '') + (trellisCount ? ' · ' + trellisCount + ' trellises' : '') + (manual.embeddedPivot ? ' · ' + embeddedCount + '/' + pivotMaximum + ' required Lateral Pivot' + (embeddedCount === 1 ? '' : 's') : '');
      if (advance) seedInput.value = actualSeed % Number(seedInput.max) + 1;
      return;
    }
    status.textContent = manual.embeddedPivot
      ? 'No certified blocked bend found after ' + attempts + ' attempts with these settings.'
      : budCount || rainbowCount || glassMaximum || trellisMaximum
      ? 'No verified board with the selected elements after ' + attempts + ' attempts.'
      : 'No fully filled board in 50 seeds with these settings.';
  } catch (error) {
    status.textContent = error.message;
  } finally {
    preparing = false;
    button.disabled = false;
  }
}

async function loadLabBoard() {
  if (preparing) return;
  const seedInput = get('lab-seed');
  if (!seedInput.reportValidity() || !seedInput.value) return;
  const seed = Number(seedInput.value);
  const width = Number(get('lab-size').value);
  if (mgLab) return loadMgBoard(width,seed,seedInput);
  const variant = get('lab-variant').value;
  const pool = levels.filter(board => board.width === width && board.variant === variant);
  if (!pool.length) {
    get('lab-status').textContent = 'No boards available for these settings.';
    return;
  }
  const index = (seed - 1) % pool.length;
  get('lab-status').textContent = width + '×' + width + ' · seed ' + seed + ' · board ' + (index + 1) + ' of ' + pool.length;
  openLevel(pool[index]);
  if (get('lab-advance').checked) seedInput.value = seed === Number(seedInput.max) ? 1 : seed + 1;
}

try {
  const response = mgLab || sharedMode ? null : await fetch(elementsShowcase ? './element-showcase.json?v=3' : splitLab ? './split-lab-boards.json?v=1' : campaign ? './campaign-tutorials.json?v=3' : './levels.json?v=42');
  if (response && !response.ok) throw Error('Level file unavailable');
  if (response) levels = await response.json();
  get('elements-showcase-link').hidden = elementsShowcase || lab || sharedMode;
  if (elementsShowcase) {
    get('welcome-title').textContent = 'Elements Showcase';
    get('welcome-description').textContent = 'Learn the core cuts, then unlock five game elements one at a time.';
    get('showcase-home').hidden = false;
  }
  if (campaign) {
    get('levels').hidden = true;
    get('showcase-link').hidden = false;
    get('generator-link').hidden = false;
  }
  if (mgLab) {
    get('lab-heading').textContent = 'MG Stage Lab';
    get('lab-elements').hidden = false;
    for (const [name, option] of [['buds', 'bud'], ['rainbows', 'rainbows'], ['glass', 'glass'], ['trellis', 'trellis']]) {
      const toggle = get('lab-' + name);
      const updateCount = () => { get('lab-' + option + '-count-option').hidden = !toggle.checked; };
      toggle.addEventListener('change', updateCount);
      updateCount();
    }
    const lateralPivot = get('lab-pivots-lateral');
    const updatePivotCount = () => {
      get('lab-pivots-count-option').hidden = !lateralPivot.checked;
    };
    lateralPivot.addEventListener('change', updatePivotCount);
    updatePivotCount();
    get('lab-set-option').hidden = true;
    get('lab-load').textContent = 'Generate board';
  }
  if (mgLab) {
    for (const option of document.querySelectorAll('.mg-option')) option.hidden = false;
    const size = get('lab-size');
    const types = get('lab-types');
    size.add(new Option('10×10', compositeWidth));
    for (const width of [4, 3]) size.prepend(new Option(width + '×' + width, width));
    const embeddedPivot = get('lab-pivots-lateral');
    const updateSize = () => {
      const width = Number(size.value);
      get('lab-elements').hidden = width === compositeWidth;
      types.max = width < 5 ? width : 8;
      if (Number(types.value) > Number(types.max)) types.value = width - 1;
      if (width === 3 && embeddedPivot.checked) types.value = 3;
    };
    size.addEventListener('change', updateSize);
    embeddedPivot.addEventListener('change', updateSize);
    for (const [id, puzzle, label] of [
      ['glass-demo', glassDemo, 'Glass Tile'],
      ['trellis-demo', trellisDemo, 'Turning Trellis'],
    ]) {
      const button = get(id);
      button.hidden = false;
      button.onclick = () => {
        if (preparing) return;
        openLevel(puzzle);
        get('lab-status').textContent = '4×4 · ' + label + ' demo';
      };
    }
    get('lateral-trial').hidden = false;
    get('lateral-trial-load').onclick = () => {
      if (preparing) return;
      const variant = get('lateral-trial-variant').value;
      const { label, ...trial } = lateralTrials[variant];
      openLevel({
        ...trial, id: 'lateral-pivot-' + variant, width: 4, cells: lateralTrialCells,
        ...(trial.pivots.length ? { pivotMode: 'lateral' } : {}),
      });
      get('lab-status').textContent = '4×4 · Lateral Pivot test · ' + label;
    };
    get('lab-seed').value = 20001;
    for (const id of ['mg-stage','mg-seed-bias','mg-chain-bias','mg-group-bias']) {
      const input = get(id);
      const update = () => { get(id+'-value').value = id === 'mg-stage' ? mgStages[input.value] : input.value + '%'; };
      input.addEventListener('input',update);
      update();
    }
  }
  if (lab) {
    get('split-lab').hidden = false;
    get('lab-load').disabled = false;
    get('lab-load').onclick = loadLabBoard;
    get('levels').hidden = true;
    get('home').onclick = () => location.assign('./');
  }
  get('play').textContent = (campaign && save.dda.board) || levels.some(entry => entry.id === save.id) ? 'Continue' : 'Play';
  get('play').disabled = false;
  get('levels').disabled = false;
  if (sharedMode) {
    get('welcome').hidden = true;
    get('levels').hidden = true;
    get('home').onclick = () => location.assign('./');
    try {
      const code = new URLSearchParams(location.hash.slice(1)).get('board');
      if (!code) throw Error('Paste a board code to play.');
      openLevel(decodeBoard(code));
    } catch (error) {
      get('board-code').click();
      codeStatus.textContent = error.message;
    }
  } else if (mgLab) get('welcome').hidden = true;
  else if (lab) await loadLabBoard();
  else if (previewLooks.includes(look)) openLevel(levels[8]);
} catch {
  get('load-status').textContent = 'The puzzles could not load. Refresh to try again.';
}
