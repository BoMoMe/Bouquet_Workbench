"""Record a fixed MG dataset first; test it afterward without regenerating layouts.
Usage: python Tools/bot_study.py record|test|report [--count 50] [--trials 16]
"""
import argparse, collections, datetime, hashlib, json, math, statistics, time, urllib.request
from pathlib import Path
from bot_rules import Rules, POLICIES, VERSION
ROOT = Path(__file__).resolve().parents[1]
STUDY = ROOT / 'Data/Studies/mg-baseline-2026-11-04'
WEB = ROOT / 'wwwroot/studies/mg-baseline-2026-11-04'

def write(path, value):
    path.parent.mkdir(parents=True, exist_ok=True)
    temp = path.with_suffix('.tmp')
    temp.write_text(json.dumps(value, ensure_ascii=False, indent=2), encoding='utf-8')
    temp.replace(path)

def digest(value):
    return hashlib.sha256(json.dumps(value, sort_keys=True, separators=(',', ':')).encode()).hexdigest()

def load(path): return json.loads(path.read_text(encoding='utf-8-sig'))

def record(count):
    if not 50 <= count <= 100: raise ValueError('Use 50–100 per size')
    manifest_path = STUDY / 'dataset.json'
    manifest = load(manifest_path) if manifest_path.exists() else {
        'version': 'mg-baseline-v1', 'createdAt': datetime.datetime.now(datetime.timezone.utc).isoformat(),
        'countPerSize': count, 'sizes': [5, 6, 7], 'selection': 'Consecutive seeds from 10000; accept every certified board regardless of fill rate. Log failures, never silently replace them.',
        'conditions': {'node': 1, 'sameTypeCycle': True, 'method': 'Manual',
            'manual': {'seedBias': .5, 'chainOrientationBias': .5, 'chainGroupCountBias': .5, 'minimumGroups': 4, 'minimumTypes': 5, 'maximumTypes': 6},
            'constructionNodes': 200000, 'timeBudgetMilliseconds': 60000},
        'boards': [], 'failures': []}
    if manifest['countPerSize'] != count: raise ValueError('Existing dataset count differs; do not mutate the frozen study')
    seen = {(b['size'], b['seed']) for b in manifest['boards']}
    for size in manifest['sizes']:
        for seed in range(10000, 10000 + count):
            if (size, seed) in seen: continue
            settings = manifest['conditions']
            request = {k: settings[k] for k in ('node', 'sameTypeCycle', 'method', 'manual')}
            request.update(seed=seed, tuning={'boardSize': size, 'constructionNodes': settings['constructionNodes'], 'timeBudgetMilliseconds': settings['timeBudgetMilliseconds']})
            started = time.perf_counter()
            with urllib.request.urlopen(urllib.request.Request('http://127.0.0.1:5187/api/generate', json.dumps(request).encode(), {'Content-Type': 'application/json'}), timeout=180) as response:
                b = json.load(response)
            if not b.get('cells'):
                manifest['failures'].append({'size': size, 'seed': seed, 'response': b})
                write(manifest_path, manifest)
                raise RuntimeError(f'Generation failed at {size}/{seed}; recorded failure, no replacement')
            if not Rules(b['cells'], size).verify(b['solution']): raise RuntimeError('Invalid certificate')
            snapshot = {k: b.get(k) for k in ('id', 'fingerprint', 'seed', 'node', 'size', 'cells', 'solution', 'methodRevision', 'manual', 'tuning', 'analysis', 'searchLimited', 'pocketFillers', 'islandFillers')}
            snapshot['wallMilliseconds'] = round((time.perf_counter() - started) * 1000, 2)
            snapshot['snapshotHash'] = digest({k: snapshot[k] for k in ('size', 'cells', 'solution')})
            # Full accepted construction record retained as well as compact study data.
            write(STUDY / 'boards' / (b['id'] + '.json'), b)
            manifest['boards'].append(snapshot)
            write(manifest_path, manifest)
            print(f'Recorded {size}x{size} seed {seed}: {len(manifest["boards"])} / {count * 3}', flush=True)
    manifest['complete'] = len(manifest['boards']) == count * 3
    manifest['datasetHash'] = digest([b['snapshotHash'] for b in manifest['boards']])
    write(manifest_path, manifest)

