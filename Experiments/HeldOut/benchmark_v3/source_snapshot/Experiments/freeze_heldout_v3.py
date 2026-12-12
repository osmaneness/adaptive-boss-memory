"""Jointly select the B4 window and confidence threshold on development seeds, then freeze benchmark_v3."""
import csv
import hashlib
import json
import shutil
from datetime import datetime, timezone
from pathlib import Path

DEV = Path('Experiments/WindowOracle/DevelopmentThreshold')
ROOT = Path('Experiments/HeldOut/benchmark_v3')
TEST_SEEDS = list(range(1201, 1251))
MODES = ['B2_HMM', 'B3_HMM_Memory', 'B4_Window_Memory']


def sha(p):
    return hashlib.sha256(Path(p).read_bytes()).hexdigest()


def runtime_hash():
    files = sorted(Path('Assets/Thesis/Scripts').glob('*.cs'), key=lambda p: p.name)
    text = '\n'.join(p.name + '\n' + p.read_bytes().decode('utf-8-sig') for p in files)
    return hashlib.sha256(text.encode('utf-8')).hexdigest()


def select():
    """Rule fixed before the sweep: maximize B4 mean hits/decision over all dev conditions and fights.
    Ties: higher threshold (closer to B3's), then smaller window. The B3-B4 gap is not used."""
    scores, endpoint, recall = {}, {}, {}
    for folder in DEV.glob('W*_T*'):
        assert (folder / 'COMPLETE.txt').exists(), f'incomplete development run {folder}'
        w, t = folder.name.split('_')
        key = (int(w[1:]), int(t[1:]) / 100)
        b4 = [r for r in csv.DictReader((folder / 'fights.csv').open(encoding='utf-8-sig')) if r['mode'] == 'B4_Window_Memory']
        scores[key] = sum(int(r['hits']) / int(r['decisions']) for r in b4) / len(b4)
        f3 = [r for r in b4 if r['fight'] == '3' and r['scenario'] == 'ABA']
        endpoint[key] = sum(int(r['early_hits']) / int(r['early_count']) for r in f3) / len(f3)
        recall[key] = sum(int(r['recalls']) for r in f3) / sum(int(r['decisions']) for r in f3)
    assert len(scores) == 25, f'expected 25 grid cells, found {len(scores)}'
    chosen = max(scores, key=lambda k: (scores[k], k[1], -k[0]))
    return chosen, scores, endpoint, recall


def used_seeds():
    used = set()
    for file in Path('Experiments').rglob('fights.csv'):
        with file.open(encoding='utf-8-sig', newline='') as stream:
            reader = csv.DictReader(stream)
            if 'seed' in (reader.fieldnames or []):
                used.update(int(r['seed']) for r in reader if r.get('seed', '').isdigit())
    return used


def freeze():
    assert not ROOT.exists(), 'Never overwrite a frozen benchmark'
    used = used_seeds()
    assert not used & set(TEST_SEEDS), 'Test seeds were already generated'
    (w, t), scores, endpoint, recall = select()
    v1 = json.loads(Path('Experiments/HeldOut/benchmark_v1/frozen_config.json').read_text(encoding='utf-8'))
    cfg = dict(v1)
    cfg.update(protocol='heldout-synthetic-benchmark-v3-tuned-window', seeds=TEST_SEEDS, windows=[15], modes=MODES,
               estimatorWindow=w, estimatorThreshold=t,
               trainingStatus='Frozen benchmark_v1 HMM; B4 window and threshold jointly selected on dev seeds 1001-1020; untouched test seeds 1201-1250')
    ROOT.mkdir(parents=True)
    (ROOT / 'frozen_config.json').write_text(json.dumps(cfg, ensure_ascii=False, indent=2), encoding='utf-8')
    fmt = lambda d: {f'W{k[0]}_T{int(round(k[1] * 100))}': v for k, v in sorted(d.items())}
    plan = dict(
        protocol=cfg['protocol'], frozenUtc=datetime.now(timezone.utc).isoformat(),
        runtimeSourceSha256=runtime_hash(), configSha256=sha(ROOT / 'frozen_config.json'),
        analysisSha256=sha('Experiments/analyze_heldout_v3.py'), previouslyGeneratedSeeds=sorted(used),
        motivation='benchmark_v2 tuned only the B4 window and kept the 0.80 confidence threshold chosen for the HMM; B4 recalled on 22% of fight-3 decisions versus 69% for B3. This test gives B4 its own tuned threshold.',
        selection=dict(rule='Maximize B4 mean hits/decision over all development conditions and fights; ties: higher threshold, then smaller window. Does not use the B3-B4 gap.',
                       scores=fmt(scores), selected=dict(window=w, threshold=t),
                       devPrimaryEndpointB4=fmt(endpoint), devFight3RecallShareB4=fmt(recall),
                       note='Endpoint and recall values are for transparency only; not the selection criterion.'),
        primary='C1: ABA fight 3 first 12 decisions, B3 minus tuned B4; 4 families x 3 schedules averaged equally inside each seed; 50 seeds; two-sided 95% Student t (df 49).',
        primaryRule='Lower bound > 0: HMM advantage holds against a tuned window. Upper bound < 0: tuned window better. Whole interval within +/-2 points: practically equivalent. Otherwise inconclusive.',
        secondary='C3 B3-B2, C4 tuned B4-B2 (descriptive).', harm='H1-H2: ABC B3/B4 minus B2; lower bound > -2 points.',
        attempts='One fixed 50-seed run; no interim inspection; never rerun under the same label.',
        limitations='Local hash record. Synthetic players. B3 threshold (0.80) was set in earlier development and is not re-tuned here.')
    (ROOT / 'FROZEN_PROTOCOL.json').write_text(json.dumps(plan, ensure_ascii=False, indent=2), encoding='utf-8')
    for file in list(Path('Assets/Thesis').rglob('*.cs')) + [Path('Experiments/analyze_heldout_v3.py'), Path('Experiments/freeze_heldout_v3.py')]:
        dest = ROOT / 'source_snapshot' / file
        dest.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(file, dest)
    print(json.dumps(dict(selected=dict(window=w, threshold=t), top5=sorted(fmt(scores).items(), key=lambda x: -x[1])[:5],
                          runtimeSourceSha256=plan['runtimeSourceSha256']), indent=2))


if __name__ == '__main__':
    freeze()
