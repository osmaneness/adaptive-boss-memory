"""Frozen primary analysis. Run only after the single held-out benchmark completes."""
import csv
import hashlib
import itertools
import json
import math
import statistics as st
import sys
from datetime import datetime
from pathlib import Path


def read(path):
    with path.open(encoding='utf-8-sig',newline='') as f:return list(csv.DictReader(f))


def write(path,rows):
    with path.open('w',encoding='utf-8',newline='') as f:
        w=csv.DictWriter(f,fieldnames=list(rows[0]));w.writeheader();w.writerows(rows)


def interval(values):
    assert len(values)==50
    mean=st.mean(values);half=2.0095752345*st.stdev(values)/math.sqrt(50)
    return mean,mean-half,mean+half


def geometry(r):
    a=int(r['action']);x,y=float(r['resolve_x']),float(r['resolve_y'])
    sx,sy=float(r['select_x']),float(r['select_y'])
    if a==2:margin=2.92-math.hypot(x,y-1)
    elif a==3:
        length=math.hypot(sx,sy-1);ax,ay=(sx/length,(sy-1)/length) if length>.00001 else (0,-1)
        along=x*ax+(y-1)*ay
        margin=min(along+.32,10.32-along,.87-abs(x*ay-(y-1)*ax))
    else:margin=(1.62 if a==4 else 1.82)-math.hypot(x-(sx+(1.5 if a==0 else -1.5 if a==1 else 0)),y-sy)
    ds=float(r['dodge_start']);impact=float(r['resolve_time'])
    immune=ds>=0 and ds<=impact and impact<ds+.22
    # Coordinates are rounded to 6 decimal places; disclose ambiguous boundary checks.
    ambiguous=abs(margin)<.00002 or ds>=0 and abs(impact-ds-.22)<.00002
    return margin>0 and not immune,ambiguous


