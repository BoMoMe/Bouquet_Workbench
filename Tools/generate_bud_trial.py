from pathlib import Path
import json, random
root = Path("Data/RuntimeLevelBanks/progression-v1")
out = Path("wwwroot/playtest/buds")
out.mkdir(parents=True, exist_ok=True)

def span(a, b, width):
    dx, dy = b % width - a % width, b // width - a // width
    if a == b or (dx and dy and abs(dx) != abs(dy)):
        return []
    step = (dx > 0) - (dx < 0) + width * ((dy > 0) - (dy < 0))
    return [a + step * i for i in range(max(abs(dx), abs(dy)) + 1)]

def apply(cells, buds, width, a, b):
    line = span(a, b, width)
    flower = cells[a]
    assert line and flower and cells[b] == flower
    assert all(cells[i] in (0, flower) for i in line)
    removed = [i for i in line if cells[i] == flower]
    for i in removed:
        cells[i], buds[i] = buds[i], 0
    return removed

def build(width, original, cuts, rng):
    cells = original.copy()
    empty = [0] * len(cells)
    opened = []
    for a, b in cuts:
        opened.append(apply(cells, empty, width, a, b))
    # Pair flowers from different original cuts. Until the second one opens,
    # the first bud may block the original route. Reject those placements by replay.
    options = []
    for later in range(2, len(cuts)):
        for earlier in range(max(0, later - 4), later):
            for a in opened[earlier]:
                for b in opened[later]:
                    if span(a, b, width):
                        options.append((later, a, b))
    rng.shuffle(options)
    def verify(pairs):
        buds = [0] * len(original)
        insert = {}
        for step, a, b, flower in pairs:
            buds[a] = buds[b] = flower
            insert.setdefault(step, []).append((a, b))
        state, hidden = original.copy(), buds.copy()
        solution = []
        try:
            for step, cut in enumerate(cuts):
                for move in [cut, *insert.get(step, [])]:
                    apply(state, hidden, width, *move)
                    solution.append(move)
        except AssertionError:
            return None
        return (buds, solution) if not any(state + hidden) else None
    pairs, used, types = [], set(), sorted(set(original) - {0})
    for step, a, b in options:
        if a in used or b in used:
            continue
        choices = [t for t in types if t not in (original[a], original[b])]
        rng.shuffle(choices)
        for flower in choices:
            candidate = [*pairs, (step, a, b, flower)]
            result = verify(candidate)
            if result:
                pairs = candidate
                used.update((a, b))
                break
        if len(pairs) == 2:
            return result
    return None

def main():
    rng = random.Random(184)
    variants = []
    for family in ('5x5-steady-2a-5types','6x6-relief-2a-8types','7x7-steady-2a-8types'):
        index = json.loads((root / family / 'index.json').read_text())
        width, count = index['width'], index['cellCount']
        accepted = 0
        for identity in rng.sample(index['levels'], len(index['levels'])):
            payload = list((root / family / (identity + '.bytes')).read_bytes())
            cells = payload[:count]
            cuts = list(zip(payload[count::2], payload[count + 1::2]))
            result = build(width, cells, cuts, rng)
            if result is None:
                continue
            buds, solution = result
            variants.append(dict(id=identity, width=width, cells=cells, buds=buds, solution=solution))
            accepted += 1
            if accepted == 8:
                break
        assert accepted == 8, family
    (out / 'boards.json').write_text(json.dumps(variants, separators=(',', ':')), encoding='utf-8')
    print(f'Built {len(variants)} certified variants with four buds each.')

if __name__ == '__main__':
    main()