def test(trials):
    if not 1 <= trials <= 100: raise ValueError('Trials must be 1–100')
    manifest = load(STUDY / 'dataset.json')
    if not manifest.get('complete'): raise ValueError('Finish recording the whole dataset before testing')
    bot_hash = hashlib.sha256((ROOT / 'Tools/bot_rules.py').read_bytes()).hexdigest()
    for index, b in enumerate(manifest['boards']):
        target = STUDY / 'results' / (b['id'] + '.json')
        if target.exists():
            existing = load(target)
            if existing['snapshotHash'] != b['snapshotHash']: raise ValueError('Board changed after recording')
            if existing.get('botSourceHash') != bot_hash: raise ValueError('Bot source differs from frozen run; create a separate study')
            if existing['botVersion'] == VERSION and existing['trials'] == trials: continue
            raise ValueError('Existing run uses different conditions; create a separate study instead')
        started = time.perf_counter()
        rules = Rules(b['cells'], b['size'])
        assert rules.verify(b['solution'])
        results = {}
        for policy in POLICIES:
            results[policy] = [rules.play(policy, b['seed'] * 100000 + b['size'] * 1000 + t) for t in range(trials)]
        write(target, {'boardId': b['id'], 'snapshotHash': b['snapshotHash'], 'botVersion': VERSION,
                       'trials': trials, 'beamWidth': 5, 'boosters': False, 'oracleAccess': False, 'botSourceHash': bot_hash,
                       'elapsedSeconds': round(time.perf_counter() - started, 3), 'policies': results})
        print(f'Tested {index + 1}/{len(manifest["boards"])} {b["size"]}x{b["size"]}: ' + ', '.join(f'{p} {sum(t["cleared"] for t in runs)}/{trials}' for p, runs in results.items()), flush=True)
        # Free board-specific caches, including their bound-method cycles.
        rules.moves.cache_clear(); rules.score.cache_clear()
    report()

def report():
    manifest = load(STUDY / 'dataset.json')
    boards, groups = [], collections.defaultdict(list)
    bot_hash = None
    for b in manifest['boards']:
        target = STUDY / 'results' / (b['id'] + '.json')
        if not target.exists(): continue
        r = load(target)
        if r['snapshotHash'] != b['snapshotHash']: raise ValueError('Result and board fingerprint differ')
        if bot_hash is not None and bot_hash != r['botSourceHash']: raise ValueError('Mixed bot revisions')
        bot_hash = r['botSourceHash']
        write(WEB / 'boards' / (b['id'] + '.json'), {'id': b['id'], 'size': b['size'], 'cells': b['cells'], 'results': r})
        entry = {k: b[k] for k in ('id', 'seed', 'size', 'snapshotHash')}
        entry['fillRate'] = sum(bool(c) for c in b['cells']) / b['size'] ** 2
        entry['types'] = len(set(b['cells']) - {0})
        entry['certificateCuts'] = len(b['solution'])
        entry['policies'] = {}
        for policy, runs in r['policies'].items():
            wins = sum(t['cleared'] for t in runs)
            entry['policies'][policy] = {'wins': wins, 'trials': len(runs), 'successRate': wins / len(runs), 'meanRemaining': statistics.mean(t['remaining'] for t in runs)}
            groups[b['size'], policy].append(wins / len(runs))
        boards.append(entry)
    # Board is the sampling unit. Trials on one board are not independent levels.
    summary = []
    for (size, policy), values in groups.items():
        radius = math.sqrt(math.log(40) / (2 * len(values)))
        mean = statistics.mean(values)
        summary.append({'size': size, 'policy': policy, 'boards': len(values), 'successRate': mean,
                        'conservativeBoardMean95Interval': [max(0, mean - radius), min(1, mean + radius)]})
    payload = {'datasetHash': manifest.get('datasetHash'), 'conditions': manifest['conditions'], 'botVersion': VERSION,
               'complete': len(boards) == manifest['countPerSize'] * 3, 'countPerSize': manifest['countPerSize'], 'trialsPerPolicy': r['trials'],
               'botSourceHash': bot_hash, 'boards': boards, 'summary': summary,
               'warning': 'Policy success is a bot benchmark, not calibrated human difficulty. Shallow beam search can miss a safe path. A bot failure does not mean a board is unsolvable. All recorded certificates clear their boards.'}
    write(STUDY / 'summary.json', payload)
    write(WEB / 'summary.json', payload)
    print(json.dumps(summary, indent=2), flush=True)

if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('command', choices=('record', 'test', 'report'))
    parser.add_argument('--count', type=int, default=50)
    parser.add_argument('--trials', type=int, default=16)
    args = parser.parse_args()
    {'record': lambda: record(args.count), 'test': lambda: test(args.trials), 'report': report}[args.command]()
