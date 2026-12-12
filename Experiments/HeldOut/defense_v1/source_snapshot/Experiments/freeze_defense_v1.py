"""Freeze the defense benchmark before any test generation. No parameter is selected here."""
import csv
import hashlib
import json
import shutil
from datetime import datetime, timezone
from pathlib import Path

ROOT = Path('Experiments/HeldOut/defense_v1')
TEST_SEEDS = list(range(2101, 2151))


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
    cfg = dict(protocol='heldout-defense-v1', families=['Reference', 'FastConsistent', 'SlowNoisy', 'AttackAware'],
               schedules=['Stationary', 'AbruptReturn', 'GradualSwitch'], scenarios=['ABA', 'ABC'],
               modes=['D0_Rules', 'D1_UCB', 'D2_HMM', 'D3_HMM_ProfileMemory', 'D4_PlayerMemory', 'D5_Oracle_ProfileMemory'],
               seeds=TEST_SEEDS, attacksPerFight=48, earlyAttacks=12, dt=1 / 60,
               hmmStatus='Hand-set pilot HMM parameters (0.94 stay, 0.75/0.10/0.15 emission); not fitted for defense')
    ROOT.mkdir(parents=True)
    (ROOT / 'frozen_config.json').write_text(json.dumps(cfg, indent=2), encoding='utf-8')
    plan = dict(protocol=cfg['protocol'], frozenUtc=datetime.now(timezone.utc).isoformat(),
                runtimeSourceSha256=runtime_hash(), configSha256=sha(ROOT / 'frozen_config.json'),
                analysisSha256=sha('Experiments/analyze_defense_v1.py'), previouslyGeneratedSeeds=sorted(used),
                development='Two pilots on seeds 2001-2010. After the first, the recall minimum was lowered from 3 to 1 stored sample (weight still capped at 3) because known-bad cells were being re-explored. No other change. Pilot showed D4 > D3 and D5 > D3.',
                primary='C1: ABA fight 3 first 12 defenses, mean reward D3 minus D2; families x schedules equal weight within seed; 50 seeds; two-sided 95% t. Support if lower bound > 0.',
                secondary='C2 D3-D4 (sign not predicted), C3 D5-D3, C4 D4-D2, C5 D3-D0.', harm='H1 D3-D2, H2 D4-D2 in ABC; lower bound > -0.02.',
                attempts='One fixed 50-seed run; never rerun under the same label.',
                limitations='Synthetic players with two designed styles; defense HMM not fitted; physics re-implemented from live constants, equivalence not verified.')
    (ROOT / 'FROZEN_PROTOCOL.json').write_text(json.dumps(plan, ensure_ascii=False, indent=2), encoding='utf-8')
    for f in list(Path('Assets/Thesis').rglob('*.cs')) + [Path('Experiments/analyze_defense_v1.py'), Path('Experiments/freeze_defense_v1.py')]:
        d = ROOT / 'source_snapshot' / f; d.parent.mkdir(parents=True, exist_ok=True); shutil.copyfile(f, d)
    print(json.dumps(dict(root=str(ROOT), runtimeSourceSha256=plan['runtimeSourceSha256']), indent=2))


if __name__ == '__main__':
    freeze()
