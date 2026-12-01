(function () {
  'use strict';

  function cut(state, width, start, end) {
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

  if (typeof module !== 'undefined') {
    module.exports = { cut };
    return;
  }
  const byId = id => document.getElementById(id);
  const palette = ['', '#f2949f', '#e8c365', '#8eb8eb', '#ad8bd2',
    '#90c6a0', '#e992c0', '#80c8c6', '#b5bb70'];
  let boards = [];
  let boardIndex = 0;
  let history = [];
  let selected = null;
  let pointerStart = null;

  function token(type, isBud) {
    const mark = document.createElement('span');
    mark.className = isBud ? 'flower bud' : 'flower';
    mark.style.background = type ? palette[type] : '#f4effb';
    mark.textContent = type || '?';
    mark.setAttribute('aria-hidden', 'true');
    return mark;
  }

  function render(message = '', focusIndex = null) {
    const puzzle = boards[boardIndex];
    const { cells, buds } = history.at(-1);
    const remaining = cells.filter(Boolean).length;
    const showBudTypes = byId('showBudTypes').checked;
    byId('title').textContent = puzzle.width + '×' + puzzle.width + ' · Board ' + (boardIndex + 1) + ' of ' + boards.length;
    byId('progress').textContent = remaining + ' flowers · ' + buds.filter(Boolean).length + ' unopened buds';
    byId('status').textContent = remaining ? message : 'Board cleared!';
    byId('undo').disabled = history.length === 1;
    byId('reset').disabled = history.length === 1 && selected === null;
    byId('previous').disabled = boardIndex === 0;
    byId('next').disabled = boardIndex + 1 === boards.length;
    const board = byId('board');
    board.style.gridTemplateColumns = 'repeat(' + puzzle.width + ', minmax(0, 1fr))';
    board.replaceChildren(...cells.map((type, index) => {
      const tile = document.createElement('button');
      tile.dataset.index = index;
      tile.disabled = !type;
      tile.className = type ? (selected === index ? 'selected' : '') : 'empty';
      tile.setAttribute('aria-label', 'Row ' + (Math.floor(index / puzzle.width) + 1) +
        ', column ' + (index % puzzle.width + 1) +
        (type ? ', flower ' + type : ', empty') + (buds[index] ? (showBudTypes ? ', bud ' + buds[index] : ', unopened bud') : ''));
      if (type) tile.append(token(type, false));
      if (buds[index]) tile.append(token(showBudTypes ? buds[index] : null, true));
      return tile;
    }));
    if (focusIndex !== null) board.children[focusIndex]?.focus();
  }

  function choose(index, from = selected) {
    const current = history.at(-1);
    if (!current?.cells[index]) return;
    if (from === null || from === index) {
      selected = from === index ? null : index;
      render('', index);
      return;
    }
    const next = cut(current, boards[boardIndex].width, from, index);
    selected = null;
    if (!next) {
      render('Choose matching flowers in an unblocked line.', index);
      return;
    }
    const opened = current.buds.filter(Boolean).length - next.buds.filter(Boolean).length;
    history.push(next);
    render(opened ? (opened === 1 ? 'A bud opened.' : opened + ' buds opened.') : '', index);
  }

  function load(index) {
    boardIndex = index;
    const { cells, buds } = boards[index];
    history = [{ cells, buds }];
    selected = null;
    pointerStart = null;
    render();
  }

  const board = byId('board');
  board.addEventListener('click', event => {
    const tile = event.target.closest('[data-index]');
    if (tile) choose(Number(tile.dataset.index));
  });
  board.addEventListener('pointerdown', event => {
    const tile = event.target.closest('[data-index]');
    pointerStart = tile && !tile.disabled ? Number(tile.dataset.index) : null;
  });
  board.addEventListener('pointercancel', () => { pointerStart = null; });
  board.addEventListener('pointerup', event => {
    const tile = document.elementFromPoint(event.clientX, event.clientY)?.closest('#board [data-index]');
    const start = pointerStart;
    pointerStart = null;
    if (!tile || tile.disabled || start === null || start === Number(tile.dataset.index)) return;
    choose(Number(tile.dataset.index), start);
  });
  byId('showBudTypes').addEventListener('change', () => {
    if (history.length) render(byId('status').textContent);
  });
  byId('undo').onclick = () => { history.pop(); selected = null; render(); };
  byId('reset').onclick = () => load(boardIndex);
  byId('previous').onclick = () => load(boardIndex - 1);
  byId('next').onclick = () => load(boardIndex + 1);
  const visiblePartners = new URLSearchParams(window.location.search).get('mode') === 'visible-partners';
  if (visiblePartners) byId('modeTitle').textContent = 'Bud trial · Match visible flowers';
  byId(visiblePartners ? 'visibleMode' : 'pairedMode').setAttribute('aria-current', 'page');
  fetch(visiblePartners ? 'visible-partners.json' : 'boards.json').then(response => {
    if (!response.ok) throw Error('Could not load sample boards');
    return response.json();
  }).then(data => { boards = data; load(0); })
    .catch(error => { byId('title').textContent = error.message; });
})();
