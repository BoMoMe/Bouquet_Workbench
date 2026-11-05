"""Rule parity against the workbench API and reproducible bot regression checks."""
import json, random, urllib.request
from bot_rules import Rules, POLICIES
from bot_study import STUDY, load

def api(cells, n, a, b):
    request = dict(cells=cells, size=n, start=a, end=b)
    with urllib.request.urlopen(urllib.request.Request('http://127.0.0.1:5187/api/preview', json.dumps(request).encode(), {'Content-Type':'application/json'})) as r:
        return json.load(r)

def main():
    manifest = load(STUDY / 'dataset.json')
    checks = 0
    rng = random.Random(4401)
    for n in (5,6,7):
        # Every possible endpoint pair on a mixed board, tested in Python
        # against a separate straightforward interpretation of the rule.
        cells = [rng.randrange(5) for _ in range(n*n)]
        rules = Rules(cells,n)
        for iteration in range(4):
            mask = rules.initial
            for i in range(n*n):
                if rng.random() < .25: mask &= ~(1<<i)
            state = [t if mask>>i&1 else 0 for i,t in enumerate(cells)]
            expected = set()
            for a in range(n*n):
                for b in range(a+1,n*n):
                    path = rules.path(a,b)
                    if path and state[a] and state[b] == state[a] and all(state[i] in (0,state[a]) for i in path):
                        expected.add(sum(1<<i for i in path if state[i]))
            assert {m[2] for m in rules.moves(mask)} == expected
            for _ in range(12):
                a,b = rng.sample(range(n*n),2)
                result = api(state,n,a,b)
                path = rules.path(a,b)
                valid = bool(path and state[a] and sum(state[i]==state[a] for i in path)>=2 and all(state[i] in (0,state[a]) for i in path))
                assert result['isValid'] == valid, (n,a,b,result)
                checks += 1
        sample = next(b for b in manifest['boards'] if b['size']==n)
        rules = Rules(sample['cells'],n)
        assert rules.verify(sample['solution'])
        assert not rules.verify([])
        for policy in POLICIES:
            a = rules.play(policy, 912)
            assert a == rules.play(policy,912)
            mask = rules.initial
            for move in a['trace']:
                match = next(m for m in rules.moves(mask) if m[0]==move['start'] and m[1]==move['end'])
                mask ^= match[2]
            assert mask.bit_count() == a['remaining']
            assert a['cleared'] == (mask==0)
            if mask: assert not rules.moves(mask)
    # Partial line cuts must be retained, even when they strand a flower.
    rules = Rules([1,1,1]+[0]*22,5)
    assert {m[2] for m in rules.moves(rules.initial)} == {3,6,7}
    assert rules.score(1)[1] == -1
    print(f'Passed rule enumeration, {checks} API parity checks, certificate, partial-cut, deterministic policy and replay regressions.')

def audit():
    import collections
    from bot_study import digest
    manifest=load(STUDY/'dataset.json')
    assert manifest['complete'] and not manifest['failures']
    assert collections.Counter(b['size'] for b in manifest['boards']) == {n:manifest['countPerSize'] for n in (5,6,7)}
    assert manifest['datasetHash']==digest([b['snapshotHash'] for b in manifest['boards']])
    trials=cuts=0
    for b in manifest['boards']:
        assert b['snapshotHash']==digest({k:b[k] for k in ('size','cells','solution')})
        rules=Rules(b['cells'],b['size']);assert rules.verify(b['solution'])
        result=load(STUDY/'results'/(b['id']+'.json'))
        assert result['snapshotHash']==b['snapshotHash']
        assert result['botSourceHash']==manifest['botSourceHash']
        assert set(result['policies'])==set(POLICIES)
        for runs in result['policies'].values():
            assert len(runs)==result['trials']
            for run in runs:
                mask=rules.initial
                for move in run['trace']:
                    options=rules.moves(mask)
                    chosen=next(m for m in options if m[0]==move['start'] and m[1]==move['end'])
                    assert len(options)==move['choices'] and chosen[2].bit_count()==move['removed']
                    mask^=chosen[2];cuts+=1
                assert run['cuts']==len(run['trace'])
                assert mask.bit_count()==run['remaining'] and (mask==0)==run['cleared']
                if mask:assert not rules.moves(mask)
                trials+=1
        rules.moves.cache_clear();rules.score.cache_clear()
    print(f'Audited {len(manifest["boards"])} frozen certificates, {trials} bot traces and {cuts} valid cuts.')

if __name__=='__main__':
    import sys
    audit() if '--audit' in sys.argv else main()
