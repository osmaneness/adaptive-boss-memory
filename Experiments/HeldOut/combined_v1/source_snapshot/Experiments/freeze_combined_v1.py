"""Freeze the combined benchmark before any test generation. No parameter is selected here."""
import csv, hashlib, json, shutil
from datetime import datetime, timezone
from pathlib import Path

ROOT = Path('Experiments/HeldOut/combined_v1')
TEST_SEEDS = list(range(2301, 2351))


def sha(p):
    return hashlib.sha256(Path(p).read_bytes()).hexdigest()


def runtime_hash():
    files = sorted(Path('Assets/Thesis/Scripts').glob('*.cs'), key=lambda p: p.name)
    return hashlib.sha256('\n'.join(p.name + '\n' + p.read_bytes().decode('utf-8-sig') for p in files).encode('utf-8')).hexdigest()


def used_seeds():
    used = set()
    for file in Path('Experiments').rglob('fights.csv'):
        with file.open(encoding='utf-8-sig', newline='') as s:
            r = csv.DictReader(s)
            if 'seed' in (r.fieldnames or []):
                used.update(int(x['seed']) for x in r if x.get('seed', '').isdigit())
    return used


def freeze():
    assert not ROOT.exists(), 'Never overwrite a frozen benchmark'
    used = used_seeds()
    assert not used & set(TEST_SEEDS), 'Test seeds already generated'
    attack = json.loads(Path('Experiments/HeldOut/benchmark_v5/frozen_config.json').read_text(encoding='utf-8'))
    attack.update(protocol='combined-attack-layer', windows=[15], seeds=TEST_SEEDS)
    defense = dict(protocol='combined-defense-layer', families=attack['families'], schedules=attack['schedules'], scenarios=['ABA', 'ABC'],
                   modes=['D2_HMM', 'D4_PlayerMemory'], seeds=TEST_SEEDS, attacksPerFight=48, earlyAttacks=12, dt=1 / 60,
                   hmmStatus='Hand-set pilot HMM parameters (0.94 stay, 0.75/0.10/0.15 emission); not fitted for defense')
    cfg = dict(protocol='heldout-combined-v1', families=attack['families'], schedules=attack['schedules'], scenarios=['ABA', 'ABC', 'ABD'],
               cells=['B2xD2', 'B2xD4', 'B3xD2', 'B3xD4', 'B3SxD4'], seeds=TEST_SEEDS, early=12, attack=attack, defense=defense)
    ROOT.mkdir(parents=True)
    (ROOT / 'frozen_config.json').write_text(json.dumps(cfg, indent=2), encoding='utf-8')
    plan = dict(protocol=cfg['protocol'], frozenUtc=datetime.now(timezone.utc).isoformat(), runtimeSourceSha256=runtime_hash(),
                configSha256=sha(ROOT / 'frozen_config.json'), analysisSha256=sha('Experiments/analyze_combined_v1.py'),
                previouslyGeneratedSeeds=sorted(used),
                development='One pilot on seeds 2201-2210, no setting changed after it. Pilot: X1 about +0.4 pp; B3S about 3 pp below B2 in ABC.',
                primary='X1: ABA fight 3 first 12 attack hit rate, B3SxD4 minus B3xD4; families x schedules equal weight within seed; 50 seeds; two-sided 95% t. Support if lower bound > 0.',
                harm='H1 ABC, H2 ABD: B3SxD4 minus B2xD4 attack hit rate; lower bound > -0.02.',
                descriptive='E1-E5 combined score contrasts. Layer interaction is zero by construction and is asserted, not tested.',
                defenseChoice='D4 chosen after defense_v1 results (post hoc); this test uses new seeds.',
                attempts='One fixed 50-seed run; never rerun under the same label.')
    (ROOT / 'FROZEN_PROTOCOL.json').write_text(json.dumps(plan, ensure_ascii=False, indent=2), encoding='utf-8')
    for f in list(Path('Assets/Thesis').rglob('*.cs')) + [Path('Experiments/analyze_combined_v1.py'), Path('Experiments/freeze_combined_v1.py')]:
        d = ROOT / 'source_snapshot' / f; d.parent.mkdir(parents=True, exist_ok=True); shutil.copyfile(f, d)
    print(json.dumps(dict(root=str(ROOT), runtimeSourceSha256=plan['runtimeSourceSha256']), indent=2))


if __name__ == '__main__':
    freeze()
