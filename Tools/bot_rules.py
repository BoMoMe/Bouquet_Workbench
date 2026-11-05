"""Exact cut rules and bounded, non-oracle playtest policies for recorded boards."""
from functools import lru_cache
from collections import Counter
import random

POLICIES = ('random', 'rare_type', 'lookahead_2', 'lookahead_4')
VERSION = 'policy-bots-v1'

class Rules:
    def __init__(self, cells, size):
        if size not in (5, 6, 7) or len(cells) != size * size:
            raise ValueError('Expected a square 5, 6 or 7 board')
        self.cells, self.size = tuple(cells), size
        self.initial = sum(1 << i for i, t in enumerate(cells) if t)
        self.types = {t: sum(1 << i for i, v in enumerate(cells) if v == t) for t in set(cells) - {0}}
        self.lines = {}
        for a, t in enumerate(cells):
            if not t: continue
            for b in range(a + 1, len(cells)):
                if cells[b] != t: continue
                path = self.path(a, b)
                if not path: continue
                span = sum(1 << i for i in path)
                self.lines[a, b] = (span, self.types[t], t)
        self.moves = lru_cache(maxsize=30000)(self._moves)
        self.score = lru_cache(maxsize=30000)(self._score)

    def path(self, a, b):
        n = self.size
        dx, dy = b % n - a % n, b // n - a // n
        if a == b or dx and dy and abs(dx) != abs(dy): return ()
        step = (dx > 0) - (dx < 0) + n * ((dy > 0) - (dy < 0))
        return tuple(a + k * step for k in range(max(abs(dx), abs(dy)) + 1))

    def _moves(self, mask):
        # Deduplicate by removed flowers: endpoint choices with the same effect
        # are one decision. Includes partial cuts of longer same-type lines.
        unique = {}
        for (a, b), (span, kind, t) in self.lines.items():
            if not mask >> a & 1 or not mask >> b & 1: continue
            occupied = span & mask
            if occupied & ~kind: continue
            unique.setdefault(occupied, (a, b, occupied, t))
        return tuple(unique.values())

    def _score(self, mask):
        if not mask: return (1, 0, 0)
        # A remaining flower with no aligned same-type partner can never be cut:
        # ordinary cuts remove flowers and cannot change their coordinates.
        partners = 0
        for (a, b) in self.lines:
            if mask >> a & 1 and mask >> b & 1:
                partners |= (1 << a) | (1 << b)
        stranded = (mask & ~partners).bit_count()
        return (0, -stranded, -mask.bit_count())

    def verify(self, solution):
        mask = self.initial
        for cut in solution:
            a, b = sorted((cut['start'], cut['end']))
            # Equivalent endpoints may have been deduplicated.
            line = self.lines.get((a, b))
            if not line or not mask >> a & 1 or not mask >> b & 1: return False
            span, kind, _ = line
            removed = span & mask
            if removed & ~kind or removed.bit_count() < 2: return False
            mask ^= removed
        return mask == 0

    def play(self, policy, seed, beam=5):
        rng = random.Random(seed)
        mask, trace, expanded = self.initial, [], 0
        depth = {'lookahead_2': 2, 'lookahead_4': 4}.get(policy, 0)
        # Fixed beam is a visible reasoning restriction, not an exact solver.
        @lru_cache(maxsize=20000)
        def forecast(state, remaining):
            nonlocal expanded
            expanded += 1
            score = self.score(state)
            if not state or not remaining: return score
            moves = self.moves(state)
            if not moves: return (-1, score[1], score[2])
            ranked = sorted(moves, key=lambda m: (self.score(state ^ m[2]), -m[0], -m[1]), reverse=True)[:beam]
            return max(forecast(state ^ m[2], remaining - 1) for m in ranked)
        while mask:
            moves = self.moves(mask)
            if not moves: break
            if policy == 'random':
                eligible = moves
            elif policy == 'rare_type':
                # Player observation: remove an entire type if possible;
                # otherwise prefer the rarest remaining type, then largest cut.
                def value(m):
                    count = (mask & self.types[m[3]]).bit_count()
                    return (m[2].bit_count() == count, -count, m[2].bit_count())
                best = max(map(value, moves))
                eligible = [m for m in moves if value(m) == best]
            else:
                values = [(forecast(mask ^ m[2], depth - 1), m) for m in moves]
                best = max(v for v, _ in values)
                eligible = [m for v, m in values if v == best]
            m = rng.choice(eligible)
            trace.append({'start': m[0], 'end': m[1], 'removed': m[2].bit_count(), 'choices': len(moves)})
            mask ^= m[2]
        return {'cleared': mask == 0, 'remaining': mask.bit_count(), 'cuts': len(trace),
                'expanded': expanded, 'trace': trace,
                'outcome': 'Cleared' if not mask else 'NoLegalCuts'}