def analyze(root):
    plan=json.loads((root/'FROZEN_PROTOCOL.json').read_text(encoding='utf-8'))
    for name,key in [('frozen_model.json','modelSha256'),('frozen_config.json','configSha256')]:
        assert hashlib.sha256((root/name).read_bytes()).hexdigest()==plan[key]
    assert hashlib.sha256(Path(__file__).read_bytes()).hexdigest()==plan['analysisSha256']
    source='\n'.join(p.name+'\n'+p.read_bytes().decode('utf-8-sig') for p in sorted(Path('Assets/Thesis/Scripts').glob('*.cs'),key=lambda p:p.name))
    assert hashlib.sha256(source.encode()).hexdigest()==plan['runtimeSourceSha256']
    started=json.loads((root/'RUN_STARTED.json').read_text())['startedUtc']
    assert datetime.fromisoformat(plan['frozenUtc'].replace('Z','+00:00'))<=datetime.fromisoformat(started.replace('Z','+00:00'))
    assert (root/'BENCHMARK_COMPLETE.txt').exists() and not (root/'FAILED.txt').exists()
    run=root/'Run';cfg=json.loads((run/'protocol.json').read_text(encoding='utf-8-sig'))
    frozen=json.loads((root/'frozen_config.json').read_text(encoding='utf-8'))
    for k,v in frozen.items():
        if k not in ('runtime','createdUtc','sourceSha256','playerPolicies'):assert cfg[k]==v,(k,'configuration changed')
    assert cfg['seeds']==list(range(901,951)) and cfg['windows']==[15]
    assert cfg['protocol']=='heldout-synthetic-benchmark-v1' and cfg['sourceSha256']==plan['runtimeSourceSha256']
    assert not set(cfg['seeds'])&set(plan['previouslyGeneratedSeeds'])
    model=cfg['hmm'];keyfields=('family','schedule','scenario','window','seed','mode','fight')
    ledger={tuple(r[k] for k in keyfields):r for r in read(run/'fights.csv')}
    assert len(ledger)==14400
    parity={};n=0;boundary=0;seen=set();late=0
    with (run/'decisions.csv').open(encoding='utf-8-sig',newline='') as f:
        for key,group in itertools.groupby(csv.DictReader(f),lambda r:tuple(r[k] for k in keyfields)):
            rows=list(group);assert key not in seen;seen.add(key)
            assert len(rows)==48 and key in ledger
            last={};prior=.5;hits=early=known=correct=0
            for index,r in enumerate(rows,1):
                n+=1;a=int(r['action']);assert int(r['decision'])==index
                assert r['family'] in cfg['families'] and r['schedule'] in cfg['schedules'] and r['scenario'] in cfg['scenarios']
                assert 901<=int(r['seed'])<=950 and r['window']=='15'
                assert a in range(5) and r['allowed']=='1' and (a!=2 or float(r['distance'])<3.40001)
                select,impact,close=(float(r[k]) for k in ('select_time','resolve_time','complete_time'))
                assert impact-select>=.7999 and abs(close-impact-.2)<.00002
                assert select>=last.get(a,-100)+2.4-.001
                if index>1:assert select>=float(rows[index-2]['complete_time'])+.85-.001
                last[a]=close;weight=float(r['memory_weight']);assert 0<=weight<=3.001
                if r['fight']=='1' or r['mode']!='B3_HMM_Memory':assert weight==0
                assert r['observation_policy']=='outcome-close-v1'
                d=int(r['observed_direction']);assert d in (-1,0,1)
                if d:
                    assert select-.0001<=float(r['dodge_start'])<=impact+.0001
                    assert float(r['dodge_complete'])<=close+.0001
                    assert abs(float(r['observation_time'])-float(r['dodge_complete']))<.0001
                    late+=float(r['observation_time'])>impact+.0001
                assert float(r['observation_time'])<=close+.0001
                assert abs(float(r['prior_right'])-prior)<.0000011
                predicted=model['transition'][0]*prior+model['transition'][2]*(1-prior);o=0 if d>0 else 1 if d<0 else 2
                prior=predicted*model['emission'][o]/(predicted*model['emission'][o]+(1-predicted)*model['emission'][3+o])
                assert abs(prior-float(r['posterior_right']))<.0000011
                reward,ambiguous=geometry(r);boundary+=ambiguous
                if not ambiguous:assert int(r['hit'])==reward,('reward geometry',key,index)
                hits+=int(r['hit']);early+=int(r['hit']) if index<=12 else 0
                if r['known_truth']:
                    known+=1;correct+=(prior>=.5)==(r['known_truth']=='0')
                if r['scenario']=='ABC' and r['fight']=='3':assert r['truth_kind']=='unseen' and not r['known_truth']
            fight=ledger[key]
            assert int(fight['hits'])==hits and int(fight['early_hits'])==early and int(fight['known_count'])==known
            if known:assert abs(correct/known-float(fight['posterior_accuracy']))<.0000011
            if key[-1]=='1' and key[-2] in ('B2_HMM','B3_HMM_Memory'):
                trace=[tuple(r[k] for k in ('action','hit','posterior_right','resolve_x','resolve_y')) for r in rows]
                shared=key[:-2]
                if key[-2]=='B2_HMM':parity[shared]=trace
                else:assert parity.pop(shared)==trace
    assert n==691200 and len(seen)==14400 and not parity
    # Primary endpoint: equal-weight family/schedule macro average inside each seed.
    paired=[];cells=[]
    for scenario in ('ABA','ABC'):
        for seed in cfg['seeds']:
            diffs=[]
            for family in cfg['families']:
                for schedule in cfg['schedules']:
                    key=(family,schedule,scenario,'15',str(seed))
                    a=ledger[key+('B2_HMM','3')];b=ledger[key+('B3_HMM_Memory','3')]
                    delta=(int(b['early_hits'])-int(a['early_hits']))/12
                    diffs.append(delta);cells.append(dict(scenario=scenario,seed=seed,family=family,schedule=schedule,delta=delta))
            paired.append(dict(scenario=scenario,seed=seed,delta=st.mean(diffs)))
    write(root/'paired_seed_effects.csv',paired);write(root/'paired_cells.csv',cells)
    aggregate=[]
    for scenario in ('ABA','ABC'):
        values=[r['delta'] for r in paired if r['scenario']==scenario];mean,low,high=interval(values)
        aggregate.append(dict(scenario=scenario,n_seeds=50,mean=mean,ci95_low=low,ci95_high=high,positive_seeds=sum(x>1e-12 for x in values),negative_seeds=sum(x< -1e-12 for x in values)))
    families=[]
    for scenario in ('ABA','ABC'):
        for family in cfg['families']:
            values=[st.mean(r['delta'] for r in cells if r['scenario']==scenario and r['family']==family and r['seed']==seed) for seed in cfg['seeds']]
            mean,low,high=interval(values);families.append(dict(scenario=scenario,family=family,n_seeds=50,mean=mean,ci95_low=low,ci95_high=high))
    write(root/'primary_summary.csv',aggregate);write(root/'exploratory_family_summary.csv',families)
    figures=root/'figures';figures.mkdir(exist_ok=True);plot(figures/'memory_effect.svg',aggregate)
    primary,safety=aggregate
    findings=dict(primary_ci_above_zero=primary['ci95_low']>0,primary_point_exceeds_2pp=primary['mean']>=.02,ABC_lower_bound_above_minus2pp=safety['ci95_low']>-.02)
    report=['# Dondurulmuş ayarlarla bağımsız seed testi','',
            'Bu çalışma sentetik oyuncular üzerindedir. Kullanılmamış 901–950 seed’leri testten önce ayrıldı; protokol/model/kod/analiz özeti çalıştırmadan önce kaydedildi. '
            'Bu kayıt yereldir; dışarıdan tescilli bir ön kayıt değildir. Ayar seçimi önceki geliştirme sonuçları görüldükten sonra yapıldı.','',
            '## Sabit ayarlar ve kapsam','',
            '- Pencere 15. Sonuç evresi bitmeden tamamlanan, vuruştan önce başlamış kaçınmalar gözlenir.',
            '- Önceki öğrenilmiş HMM parametreleri kullanıldı; yeniden eğitim veya saldırıya bağlı emisyon yok.',
            '- B0/B1/B2/B3, dört oyuncu ailesi, üç davranış düzeni, ABA/ABC, 50 eşlenik seed.',
            '- 4.800 koşul; 14.400 karşılaşma; 691.200 karar. Canla erken bitiş ve oyuncu saldırıları kontrollü deneyde kapalı.',
            '- Birincil ölçüt: ABA üçüncü karşılaşmanın ilk 12 kararında B3−B2 isabet oranı farkı. Her seed içinde 12 oyuncu/davranış koşulu eşit ağırlıklı ortalandı.',
            '- Bağımsız örnek sayısı 50 seed’dir; 691.200 karar bağımsız örnek sayılmaz.',
            '- İkincil ABC zarar sınırı −2 yüzde puan. Bu önceden belirlenen pratik sınır, insan çalışmasına dayanmaz.', '',
            '## Sonuçlar','', '| Senaryo | B3−B2 farkı, yüzde puan | %95 t aralığı |','|---|---:|---:|']
    for r in aggregate:report.append(f"| {r['scenario']} | {100*r['mean']:+.3f} | [{100*r['ci95_low']:+.3f}, {100*r['ci95_high']:+.3f}] |")
    report+=['',f"ABA güven aralığı sıfırın üzerinde: {findings['primary_ci_above_zero']}. Nokta tahmini +2 puan pratik eşiğinde/üzerinde: {findings['primary_point_exceeds_2pp']}. "
             f"ABC alt sınırı −2 puanın üzerinde: {findings['ABC_lower_bound_above_minus2pp']}.",'',
             'Genel ortalama her oyuncu ailesinde fayda olduğu anlamına gelmez. Aile kırılımları exploratory_family_summary.csv içindedir; çoklu karşılaştırma düzeltmesi yapılmadı. '
             'Bu sonuçlar aynı sentetik politika aileleri içindeki seed genellemesini gösterir; yeni oyun, yeni oyuncu ailesi veya insanlara genelleme kanıtı değildir. '
             'Bilinmeyen strateji tespitçisi eklenmedi. ABC yalnız tanımlanmış dikey politika örneğini sınar. '
             'Sıfır varyanslı bir sonuç, tüm olası oyuncularda riskin sıfır olduğunu göstermez.','',
             '## Denetim','',
             f'691.200 kararın izinleri, zaman sınırları, HMM posteriorları ve karşılaşma toplamları bağımsız olarak denetlendi. '
             f'{boundary} karar, CSV koordinatlarının yuvarlandığı geometri/zaman sınırına yakın olduğu için ikili geometri denetiminde belirsiz işaretlendi; diğer kararların isabeti yeniden hesaplandı. '
             'İlk karşılaşmada B2/B3 eşliği doğrulandı. Kaynak, model, ayar ve analiz dosyaları dondurulmuş özetleriyle eşleşti.', '',
             'Test sonuçları görüldükten sonra yapılacak geliştirmeler yeni sürüm sayılmalı ve bu seed’ler tekrar bağımsız test olarak sunulmamalıdır.']
    (root/'RESULTS_TR.md').write_text('\n'.join(report)+'\n',encoding='utf-8')
    audit=dict(status='passed',conditions=4800,fights=14400,decisions=n,late_completed_observations=late,geometry_ambiguous_rows=boundary,freeze_hashes='matched',first_fight_parity='passed',findings=findings)
    (root/'independent_audit.json').write_text(json.dumps(audit,indent=2),encoding='utf-8')
    print(json.dumps(audit));print(json.dumps(aggregate,indent=2))


