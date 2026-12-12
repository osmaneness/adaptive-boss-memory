"""Select the B4 estimator window on development seeds, then freeze benchmark_v2 before any test generation."""
import csv
import hashlib
import json
import shutil
from datetime import datetime, timezone
from pathlib import Path

DEV = Path('Experiments/WindowOracle/Development')
ROOT = Path('Experiments/HeldOut/benchmark_v2')
TEST_SEEDS = list(range(1101, 1151))
MODES = ['B0_Rules', 'B1_SWUCB', 'B2_HMM', 'B3_HMM_Memory', 'B4_Window_Memory', 'B5_Oracle_Memory']


def sha(p):
    return hashlib.sha256(Path(p).read_bytes()).hexdigest()


def runtime_hash():
    # Same construction as BossExperiment.SourceHash (BOM stripped, name + newline + text, ordinal order).
    files = sorted(Path('Assets/Thesis/Scripts').glob('*.cs'), key=lambda p: p.name)
    text = '\n'.join(p.name + '\n' + p.read_bytes().decode('utf-8-sig') for p in files)
    return hashlib.sha256(text.encode('utf-8')).hexdigest()


def select_window():
    """Rule fixed before the sweep: maximize B4 mean hits/decision over all dev conditions and fights; smaller window breaks ties."""
    scores, endpoint = {}, {}
    for folder in DEV.glob('W*'):
        assert (folder / 'COMPLETE.txt').exists(), f'incomplete development run {folder}'
        size = int(folder.name[1:])
        b4 = [r for r in csv.DictReader((folder / 'fights.csv').open(encoding='utf-8-sig')) if r['mode'] == 'B4_Window_Memory']
        scores[size] = sum(int(r['hits']) / int(r['decisions']) for r in b4) / len(b4)
        e = [int(r['early_hits']) / int(r['early_count']) for r in b4 if r['fight'] == '3' and r['scenario'] == 'ABA']
        endpoint[size] = sum(e) / len(e)
    chosen = max(scores, key=lambda k: (scores[k], -k))
    return chosen, scores, endpoint


def used_seeds():
    used = set()
    for file in Path('Experiments').rglob('*.csv'):
        with file.open(encoding='utf-8-sig', newline='') as stream:
            reader = csv.DictReader(stream)
            if 'seed' not in (reader.fieldnames or []):
                continue
            used.update(int(r['seed']) for r in reader if r.get('seed', '').isdigit())
    return used


def freeze():
    assert not ROOT.exists(), 'Never overwrite a frozen benchmark'
    used = used_seeds()
    assert not used & set(TEST_SEEDS), 'Test seeds were already generated'
    chosen, scores, endpoint = select_window()
    v1 = json.loads(Path('Experiments/HeldOut/benchmark_v1/frozen_config.json').read_text(encoding='utf-8'))
    cfg = dict(v1)
    cfg.update(protocol='heldout-synthetic-benchmark-v2-window-oracle', seeds=TEST_SEEDS, windows=[15], modes=MODES,
               estimatorWindow=chosen,
               trainingStatus='Frozen benchmark_v1 HMM (fitted on seeds 201-220); B4 window selected on dev seeds 1001-1020; untouched test seeds 1101-1150')
    ROOT.mkdir(parents=True)
    (ROOT / 'frozen_config.json').write_text(json.dumps(cfg, ensure_ascii=False, indent=2), encoding='utf-8')
    (ROOT / 'frozen_model.json').write_text(json.dumps(cfg['hmm'], ensure_ascii=False, indent=2), encoding='utf-8')
    plan = dict(
        protocol=cfg['protocol'], frozenUtc=datetime.now(timezone.utc).isoformat(),
        runtimeSourceSha256=runtime_hash(), configSha256=sha(ROOT / 'frozen_config.json'),
        modelSha256=sha(ROOT / 'frozen_model.json'), analysisSha256=sha('Experiments/analyze_heldout_v2.py'),
        previouslyGeneratedSeeds=sorted(used),
        estimatorWindowSelection=dict(rule='B4 mean hits/decision over all development conditions and fights; smaller window breaks ties. Rule mirrors v1 SW-UCB window selection and does not use the B3-B4 gap.',
                                      scores=scores, selected=chosen,
                                      devPrimaryEndpointB4=endpoint,
                                      note='Endpoint values are reported for transparency only; they were not the selection criterion.'),
        primary='C1: ABA fight 3 first 12 decisions, B3 minus B4 hit rate; 4 families x 3 schedules averaged equally inside each seed; 50 seed differences; two-sided 95% Student t (df 49).',
        primaryRule='Lower bound > 0: HMM adds value over window recognition with the same memory. Upper bound < 0: window better. Whole interval within +/-2 points: practically equivalent. Otherwise inconclusive.',
        secondary='C2 B5-B3 recognition gap; C3 B3-B2 replication of v1 primary on new seeds; C4 B4-B2; C5 B5-B2. Descriptive intervals.',
        harm='H1-H3: ABC same endpoint, B3/B4/B5 minus B2; lower bound > -2 points meets the pre-stated harm margin.',
        exploratory='Per-family contrasts and B0/B1 rates are descriptive; no multiplicity correction.',
        attempts='One fixed 50-seed run. No interim inspection or parameter change. Any failure or deviation is reported; never rerun under the same label.',
        limitations='Local hash record, not external preregistration. Synthetic players from previously used policy families; no human data. B5 reads simulator ground truth and is not realizable in play.')
    (ROOT / 'FROZEN_PROTOCOL.json').write_text(json.dumps(plan, ensure_ascii=False, indent=2), encoding='utf-8')
    for file in list(Path('Assets/Thesis').rglob('*.cs')) + [Path('Experiments/analyze_heldout_v2.py'), Path('Experiments/freeze_heldout_v2.py')]:
        dest = ROOT / 'source_snapshot' / file
        dest.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(file, dest)
    print(json.dumps(dict(root=str(ROOT), selectedWindow=chosen, scores=scores, runtimeSourceSha256=plan['runtimeSourceSha256']), indent=2))


if __name__ == '__main__':
    freeze()
