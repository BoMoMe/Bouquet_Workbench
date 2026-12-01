"""Build bud variants whose partners are ordinary, already visible flowers."""
import json
import random

from generate_bud_trial import apply, out, root, span


def build(width, original, cuts, rng):
    state = original.copy()
    removed_at = {}
    for step, cut in enumerate(cuts):
        for cell in apply(state, [0] * len(state), width, *cut):
            removed_at[cell] = step

    options = []
    for cell, opened in removed_at.items():
        for target, (a, b) in enumerate(cuts):
            if target <= opened or original[cell] == original[a]:
                continue
            # Extend the existing cut or include a bud in an empty gap.
            endpoints = next(((x, y) for x, y in [(a, b), (cell, b), (a, cell)]
                              if {a, b, cell}.issubset(span(x, y, width))), None)
            if endpoints:
                options.append((cell, target, endpoints, original[a]))
    rng.shuffle(options)

    def replay(chosen):
        buds = [0] * len(original)
        solution = cuts.copy()
        for cell, target, endpoints, flower in chosen:
            buds[cell] = flower
            solution[target] = endpoints
        state, unopened = original.copy(), buds.copy()
        try:
            for step, move in enumerate(solution):
                removed = apply(state, unopened, width, *move)
                for cell, target, _, _ in chosen:
                    if target == step:
                        a, b = cuts[target]
                        if not {cell, a, b}.issubset(removed):
                            return None
        except AssertionError:
            return None
        return (buds, solution) if not any(state + unopened) else None

    chosen = []
    for option in options:
        cell, target, _, _ = option
        if any(cell == other[0] or target == other[1] for other in chosen):
            continue
        # Keep each certified partner on the original, visible layer.
        candidate = [*chosen, option]
        bud_cells = {entry[0] for entry in candidate}
        if any(bud_cells.intersection(cuts[entry[1]]) for entry in candidate):
            continue
        result = replay(candidate)
        if result:
            chosen = candidate
            if len(chosen) == 2:
                return result
    return None


def main():
    rng = random.Random(184)
    variants = []
    for family in ('5x5-steady-2a-5types', '6x6-relief-2a-8types', '7x7-steady-2a-8types'):
        folder = root / family
        index = json.loads((folder / 'index.json').read_text())
        width, count = index['width'], index['cellCount']
        accepted = []
        for identity in rng.sample(index['levels'], len(index['levels'])):
            payload = list((folder / (identity + '.bytes')).read_bytes())
            cells = payload[:count]
            cuts = list(zip(payload[count::2], payload[count + 1::2]))
            result = build(width, cells, cuts, rng)
            if result:
                buds, solution = result
                accepted.append(dict(id=identity, width=width, cells=cells, buds=buds, solution=solution))
                if len(accepted) == 8:
                    break
        if len(accepted) != 8:
            raise ValueError(f'{family}: found {len(accepted)} variants')
        variants.extend(accepted)
    (out / 'visible-partners.json').write_text(json.dumps(variants, separators=(',', ':')), encoding='utf-8')
    print(f'Built {len(variants)} variants with two buds matched to ordinary flowers.')


if __name__ == '__main__':
    main()