def plot(path,rows):
    low=min(-.03,min(r['ci95_low'] for r in rows))-.01;high=max(.03,max(r['ci95_high'] for r in rows))+.01
    def x(v):return 240+(v-low)/(high-low)*650
    svg=['<svg xmlns="http://www.w3.org/2000/svg" width="1120" height="510" viewBox="0 0 1120 510">','<rect width="100%" height="100%" fill="#f5f7fb"/>',
         '<text x="45" y="55" font-family="Arial" font-size="29" font-weight="bold" fill="#14253b">Bağımsız seed testinde belleğin katkısı</text>',
         '<text x="45" y="94" font-family="Arial" font-size="17" fill="#516174">50 eşlenik seed · B3−B2 ilk 12 karar isabet farkı · Nokta ve %95 t aralığı</text>',
         f'<line x1="{x(0)}" x2="{x(0)}" y1="140" y2="345" stroke="#93a1b4" stroke-dasharray="5 5"/>']
    for i,r in enumerate(rows):
        y=200+i*110
        svg += [f'<text x="195" y="{y+7}" font-family="Arial" font-size="23" text-anchor="end">{r["scenario"]}</text>',
                f'<line x1="{x(r["ci95_low"])}" x2="{x(r["ci95_high"])}" y1="{y}" y2="{y}" stroke="#147e87" stroke-width="5"/>',
                f'<circle cx="{x(r["mean"])}" cy="{y}" r="8" fill="#147e87"/>',f'<text x="930" y="{y+7}" font-family="Arial" font-size="23">{r["mean"]*100:+.2f} puan</text>']
    for i in range(6):
        value=low+(high-low)*i/5
        svg.append(f'<text x="{x(value)}" y="390" text-anchor="middle" font-family="Arial" font-size="17">{value*100:+.1f}</text>')
    svg+=['<text x="45" y="450" font-family="Arial" font-size="16" fill="#516174">Dört oyuncu ailesi ve üç davranış düzeni her seed içinde eşit ağırlıklı ortalandı.</text>',
          '<text x="45" y="483" font-family="Arial" font-size="15" fill="#516174">Sentetik oyuncular; insan değerlendirmesi değildir. Kullanılan seed’ler artık geliştirme için bağımsız test sayılamaz.</text></svg>']
    path.write_text('\n'.join(svg),encoding='utf-8')


if __name__=='__main__':analyze(Path(sys.argv[1]))
