import { cut, legalTargets, planAssistance } from './rules.js?v=25';

const look = new URLSearchParams(location.search).get('look');
const previewLooks = ['paper', 'tracks', 'wells', 'night', 'graphite', 'octagons', 'faceted'];
const playerLooks = ['night', 'buttons', 'graphite', 'octagons', 'faceted'];
const octagonLooks = ['octagons', 'faceted'];
const themeKey = 'bloomline.theme.v1';
let savedLook;
try { savedLook = localStorage.getItem(themeKey); } catch {}
let activeLook = previewLooks.includes(look) ? look : playerLooks.includes(savedLook) ? savedLook : 'night';

const get = id => document.getElementById(id);
const board = get('board');
const guides = get('guides');
const tapConnectors = get('tap-connectors');
const reducedMotion = matchMedia('(prefers-reduced-motion: reduce)');
const storageKey = previewLooks.includes(look) ? 'bloomline.look-preview.v1' : 'bloomline.progress.v1';
const palettes = {
  night: ['', '#5c86f1', '#a36bdf', '#f5c94f', '#ed6264', '#66ad59', '#f4a1cf', '#42d4ca', '#f0ebe3'],
  buttons: ['', '#437de0', '#a668de', '#f6c329', '#ed484d', '#26ad67', '#eb72b1', '#22b9c4', '#f08c31'],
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
  const lastColor = ['buttons', ...octagonLooks].includes(activeLook) ? 'orange' : activeLook === 'night' ? 'ivory' : 'olive';
  const swatchNames = activeLook === 'graphite' ? graphiteShades : [...colorNames, lastColor];
  const usesButtonShapes = activeLook === 'buttons' || activeLook === 'graphite';
  pieceNames = swatchNames.map((name, type) =>
    name ? name + ' ' + (usesButtonShapes ? buttonShapes[type] : octagonLooks.includes(activeLook) ? 'octagon' : 'circle') : '');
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

const gridLines = get('grid-lines');
const gridKey = 'bloomline.grid-lines.v1';
try { gridLines.checked = localStorage.getItem(gridKey) !== 'off'; } catch {}
function applyGridVisibility() {
  document.documentElement.dataset.grid = gridLines.checked ? 'on' : 'off';
}
applyGridVisibility();
gridLines.addEventListener('change', () => {
  applyGridVisibility();
  try { localStorage.setItem(gridKey, document.documentElement.dataset.grid); } catch {}
});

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
  const defaults = { night: 66, buttons: 70, graphite: 66, octagons: 70, faceted: 70, paper: 62, tracks: 59, wells: 62 };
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
  const left = state.cells.filter(Boolean).length + state.buds.filter(Boolean).length;
  const number = levels.indexOf(level) + 1;
  get('level-number').textContent = 'Level ' + number;
  get('bud-colors-option').hidden = !level.buds?.some(Boolean);
  get('remaining').textContent = left + ' left';
  get('message').textContent = message || (states.length === 1 && selected === null && !hint ? level.tip?.replaceAll('spheres', 'pieces').replaceAll('sphere', 'piece') : '') || '';
  get('assistant').disabled = left === 0;
  get('undo').disabled = states.length < 2;
  get('restart').disabled = states.length < 2 && selected === null;
  board.style.setProperty('--width', level.width);
  board.replaceChildren(...state.cells.map((type, index) => {
    const tile = document.createElement('button');
    tile.className = type ? 'tile' : 'tile empty';
    if (targets.includes(index)) tile.classList.add('guide-target');
    if (hint?.includes(index)) tile.classList.add('hint');
    tile.disabled = !type;
    tile.dataset.cell = index;
    tile.setAttribute('aria-pressed', String(index === selected));
    tile.setAttribute('aria-label', 'Row ' + (Math.floor(index / level.width) + 1) +
      ', column ' + (index % level.width + 1) + ', ' + (pieceNames[type] || 'empty') +
      (state.buds[index] ? (showBudColors.checked ? ', bud reveals ' + pieceNames[state.buds[index]] : ', hidden bud') : '') +
      (targets.includes(index) ? ', legal cut target' : '') +
      (hint?.includes(index) ? ', Assistant target' : ''));
    if (type) {
      tile.style.setProperty('--piece', colors[type]);
      const shape = document.createElement('span');
      shape.className = 'shape';
      shape.dataset.primitive = buttonShapes[type].replace(' ', '-');
      shape.setAttribute('aria-hidden', 'true');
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
  const moves = resume && save.id === next.id ? [...save.moves] : [];
  level = next;
  states = [{ cells: next.cells, buds: next.buds || next.cells.map(() => 0) }];
  selected = pointer = null;
  dragConnector.hidden = true;
  assistedCuts = [];
  traceAnimation?.cancel();
  save.id = next.id;
  save.moves = [];
  for (const move of moves) {
    if (!Array.isArray(move) || move.length !== 2 || !move.every(i => Number.isInteger(i) && i >= 0 && i < next.cells.length)) break;
    const after = cut(states.at(-1), level.width, ...move);
    if (!after) break;
    states.push(after);
    save.moves.push(move);
  }
  persist();
  get('welcome').hidden = true;
  get('game').hidden = false;
  render();
  get('level-number').focus();
  if (!states.at(-1).cells.some(Boolean)) showResult();
}

function showResult() {
  if (!save.cleared.includes(level.id)) save.cleared.push(level.id);
  persist();
  const complete = levels.every(puzzle => save.cleared.includes(puzzle.id));
  get('result-title').textContent = complete ? 'Garden cleared' : 'Puzzle cleared';
  get('result-detail').textContent = save.moves.length + (save.moves.length === 1 ? ' cut' : ' cuts') +
    (complete ? ' · Every puzzle complete' : '');
  get('next').textContent = levels.indexOf(level) + 1 === levels.length ? 'Puzzles' : 'Next puzzle';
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

function drawGuides(targets) {
  const usePieceColor = octagonLooks.includes(activeLook) && showDragConnector.checked;
  const targetLayer = usePieceColor ? tapConnectors : guides;
  const targetLines = targets.map(end => {
    const line = document.createElement('span');
    line.className = 'cut-guide';
    if (usePieceColor) line.style.backgroundColor = colors[states.at(-1).cells[selected]];
    positionLine(line, selected, end, targetLayer);
    return line;
  });
  tapConnectors.replaceChildren(...(usePieceColor ? targetLines : []));
  const lines = usePieceColor ? [] : targetLines;
  if (assistedCuts.length) {
    const [start, end] = assistedCuts[0];
    const line = document.createElement('span');
    line.className = 'cut-guide assistant-guide';
    positionLine(line, start, end, guides);
    lines.push(line);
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
    if (!type || type === after.cells[index]) return;
    const tile = board.children[index];
    const ghost = document.createElement('span');
    ghost.className = 'shape collected-piece';
    ghost.dataset.primitive = buttonShapes[type].replace(' ', '-');
    ghost.setAttribute('aria-hidden', 'true');
    ghost.style.setProperty('--piece', colors[type]);
    ghost.style.setProperty('--collect-delay', Math.min(collected++ * 17, 65) + 'ms');
    ghost.addEventListener('animationend', () => ghost.remove(), { once: true });
    ghost.addEventListener('animationcancel', () => ghost.remove(), { once: true });
    tile.append(ghost);
    if (after.cells[index]) tile.classList.add('bloomed');
  });
  get('remaining').animate([{ opacity: .62 }, { opacity: 1 }], 180);
}

function choose(end, start = selected) {
  const state = states.at(-1);
  if (!state?.cells[end]) return;
  if (start === null || start === end) {
    selected = start === end ? null : end;
    render('', end);
    board.children[end].classList.add('tap-feedback');
    return;
  }
  const after = cut(state, level.width, start, end);
  trace(start, end, Boolean(after));
  selected = null;
  if (!after) {
    render('That cut needs matching ends and a clear line.', end);
    board.children[start].classList.add('cut-rejected');
    board.children[end].classList.add('cut-rejected');
    return;
  }
  const hint = assistedCuts[0];
  const expected = hint && cut(state, level.width, ...hint);
  if (expected && after.cells.every((type, i) => type === expected.cells[i] && after.buds[i] === expected.buds[i])) {
    assistedCuts.shift();
  } else {
    assistedCuts = [];
  }
  states.push(after);
  save.moves.push([start, end]);
  persist();
  const opened = state.buds.filter(Boolean).length - after.buds.filter(Boolean).length;
  const cleared = !after.cells.some(Boolean);
  render(cleared ? 'Puzzle cleared.' : opened ? (opened === 1 ? 'A bud opened.' : 'Buds opened.') : '', end);
  playCollectFeedback(state, after);
  if (cleared) showResult();
}

board.addEventListener('click', event => {
  if (suppressClick && event.detail !== 0) return;
  const tile = event.target.closest('[data-cell]');
  if (tile) choose(Number(tile.dataset.cell));
});
board.addEventListener('pointerdown', event => {
  const tile = event.target.closest('[data-cell]');
  if (event.isPrimary && event.button === 0 && tile && !tile.disabled) {
    suppressClick = false;
    const start = Number(tile.dataset.cell);
    pointer = { id: event.pointerId, start, end: start };
  }
});
function clearDragPreview() {
  dragConnector.hidden = true;
  for (const tile of board.querySelectorAll('.drag-match')) tile.classList.remove('drag-match');
}

window.addEventListener('pointermove', event => {
  if (pointer?.id !== event.pointerId) return;
  const tile = document.elementFromPoint(event.clientX, event.clientY)?.closest('#board [data-cell]');
  const end = tile ? Number(tile.dataset.cell) : -1;
  if (end === pointer.end) return;
  pointer.end = end;
  clearDragPreview();
  if (end < 0 || end === pointer.start) return;

  const state = states.at(-1);
  const preview = cut(state, level.width, pointer.start, end);
  if (!preview) return;
  state.cells.forEach((type, index) => {
    if (type !== preview.cells[index] || state.buds[index] !== preview.buds[index]) {
      board.children[index].classList.add('drag-match');
    }
  });
  if (octagonLooks.includes(activeLook) && showDragConnector.checked) {
    positionLine(dragConnector, pointer.start, end, dragConnector.parentElement);
    dragConnector.style.backgroundColor = colors[state.cells[pointer.start]];
    dragConnector.hidden = false;
  }
});

window.addEventListener('pointerup', event => {
  if (pointer?.id !== event.pointerId) return;
  const { start } = pointer;
  pointer = null;
  clearDragPreview();
  const tile = document.elementFromPoint(event.clientX, event.clientY)?.closest('#board [data-cell]');
  if (tile && !tile.disabled && Number(tile.dataset.cell) !== start) {
    suppressClick = true;
    choose(Number(tile.dataset.cell), start);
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
  get('welcome').hidden = false;
  get('play').textContent = save.id ? 'Continue' : 'Play';
  get('play').focus();
}

theme.addEventListener('change', () => {
  pointer = null;
  clearDragPreview();
  activeLook = theme.value;
  applyLook();
  updatePieceSize();
  updateDragConnectorOption();
  if (playerLooks.includes(activeLook)) {
    try { localStorage.setItem(themeKey, activeLook); } catch {}
  }
  if (level && !get('game').hidden) render(get('message').textContent);
});
get('home').onclick = home;
get('help').onclick = () => get('instructions').showModal();
get('levels').onclick = showPicker;
get('levels').disabled = true;
get('play').onclick = () => {
  const current = levels.find(entry => entry.id === save.id);
  openLevel(current || levels[0], Boolean(current));
};
get('undo').onclick = () => {
  if (states.length < 2) return;
  states.pop();
  save.moves.pop();
  assistedCuts = [];
  selected = null;
  persist();
  render('Move undone.');
};
get('restart').onclick = () => openLevel(level);
get('assistant').onclick = () => {
  selected = null;
  assistedCuts = [];
  const plan = planAssistance(states, level.width, level.solution);
  if (!plan?.route.length) {
    render('Assistant could not verify a clearing route. Try undoing a cut.');
    return;
  }
  const rewound = states.length - 1 - plan.index;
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
  get('result').close();
  const next = levels[levels.indexOf(level) + 1];
  if (next) openLevel(next);
  else showPicker();
};

try {
  const response = await fetch('./levels.json?v=42');
  if (!response.ok) throw Error('Level file unavailable');
  levels = await response.json();
  get('play').textContent = levels.some(entry => entry.id === save.id) ? 'Continue' : 'Play';
  get('play').disabled = false;
  get('levels').disabled = false;
  if (previewLooks.includes(look)) openLevel(levels[8]);
} catch {
  get('load-status').textContent = 'The puzzles could not load. Refresh to try again.';
}
