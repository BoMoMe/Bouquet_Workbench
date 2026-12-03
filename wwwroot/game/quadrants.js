export const quadrantWidth = 5;
export const compositeWidth = quadrantWidth * 2;

export function quadrantOf(index) {
  const row = Math.floor(index / compositeWidth);
  const column = index % compositeWidth;
  return Math.floor(row / quadrantWidth) * 2 + Math.floor(column / quadrantWidth);
}

export function compositeCell(quadrant, cell) {
  const row = Math.floor(cell / quadrantWidth) + Math.floor(quadrant / 2) * quadrantWidth;
  const column = cell % quadrantWidth + quadrant % 2 * quadrantWidth;
  return row * compositeWidth + column;
}

export function combineQuadrants(boards) {
  const cells = Array(compositeWidth ** 2).fill(0);
  const solution = [];
  boards.forEach((board, quadrant) => {
    board.cells.forEach((type, cell) => { cells[compositeCell(quadrant, cell)] = type; });
    for (const move of board.solution) solution.push(move.map(cell => compositeCell(quadrant, cell)));
  });
  return { id: 'quads-' + boards.map(board => board.id).join('-'), width: compositeWidth, cells, solution };
}
