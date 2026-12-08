import { cut } from './rules.js?v=98';

// BL1 is a snapshot, independent of generator seeds, settings, and board IDs.
// Keep decoding BL1 when introducing new formats or mechanics.
const prefixes = new Set(['BL1.', 'BL2.', 'BL3.', 'BL4.', 'BL5.', 'BL6.', 'BL7.']);
const maxLength = 4096;
const fields = new Set(['width', 'cells', 'solution', 'buds', 'rainbows', 'pivots', 'glass', 'trellis', 'pivotMode', 'requiredPivot', 'requiredPivots', 'separateQuadrants']);

export function encodeBoard(board) {
  const snapshot = {};
  for (const key of fields) {
    if (board[key] !== undefined) snapshot[key] = board[key];
  }
  const prefix = board.width === 10 ? 'BL6.' : board.trellis?.some(value => value >= 5) ? 'BL7.' : board.requiredPivots?.length ? 'BL5.' : board.requiredPivot !== undefined ? 'BL4.' : board.pivotMode ? 'BL3.' : board.trellis?.some(Boolean) ? 'BL2.' : 'BL1.';
  if (prefix === 'BL1.') delete snapshot.trellis;
  const code = prefix + btoa(JSON.stringify(snapshot)).replaceAll('+', '-').replaceAll('/', '_').replace(/=+$/, '');
  decodeBoard(code);
  return code;
}

export function decodeBoard(input) {
  const code = input.trim();
  const prefix = code.slice(0, 4);
  if (!prefixes.has(prefix)) throw Error('This board code version is unsupported.');
  if (code.length > maxLength || !/^BL[1234567]\.[A-Za-z0-9_-]+$/.test(code)) throw Error('Invalid board code.');

  const bad = () => { throw Error('Invalid or unsupported board data.'); };
  let board;
  try {
    board = JSON.parse(atob(code.slice(prefix.length).replaceAll('-', '+').replaceAll('_', '/')));
  } catch {
    bad();
  }
  if (!board || Object.keys(board).some(key => !fields.has(key))) bad();
  const { width, cells, solution, buds, rainbows, pivots, glass, trellis, pivotMode, requiredPivot, requiredPivots } = board;
  if (prefix === 'BL6.') {
    if (width !== 10 || Object.keys(board).some(key => !['width', 'cells', 'solution', 'separateQuadrants'].includes(key))) bad();
  } else if (!Number.isInteger(width) || width < 3 || width > 7) bad();
  if (board.separateQuadrants !== undefined && (prefix !== 'BL6.' || typeof board.separateQuadrants !== 'boolean')) bad();
  const length = width * width;
  const inRange = (value, max) => Number.isInteger(value) && value >= 0 && value <= max;
  const grid = (array, valid) => Array.isArray(array) && array.length === length && array.every(valid);
  const index = value => inRange(value, length - 1);
  if (!grid(cells, value => inRange(value, 8)) || !cells.some(Boolean)) bad();
  if (buds !== undefined && !grid(buds, (value, cell) => inRange(value, 8) && (!value || cells[cell]))) bad();
  if (rainbows !== undefined && !grid(rainbows, (value, cell) => typeof value === 'boolean' && (!value || cells[cell]))) bad();
  if (pivots !== undefined && (!Array.isArray(pivots) || pivots.length > length ||
      !pivots.every(index) || new Set(pivots).size !== pivots.length)) bad();
  if (glass !== undefined && !grid(glass, (value, cell) => inRange(value, 1) && (!value || !cells[cell]))) bad();
  if (trellis !== undefined && (prefix === 'BL1.' ||
      !grid(trellis, (value, cell) => (inRange(value, 2) || prefix === 'BL7.' && [5, 6].includes(value)) && (!value || (!cells[cell] && !glass?.[cell]))))) bad();
  if (pivotMode !== undefined && (!['BL3.', 'BL4.', 'BL5.', 'BL7.'].includes(prefix) || !pivots?.length ||
      !['lateral', 'diagonal'].includes(pivotMode))) bad();
  if (requiredPivot !== undefined && (!['BL4.', 'BL7.'].includes(prefix) || !index(requiredPivot) ||
      !pivots?.includes(requiredPivot))) bad();
  if (requiredPivots !== undefined && (!['BL5.', 'BL7.'].includes(prefix) || !Array.isArray(requiredPivots) ||
      !requiredPivots.length || new Set(requiredPivots).size !== requiredPivots.length ||
      !requiredPivots.every(cell => index(cell) && pivots?.includes(cell)))) bad();
  if (!Array.isArray(solution) || !solution.length || solution.length > length ||
      !solution.every(move => Array.isArray(move) && move.length === 2 && move.every(index))) bad();

  let state = { ...board, buds: buds || cells.map(() => 0) };
  for (const move of solution) {
    state = cut(state, width, ...move);
    if (!state) bad();
  }
  if (state.cells.some(Boolean) || state.buds.some(Boolean)) bad();
  return { ...board, id: code };
}
