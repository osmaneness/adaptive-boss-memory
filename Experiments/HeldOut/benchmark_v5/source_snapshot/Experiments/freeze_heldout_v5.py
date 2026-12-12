"""Freeze benchmark_v5 (hard A->B->D test) before any test generation. No parameter is selected here."""
import csv
import hashlib
import json
import shutil
from datetime import datetime, timezone
from pathlib import Path

ROOT = Path('Experiments/HeldOut/benchmark_v5')
TEST_SEEDS = list(range(1501, 1551))


def sha(p):
    return hashlib.sha256(Path(p).read_bytes()).hexdigest()


def runtime_hash():
    files = sorted(Path('Assets/Thesis/Scripts').glob('*.cs'), key=lambda p: p.name)
    return hashlib.sha256('\n'.join(p.name + '\n' + p.read_bytes().decode('utf-8-sig') for p in files).encode('utf-8')).hexdigest()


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
    v3 = json.loads(Path('Experiments/HeldOut/benchmark_v3/frozen_config.json').read_text(encoding='utf-8'))
    cfg = dict(v3)
    cfg.update(protocol='heldout-synthetic-benchmark-v5-hard-c', seeds=TEST_SEEDS, scenarios=['ABD'],
               modes=['B2_HMM', 'B3_HMM_Memory', 'B4_Window_Memory', 'B5_Oracle_Memory'],
               trainingStatus='Frozen benchmark_v1 HMM; B4 window 4 / threshold 0.60 from v3; adversarial counter player D; untouched test seeds 1501-1550')
    ROOT.mkdir(parents=True)
    (ROOT / 'frozen_config.json').write_text(json.dumps(cfg, ensure_ascii=False, indent=2), encoding='utf-8')
    plan = dict(
        protocol=cfg['protocol'], frozenUtc=datetime.now(timezone.utc).isoformat(),
        runtimeSourceSha256=runtime_hash(), configSha256=sha(ROOT / 'frozen_config.json'),
        analysisSha256=sha('Experiments/analyze_heldout_v5.py'), previouslyGeneratedSeeds=sorted(used),
        motivation='In ABC the unseen C dodged vertically, so left/right attack memory was mostly irrelevant and the no-harm result was a weak test. D keeps the A dodge habit so recognizers label it A, but counters attack 0 (A weak spot) and is exposed to attack 3.',
        design='D was designed from the attack x planned-dodge hit table of benchmark_v3 B2 decisions, before any ABD outcome was observed. The only ABD run before freezing was the validation design check (seed 102, B3 recall count only, no hit rates).',
        primary='H1: ABD fight 3 first 12 decisions, B3 minus B2; H2: tuned B4 minus B2. Families x schedules averaged equally inside each seed; 50 seeds; two-sided 95% Student t (df 49). Harm margin met if lower bound > -2 points.',
        secondary='F1/F2: same contrasts over all 48 decisions of fight 3. O1: B5 minus B2 (B5 never recalls for D). Family breakdown exploratory.',
        attempts='One fixed 50-seed run; never rerun under the same label.',
        deviation='Repeats benchmark_v4, whose Unity report step crashed after data generation (hard-coded ABA/ABC table). v4 outcomes were never inspected; DiversityReport was fixed; design unchanged.',
        limitations='D is a single deliberately adversarial policy; it does not estimate how often real players behave this way.')
    (ROOT / 'FROZEN_PROTOCOL.json').write_text(json.dumps(plan, ensure_ascii=False, indent=2), encoding='utf-8')
    for file in list(Path('Assets/Thesis').rglob('*.cs')) + [Path('Experiments/analyze_heldout_v5.py'), Path('Experiments/freeze_heldout_v5.py')]:
        dest = ROOT / 'source_snapshot' / file
        dest.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(file, dest)
    print(json.dumps(dict(root=str(ROOT), runtimeSourceSha256=plan['runtimeSourceSha256']), indent=2))


if __name__ == '__main__':
    freeze()
