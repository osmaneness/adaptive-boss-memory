"""Independent audit of observation timing, fixed physics, refit and paired filter effects."""
import csv
import hashlib
import json
import math
import statistics as st
import sys
from collections import defaultdict
from pathlib import Path
from analyze_hmm_context import read, write, start


def analyze(root):
    previous=Path('Experiments/HmmTraining/20261116_195525')
    oldtrain=read(previous/'training_decisions.csv'); train=read(root/'training_decisions.csv')
    strict=read(Path('Experiments/ContextStudy/20261116_200155/validation_observations.csv'))
    raw=read(root/'validation_observations.csv'); replay=read(root/'replay.csv'); oldreplay=read(previous/'validation_replay.csv')
    models=[json.loads((root/n).read_text(encoding='utf-8-sig')) for n in ('sensing_only_model.json','refitted_model.json')]
    plan=json.loads((root/'plan.json').read_text(encoding='utf-8-sig'))
    assert set(plan['trainingSeeds']).isdisjoint(plan['validationSeeds'])
    assert len(train)==len(oldtrain)==46080 and len(raw)==len(strict)==len(replay)==len(oldreplay)==69120
    assert models[0]['observationPolicy']==models[1]['observationPolicy']=='outcome-close-v1'
    assert models[0]['transition']==models[1]['transition'] and models[0]['initial']==models[1]['initial']==[.5,.5]
    physics=('seed','family','schedule','scenario','window','mode','fight','decision','action','hit','select_time','resolve_time','complete_time',
             'dodge_start','dodge_complete','distance','select_x','select_y','resolve_x','resolve_y','planned_dodge_x','planned_dodge_y','response_latency','truth_kind','known_truth')
    familycoverage=defaultdict(lambda:[0,0,0,0]); validationcoverage=defaultdict(lambda:[0,0,0])
    for old,new in list(zip(oldtrain,train))+list(zip(strict,raw)):
        assert all(old[k]==new[k] for k in physics), 'Sensing change altered physical trajectories'
        assert new['impact_direction']==old['observed_direction']
        if old['observed_direction']!='0':assert old['observed_direction']==new['observed_direction']
        if new['observed_direction']!='0':
            assert float(new['select_time'])-.0001 <= float(new['dodge_start']) <= float(new['resolve_time'])+.0001
            assert float(new['dodge_complete'])<=float(new['complete_time'])+.0001
            assert abs(float(new['observation_time'])-float(new['dodge_complete']))<.0001
        if old['observed_direction']!=new['observed_direction']:
            assert old['observed_direction']=='0' and float(new['dodge_complete'])>float(new['resolve_time'])-.0001
    for old,new in zip(oldtrain,train):
        v=familycoverage[new['family']];v[0]+=1;v[1]+=old['observed_direction']!='0';v[2]+=new['observed_direction']!='0';v[3]+=old['observed_direction']!=new['observed_direction']
    for old,new in zip(strict,raw):
        v=validationcoverage[new['seed'],new['family']];v[0]+=1;v[1]+=old['observed_direction']!='0';v[2]+=new['observed_direction']!='0'
    coverage=[dict(family=f,n=v[0],strict_direction_rate=v[1]/v[0],extended_direction_rate=v[2]/v[0],new_directions=v[3]) for f,v in sorted(familycoverage.items())]
    write(root/'training_coverage.csv',coverage)
    write(root/'validation_coverage_by_seed.csv',[dict(seed=k[0],family=k[1],strict_rate=v[1]/v[0],extended_rate=v[2]/v[0]) for k,v in sorted(validationcoverage.items())])
    # Refit is independently reconstructed from the new training observations.
    counts=[1.]*6; transitions=[1.]*4; last={}
    for r in train:
        assert 201<=int(r['seed'])<=220 and r['known_truth']
        s=int(r['known_truth']);d=int(r['observed_direction']);counts[s*3+(0 if d>0 else 1 if d<0 else 2)]+=1
        key=tuple(r[k] for k in ('seed','family','schedule','scenario','mode','fight'))
        if key in last:transitions[last[key]*2+s]+=1
        last[key]=s
    for values,field,width in [(counts,'emission',3),(transitions,'transition',2)]:
        for s in range(2):
            total=sum(values[s*width:(s+1)*width])
            for j in range(width):assert abs(values[s*width+j]/total-models[1][field][s*width+j])<1e-12
    # Independent forward recursion: old strict stream and two extended-stream variants.
    posteriors={}; metrics=defaultdict(list)
    for old,r,q,oldq in zip(strict,raw,replay,oldreplay):
        key=tuple(r[k] for k in ('seed','family','schedule','scenario','mode','fight'))
        assert all(r[k]==q[k]==oldq[k] for k in ('seed','family','schedule','scenario','mode','fight','decision'))
        assert q['direction']==r['observed_direction'] and int(q['truth'])==(int(r['known_truth']) if r['known_truth'] else (-1 if r['truth_kind']=='unseen' else -2))
        priors=posteriors.get(key,[.5,.5,.5]);after=[]
        for i,name in enumerate(('strict','sensing','refitted')):
            m=models[1] if i==2 else models[0]
            d=int(old['observed_direction'] if i==0 else r['observed_direction']);o=0 if d>0 else 1 if d<0 else 2
            p=m['transition'][0]*priors[i]+m['transition'][2]*(1-priors[i])
            denominator=p*m['emission'][o]+(1-p)*m['emission'][3+o]
            p=p*m['emission'][o]/denominator;after.append(p)
            target=float(oldq['fitted_right'] if i==0 else q[name+'_right'])
            assert abs(p-target)<1e-12
            if r['known_truth']:
                y=int(r['known_truth'])==0
                for metric,value in [('accuracy',float((p>=.5)==y)),('brier',2*(p-y)**2)]:
                    metrics[r['seed'],r['family'],r['schedule'],name,metric].append(value)
        posteriors[key]=after
    seedmetrics={k:st.mean(v) for k,v in metrics.items()};summary=[]
    for family in sorted({r['family'] for r in raw}):
        for metric in ('accuracy','brier'):
            values={name:[st.mean(seedmetrics[str(seed),family,schedule,name,metric] for schedule in ('Stationary','AbruptReturn','GradualSwitch')) for seed in range(301,311)] for name in ('strict','sensing','refitted')}
            for name in ('sensing','refitted'):
                diffs=[b-a for a,b in zip(values['strict'],values[name])];delta=st.mean(diffs);half=2.262157*st.stdev(diffs)/math.sqrt(10)
                summary.append(dict(family=family,metric=metric,variant=name,n_seeds=10,strict=st.mean(values['strict']),value=st.mean(values[name]),delta=delta,ci95_low=delta-half,ci95_high=delta+half))
    write(root/'paired_summary.csv',summary)
    refit_effect=[]
    for family in sorted(familycoverage):
        for metric in ('accuracy','brier'):
            diffs=[st.mean(seedmetrics[str(seed),family,sch,'refitted',metric]-seedmetrics[str(seed),family,sch,'sensing',metric] for sch in ('Stationary','AbruptReturn','GradualSwitch')) for seed in range(301,311)]
            delta=st.mean(diffs);half=2.262157*st.stdev(diffs)/math.sqrt(10)
            refit_effect.append(dict(family=family,metric=metric,mean_refitted_minus_sensing=delta,ci95_low=delta-half,ci95_high=delta+half))
    write(root/'extra_refitting_effect.csv',refit_effect)
    write(root/'by_seed.csv',[dict(seed=k[0],family=k[1],schedule=k[2],variant=k[3],metric=k[4],value=v) for k,v in seedmetrics.items()])
    # Interactive B0/B1 trajectories must retain exactly the same geometry/reward traces.
    baseline=read(previous/'FittedDevelopment'/'decisions.csv')
    changes=[]
    for folder,variant in [('SensingDevelopment','sensing'),('RefittedDevelopment','refitted')]:
        current=read(root/folder/'decisions.csv');assert len(current)==len(baseline)==124416
        selected=[k for k in physics if k not in ('window',)]
        def unaffected(rows):return [tuple(r[k] for k in selected) for r in rows if r['mode'] in ('B0_Rules','B1_SWUCB')]
        assert unaffected(current)==unaffected(baseline)
        for old,new in zip(read(previous/'FittedDevelopment'/'paired_effects.csv'),read(root/folder/'paired_effects.csv')):
            assert all(old[k]==new[k] for k in ('family','schedule','scenario','window'))
            changes.append(dict(variant=variant,family=old['family'],schedule=old['schedule'],scenario=old['scenario'],window=old['window'],strict_memory_effect=float(old['mean_B3_minus_B2']),new_memory_effect=float(new['mean_B3_minus_B2'])))
    write(root/'memory_effect_comparison.csv',changes)
    groups=defaultdict(list)
    for variant,folder in [('strict',previous/'FittedDevelopment'),('sensing',root/'SensingDevelopment'),('refitted',root/'RefittedDevelopment')]:
        for r in read(folder/'fights.csv'):
            if r['fight']=='3' and r['mode'] in ('B2_HMM','B3_HMM_Memory'):
                groups[variant,r['family'],r['scenario'],r['seed'],r['mode']].append(int(r['early_hits'])/int(r['early_count']))
    macro=[]
    for family in sorted(familycoverage):
        for scenario in ('ABA','ABC'):
            effects={variant:[st.mean(groups[variant,family,scenario,str(seed),'B3_HMM_Memory'])-st.mean(groups[variant,family,scenario,str(seed),'B2_HMM']) for seed in (101,102,103)] for variant in ('strict','sensing','refitted')}
            for variant in ('sensing','refitted'):
                diffs=[b-a for a,b in zip(effects['strict'],effects[variant])];delta=st.mean(diffs);half=4.302653*st.stdev(diffs)/math.sqrt(3)
                macro.append(dict(family=family,scenario=scenario,variant=variant,n_seeds=3,strict_memory_effect=st.mean(effects['strict']),new_memory_effect=st.mean(effects[variant]),delta=delta,ci95_low=delta-half,ci95_high=delta+half))
    write(root/'memory_macro_summary.csv',macro)
    memory_report=['# Belleğin katkısı — ikincil geliştirme özeti','','Üç seed (101–103). Her seed içinde üç davranış düzeni ve üç pencere eşit ağırlıklı ortalandı. '
                   'Ölçüt üçüncü karşılaşmanın ilk 12 kararında B3−B2 isabet farkıdır. Fark, yeni gözlem yönteminin bellek katkısını ne kadar değiştirdiğidir; '
                   'HMM tanıma doğruluğu değildir. Aralıklar seed düzeyinde eşlenik %95 t aralıklarıdır. Çoklu karşılaştırma düzeltmesi yoktur.', '',
                   '| Oyuncu | Senaryo | Sürüm | Önce bellek katkısı | Sonra | Değişim [%95 aralık], yüzde puan |','|---|---|---|---:|---:|---:|']
    for r in macro:
        memory_report.append(f"| {r['family']} | {r['scenario']} | {r['variant']} | {r['strict_memory_effect']*100:+.2f} | {r['new_memory_effect']*100:+.2f} | {r['delta']*100:+.2f} [{r['ci95_low']*100:+.2f}, {r['ci95_high']*100:+.2f}] |")
    memory_report+=['','Bu ortalama farklı koşulları özetler; ayrıntılı koşul farkları memory_effect_comparison.csv dosyasında tutulur. '
                    'Üç seed geniş bir genelleme için yeterli değildir. Sıfır genişlikli aralıklar popülasyon belirsizliğinin sıfır olduğunu göstermez.']
    (root/'MEMORY_RESULTS_TR.md').write_text('\n'.join(memory_report)+'\n',encoding='utf-8')
    figures=root/'figures';figures.mkdir(exist_ok=True)
    chart(figures/'direction_coverage.svg',coverage,False)
    acc=[dict(family=f,strict_direction_rate=next(r['strict'] for r in summary if r['family']==f and r['metric']=='accuracy'),
              extended_direction_rate=next(r['value'] for r in summary if r['family']==f and r['metric']=='accuracy' and r['variant']=='refitted'),new_directions=0) for f in sorted(familycoverage)]
    chart(figures/'strategy_accuracy.svg',acc,True)
    report=['# Tamamlanan geç kaçınmalar — geliştirme çalışması','',
            '## Yapılan geliştirme','',
            'Kaçınma vuruştan önce başlamışsa ve mevcut 0,2 saniyelik sonuç evresi bitmeden tamamlanmışsa, gerçekleşmiş yatay yer değiştirme HMM’ye verilebilir. '
            'Sonuç evresi sonrasındaki hareket, planlanan yön veya gerçek strateji filtreye verilmez. Hasar hâlâ vuruş anında hesaplanır. '
            'Uyarı, hasar, toparlanma ve yeni saldırı zamanları değiştirilmedi. Bu, gözlem protokolünün açık bir değişikliğidir.','',
            '- Eski gözlem penceresi + önceki öğrenilmiş HMM temel alındı.',
            '- Yalnız yeni gözlem penceresi + eski parametreler ayrı karşılaştırıldı.',
            '- Yeni gözlem penceresi + yeniden kestirilmiş emisyonlar karşılaştırıldı.',
            '- Geçiş ve başlangıç dağılımları aynı kaldı; saldırıya bağlı matris bu aşamada kullanılmadı.',
            '- Eğitim: 201–220, 46.080 karar. Geliştirme doğrulaması: 301–310, 69.120 sabit gözlem izi.',
            '- İki etkileşimli sürüm toplam 5.184 karşılaşma ve 248.832 kararla çalıştırıldı; önceki temel sonuçlar yeniden kullanıldı.','',
            '## Gözlem kazanımı — eğitim kayıtları','',
            '| Oyuncu | Önce yön gözlendi | Sonra yön gözlendi | Ek yön gözlemi |','|---|---:|---:|---:|']
    for r in coverage:report.append(f"| {r['family']} | %{100*r['strict_direction_rate']:.2f} | %{100*r['extended_direction_rate']:.2f} | {r['new_directions']} |")
    report+=['','## Aynı fiziksel izlerde HMM karşılaştırması','',
             '10 seed üzerinde eşlenik karşılaştırma. Her seed içinde üç davranış düzeni eşit ağırlıklı; yalnız bilinen A/B durumları. '
             'Belirsiz geçişler ve C doğruluk/Brier hesabında dışarıda. Fark yeni sürüm eksi eski sürüm; aralık %95 Student t. Çoklu karşılaştırma düzeltmesi yok.','',
             '| Oyuncu | Sürüm | Ölçüt | Önce | Sonra | Fark [%95 aralık] |','|---|---|---|---:|---:|---:|']
    for r in summary:
        scale=100 if r['metric']=='accuracy' else 1
        report.append(f"| {r['family']} | {r['variant']} | {r['metric']} | {r['strict']*scale:.3f} | {r['value']*scale:.3f} | {r['delta']*scale:+.3f} [{r['ci95_low']*scale:+.3f}, {r['ci95_high']*scale:+.3f}] |")
    report+=['','Yavaş/gürültülü oyuncuda doğruluk %68,04’ten yalnız yeni gözlemle %77,44’e, yeni gözlem ve yeniden eğitimle %77,41’e çıktı. '
             'Bu koşulda kazanımın çoğu daha fazla tamamlanmış yönün gözlenmesinden geliyor. Yeniden eğitimin ek etkileri extra_refitting_effect.csv dosyasında. '
             'Hızlı oyuncuda yeniden eğitimle doğruluk %96,33’ten %95,99’a düştü; her koşulda iyileşme yok.', '',
             'Belleğin boss isabetine katkısı ayrıca MEMORY_RESULTS_TR.md ve memory_macro_summary.csv dosyalarında özetlendi. '
             'Durum tanıma doğruluğu, belleğin katkısı ve toplam boss isabeti aynı ölçüt değildir.', '',
             '## Denetim ve sınırlılıklar','',
             'Bağımsız Python denetimi yeni parametre sayımlarını ve üç filtrenin posteriorlarını yeniden üretti. '
             'B0/B1 için eğitim ve doğrulamadaki tüm fiziksel izler ve isabetler eski kayıtlarla aynı. '
             'Ek yönlerin vuruştan önce başlamış, vuruştan sonra ve sonuç kapanışından önce tamamlanmış kaçınmalardan geldiği doğrulandı.', '',
             '301–310 seed’leri önceki geliştirmelerde incelendi; bu sonuçlar yeni bağımsız nihai test değildir. '
             'İnsan verisi yoktur. Daha fazla doğru yön gözlemek, boss isabeti veya bellek faydasının aynı ölçüde arttığını göstermez. '
             'Etkileşimli bellek etkileri memory_effect_comparison.csv dosyasında; her hücre yalnız 3 geliştirme seed’i içerir. '
             'Oynanabilir arenada ölümle erken biten karşılaşma, geç kanıt gelmeden kapanabilir; o durumda gelecekteki hareket kullanılmaz.', '',
             'Sonraki adım: gelişmiş gözlem kuralıyla pencere ve model seçimini geliştirme verisinde sabitlemek; daha önce kullanılmamış seed’lerle nihai test protokolünü oluşturmak.']
    (root/'RESULTS_TR.md').write_text('\n'.join(report)+'\n',encoding='utf-8')
    result=dict(status='passed',training_decisions=46080,validation_decisions=69120,interactive_fights=5184,interactive_decisions=248832,physics_and_hit_regression='unchanged',posterior_recursions='all three reproduced',new_observations='completed by existing outcome close')
    (root/'independent_timing_audit.json').write_text(json.dumps(result,indent=2),encoding='utf-8')
    sources=list(Path('Assets/Thesis').rglob('*.cs'))+[Path(__file__),Path('Experiments/audit_diversity.py'),root/'sensing_only_model.json',root/'refitted_model.json']
    (root/'artifact_hashes.json').write_text(json.dumps({p.as_posix():hashlib.sha256(p.read_bytes()).hexdigest() for p in sources},indent=2),encoding='utf-8')
    print(json.dumps(result));print(json.dumps(coverage,indent=2));print(json.dumps(summary,indent=2))


