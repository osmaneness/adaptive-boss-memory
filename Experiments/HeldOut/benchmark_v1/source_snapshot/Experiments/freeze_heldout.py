"""Freeze the development-selected configuration before any held-out generation."""
import csv
import hashlib
import json
import shutil
from datetime import datetime, timezone
from pathlib import Path


def freeze():
    root=Path('Experiments/HeldOut/benchmark_v1')
    assert not root.exists(),'Never overwrite a frozen benchmark'
    used=set()
    for file in Path('Experiments').rglob('*.csv'):
        with file.open(encoding='utf-8-sig',newline='') as stream:
            reader=csv.DictReader(stream)
            if 'seed' not in (reader.fieldnames or []):continue
            for row in reader:
                if row.get('seed','').isdigit():used.add(int(row['seed']))
    assert not used&set(range(901,951)),'Held-out seeds have already been generated'
    cfg=json.loads(Path('.work/frozen_config_candidate.json').read_text(encoding='utf-8-sig'))
    assert cfg['seeds']==list(range(901,951)) and cfg['windows']==[15]
    assert cfg['hmm']['observationPolicy']=='outcome-close-v1'
    root.mkdir(parents=True)
    (root/'frozen_config.json').write_text(json.dumps(cfg,ensure_ascii=False,indent=2),encoding='utf-8')
    (root/'frozen_model.json').write_text(json.dumps(cfg['hmm'],ensure_ascii=False,indent=2),encoding='utf-8')
    source='\n'.join(p.name+'\n'+p.read_bytes().decode('utf-8-sig') for p in sorted(Path('Assets/Thesis/Scripts').glob('*.cs'),key=lambda p:p.name))
    runtime_hash=hashlib.sha256(source.encode()).hexdigest()
    assert runtime_hash==Path('.work/benchmark_runtime_hash.txt').read_text().strip()
    scores={}
    with Path('Experiments/TimingStudy/20261116_201427/SensingDevelopment/fights.csv').open() as f:
        for row in csv.DictReader(f):
            if row['mode']=='B2_HMM':scores.setdefault(int(row['window']),[]).append(int(row['hits'])/int(row['decisions']))
    scores={k:sum(v)/len(v) for k,v in scores.items()}
    assert max(scores,key=lambda k:(scores[k],-k))==15
    sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
    plan=dict(protocol='heldout-synthetic-benchmark-v1',frozenUtc=datetime.now(timezone.utc).isoformat(),
              runtimeSourceSha256=runtime_hash,modelSha256=sha(root/'frozen_model.json'),configSha256=sha(root/'frozen_config.json'),
              analysisSha256=sha(Path('Experiments/analyze_heldout.py')),previouslyGeneratedSeeds=sorted(used),
              windowSelection=dict(metric='B2 mean hits/decision across all development conditions and all three fights; equal complete budgets; maximize mean, smaller window breaks ties',scores=scores,selected=15),
              modelSelection='Qualitative decision after observing development results: retain previous fitted HMM plus outcome-close sensing; refitting did not consistently improve all families. Not a pre-development model-selection rule.',
              primary='ABA fight 3 first 12 decisions: B3-minus-B2 hit rate. Average 4 families x 3 schedules equally inside each seed; 50 seed differences.',
              primaryCI='Two-sided Student t 95%, df49; no optional stopping. Primary support requires lower bound > 0. Point estimate >= +2 percentage points flagged as practical target, not a separate significance test.',
              secondary='ABC same endpoint and aggregation; lower two-sided 95% bound > -2 percentage points is the pre-test secondary harm criterion. No claim beyond specified synthetic C policy.',
              exploratory='Per-family estimates and B0/B1 are descriptive, no multiplicity-adjusted confirmatory claims.',
              attempts='One fixed 50-seed run. No interim result inspection or parameter changes. If an audit fails, report the failure and deviation; never rerun under the same label after tuning.',
              limitations='Local timestamped hash record, not externally registered preregistration. Synthetic fixed-budget combat; reused policy families; no human generalization or prospective power analysis.')
    (root/'FROZEN_PROTOCOL.json').write_text(json.dumps(plan,ensure_ascii=False,indent=2),encoding='utf-8')
    for file in list(Path('Assets/Thesis').rglob('*.cs'))+[Path('Experiments/analyze_heldout.py'),Path('Experiments/freeze_heldout.py')]:
        dest=root/'source_snapshot'/file;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(file,dest)
    print(json.dumps(dict(root=str(root),runtimeSourceSha256=runtime_hash,usedSeeds=sorted(used),selectedWindow=15),indent=2))


if __name__=='__main__':freeze()