def chart(path,rows,accuracy):
    title='Geç tamamlanan kaçınmalarla strateji tanıma' if accuracy else 'Gözlem penceresi kaçınma yönlerini geri kazandırıyor'
    subtitle='10 geliştirme doğrulama seed’i · Yeni pencere ve yeniden eğitilmiş HMM' if accuracy else '46.080 eğitim kararı · Yalnız gerçekten tamamlanmış yatay hareketler'
    bits=start(title,subtitle)
    for j in range(6):
        x=220+j*160
        bits += [f'<line x1="{x}" x2="{x}" y1="130" y2="530" stroke="#dce2ec"/>',f'<text x="{x}" y="560" text-anchor="middle" font-family="Arial" font-size="16">{j*20}%</text>']
    for i,r in enumerate(rows):
        y=140+i*95
        bits.append(f'<text x="200" y="{y+35}" text-anchor="end" font-family="Arial" font-size="18">{r["family"]}</text>')
        for j,(key,color) in enumerate([('strict_direction_rate','#8193aa'),('extended_direction_rate','#147e87')]):
            value=r[key]*100;bar=value*8
            bits += [f'<rect x="220" y="{y+j*34}" width="{bar}" height="25" rx="4" fill="{color}"/>',f'<text x="{228+bar}" y="{y+j*34+19}" font-family="Arial" font-size="17">{value:.2f}%</text>']
    bits+=['<text x="220" y="600" font-family="Arial" font-size="17" fill="#8193aa">■ Önce</text>', '<text x="420" y="600" font-family="Arial" font-size="17" fill="#147e87">■ Sonra</text>']
    footer='Bilinen A/B durumları; üç davranış düzeni eşit ağırlıklı. Aralıklar sonuç tablosunda; nihai test değildir.' if accuracy else 'Hasar ve saldırı zamanları aynı. Vuruştan sonra başlayan veya sonuç evresinden sonra tamamlanan hareket dışarıda.'
    bits.append(f'<text x="45" y="632" font-family="Arial" font-size="14" fill="#516174">{footer}</text></svg>')
    path.write_text('\n'.join(bits),encoding='utf-8')


if __name__=='__main__':analyze(Path(sys.argv[1]))
