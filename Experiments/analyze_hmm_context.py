"""Audit action-conditioned HMM counts and replay; report exploratory seed-level effects."""
import csv
import json
import math
import statistics as st
import sys
from collections import defaultdict
from html import escape
from pathlib import Path


def read(p):
    with p.open(encoding='utf-8-sig', newline='') as f:
        return list(csv.DictReader(f))


def write(p, rows):
    with p.open('w', encoding='utf-8', newline='') as f:
        w=csv.DictWriter(f,fieldnames=list(rows[0])); w.writeheader(); w.writerows(rows)


def analyze(root, training):
    plan=json.loads((root/'plan.json').read_text(encoding='utf-8-sig'))
    models=[json.loads((root/name).read_text(encoding='utf-8-sig')) for name in ('pooled_model.json','context_model.json')]
    train=read(training/'training_decisions.csv'); raw=read(root/'validation_observations.csv'); replay=read(root/'replay.csv')
    assert len(train)==46080 and len(raw)==len(replay)==69120
    assert set(plan['trainingSeeds']).isdisjoint(plan['validationSeeds'])
    assert {int(r['seed']) for r in train}==set(plan['trainingSeeds'])
    assert {int(r['seed']) for r in raw}==set(plan['validationSeeds'])
    assert models[0]['transition']==models[1]['transition'] and models[0]['initial']==models[1]['initial']
    counts=[0]*30; neutral=defaultdict(list); reasons=defaultdict(lambda: defaultdict(int)); latencies=defaultdict(list)
    for r in train:
        a,s,d=int(r['action']),int(r['known_truth']),int(r['observed_direction'])
        assert s in (0,1)
        counts[a*6+s*3+(0 if d>0 else 1 if d<0 else 2)]+=1
        neutral[r['family'],a].append(d==0)
        latencies[r['family']].append(float(r['response_latency']))
        if d:
            reason='horizontal_completed'
        elif float(r['planned_dodge_x'])==0:
            reason='no_horizontal_response_planned'
        elif float(r['dodge_complete'])<0 or float(r['dodge_complete'])>float(r['resolve_time'])+.0001:
            reason='horizontal_not_finished_at_impact'
        else:
            reason='completed_without_horizontal_displacement'
        reasons[r['family']][reason]+=1
    for a in range(5):
        for s in range(2):
            start=a*6+s*3; total=sum(counts[start:start+3])
            for o in range(3):
                assert abs(models[1]['actionEmission'][start+o]-(counts[start+o]+30*models[0]['emission'][s*3+o])/(total+30))<1e-12
    write(root/'neutral_by_family_attack.csv',[dict(family=k[0],action=k[1],n=len(v),neutral_rate=st.mean(v)) for k,v in sorted(neutral.items())])
    write(root/'observation_reasons.csv',[dict(family=f,reason=k,n=v,rate=v/sum(rs.values())) for f,rs in sorted(reasons.items()) for k,v in sorted(rs.items())])
    keyfields=('seed','family','schedule','scenario','mode','fight')
    previous={}; metrics=defaultdict(list); traces=defaultdict(list)
    old=read(training/'validation_replay.csv')
    assert len(old)==len(raw)
    for r,q,oldr in zip(raw,replay,old):
        assert all(r[k]==q[k]==oldr[k] for k in keyfields+('decision',))
        assert q['observation']==r['observed_direction']==oldr['observed_direction']
        assert int(q['truth'])==(int(r['known_truth']) if r['known_truth'] else (-1 if r['truth_kind']=='unseen' else -2))
        key=tuple(r[k] for k in keyfields); priors=previous.get(key,[.5,.5]); updated=[]
        for i,name in enumerate(('pooled','context')):
            m=models[i]; prior=priors[i]; a,d=int(r['action']),int(r['observed_direction']); o=0 if d>0 else 1 if d<0 else 2
            p=m['transition'][0]*prior+m['transition'][2]*(1-prior)
            emissions=m['emission'] if i==0 else m['actionEmission']; offset=0 if i==0 else a*6
            likelihood=p*emissions[offset+o]+(1-p)*emissions[offset+3+o]
            right=p*emissions[offset+o]/likelihood; updated.append(right)
            assert abs(right-float(q[name+'_right']))<1e-12
            if i==0: assert abs(right-float(oldr['fitted_right']))<1e-12
            if r['known_truth']:
                y=int(r['known_truth'])==0
                for metric,value in [('accuracy',float((right>=.5)==y)),('brier',2*(right-y)**2)]:
                    metrics[r['seed'],r['family'],r['schedule'],name,metric].append(value)
            metrics[r['seed'],r['family'],r['schedule'],name,'observation_nll'].append(-math.log(likelihood))
        previous[key]=updated; traces[key].append(q)
    # A run of three correct, confident decisions within the first 8 decisions after a change.
    detection=defaultdict(list)
    for key,rows in traces.items():
        for i in range(1,len(rows)):
            truth=int(rows[i]['truth'])
            if truth<0 or truth==int(rows[i-1]['truth']): continue
            interval=[]
            for q in rows[i:i+8]:
                if int(q['truth'])!=truth: break
                interval.append(q)
            for name in ('pooled','context'):
                streak=0; detected=False
                for q in interval:
                    p=float(q[name+'_right']); good=(p>=.5)==(truth==0) and max(p,1-p)>=.8
                    streak=streak+1 if good else 0
                    if streak>=3: detected=True;break
                detection[key[0],key[1],key[2],name,'detected_within8'].append(float(detected))
    metrics.update(detection)
    seedmetrics={k:st.mean(v) for k,v in metrics.items()}; summary=[]
    for family in sorted({r['family'] for r in raw}):
        for metric in ('accuracy','brier','observation_nll','detected_within8'):
            schedules=('AbruptReturn','GradualSwitch') if metric=='detected_within8' else ('Stationary','AbruptReturn','GradualSwitch')
            values={name:[st.mean(seedmetrics[str(seed),family,sch,name,metric] for sch in schedules) for seed in plan['validationSeeds']] for name in ('pooled','context')}
            differences=[b-a for a,b in zip(values['pooled'],values['context'])]
            delta=st.mean(differences); half=2.262157*st.stdev(differences)/math.sqrt(len(differences))
            summary.append(dict(family=family,metric=metric,n_seeds=10,pooled=st.mean(values['pooled']),context=st.mean(values['context']),delta=delta,ci95_low=delta-half,ci95_high=delta+half))
    write(root/'paired_summary.csv',summary)
    write(root/'by_seed.csv',[dict(seed=k[0],family=k[1],schedule=k[2],model=k[3],metric=k[4],value=v) for k,v in seedmetrics.items()])
    baseline=read(training/'FittedDevelopment'/'decisions.csv'); current=read(root/'ContextDevelopment'/'decisions.csv')
    cols=('seed','family','schedule','scenario','window','mode','fight','decision','action','hit','observed_direction','resolve_x','resolve_y')
    assert len(baseline)==len(current)==124416
    def unaffected(rs): return [tuple(r[k] for k in cols) for r in rs if r['mode'] in ('B0_Rules','B1_SWUCB')]
    assert unaffected(baseline)==unaffected(current)
    pairs=[read(p/'paired_effects.csv') for p in [training/'FittedDevelopment',root/'ContextDevelopment']]
    changes=[]
    for old,new in zip(*pairs):
        assert all(old[k]==new[k] for k in ('family','schedule','scenario','window'))
        if old['mean_B3_minus_B2']!=new['mean_B3_minus_B2']:
            changes.append(dict(family=old['family'],schedule=old['schedule'],scenario=old['scenario'],window=old['window'],pooled_memory_effect=float(old['mean_B3_minus_B2']),context_memory_effect=float(new['mean_B3_minus_B2'])))
    if changes:write(root/'changed_memory_effects.csv',changes)
    figures=root/'figures';figures.mkdir(exist_ok=True)
    heatmap(figures/'neutral_observations.svg',neutral)
    forest(figures/'accuracy_difference.svg',[r for r in summary if r['metric']=='accuracy'])
    report=['# Saldırı bağlamı ve gözlem eksikliği — geliştirme çalışması','',
            '## Tamamlanan işler','',
            '- Önceki 46.080 eğitim kararında nötr gözlemler oyuncu ailesi, saldırı ve tamamlanma zamanına göre incelendi.',
            '- Saldırıya bağlı beş emisyon matrisi eklendi. Geçiş ve başlangıç olasılıkları önceki modelle aynı kaldı.',
            '- Hücreler, eğitimden kestirilmiş ortak emisyona önceden sabitlenen 30 gözlem ağırlığıyla yaklaştırıldı.',
            '- Modele yalnız tamamlanan saldırının türü ve gözlenen kaçınma yönü giriyor. Gerçek strateji, oyuncu ailesi, planlanan hareket, tepki gecikmesi veya ödül filtre girdisi değil.',
            '- 69.120 aynı doğrulama gözleminde ortak ve saldırıya bağlı filtre karşılaştırıldı. Ardından 2.592 geliştirme karşılaşması / 124.416 karar işlendi.',
            '- Bağımsız denetim parametreleri ve iki filtrenin tüm posteriorlarını yeniden üretti; B0/B1 dövüş izleri değişmedi.','',
            '## Nötr gözlemler','',
            'Nötr gözlem, savunmacı strateji veya kaçınma istememe anlamına gelmez. Zamanında tamamlanmayan yatay kaçınmalar da nötrdür. '
            'Aşağıdaki ayrım yalnız simülasyon tanısıdır; planlanan hareket filtreye verilmez. Saldırı türleri oyuncu konumu ve politika tarafından seçildiğinden oranlar nedensel etki kanıtı değildir.','',
            '| Oyuncu | Yatay tamamlandı | Yatay tepki planlanmadı | Darbeye yetişmedi | Tamamlandı, yatay yer değiştirme yok |',
            '|---|---:|---:|---:|---:|']
    for f,rs in sorted(reasons.items()):
        report.append('| '+f+' | '+' | '.join(f'{100*rs[k]/sum(rs.values()):.2f}%' for k in ('horizontal_completed','no_horizontal_response_planned','horizontal_not_finished_at_impact','completed_without_horizontal_displacement'))+' |')
    report+=['','## Eşlenik filtre sonuçları','',
             '10 seed; her seed içinde üç davranış düzeni eşit ağırlıklı. Bilinen A/B etiketleri; belirsiz geçiş ve C doğruluk/Brier hesabında yok. '
             'Fark saldırıya bağlı model eksi ortak modeldir. %95 Student t aralıkları keşifseldir; çoklu karşılaştırma düzeltmesi yoktur.','',
             '| Oyuncu | Ölçüt | Ortak | Saldırıya bağlı | Fark [%95 aralık] |','|---|---|---:|---:|---:|']
    for r in summary:
        if r['metric'] not in ('accuracy','brier','detected_within8'): continue
        scale=1 if r['metric']=='brier' else 100
        report.append(f"| {r['family']} | {r['metric']} | {r['pooled']*scale:.3f} | {r['context']*scale:.3f} | {r['delta']*scale:+.3f} [{r['ci95_low']*scale:+.3f}, {r['ci95_high']*scale:+.3f}] |")
    report+=['', 'Genel doğruluk artışı görülmedi: AttackAware yaklaşık +0,08, FastConsistent −0,24, Reference −0,30 ve SlowNoisy −1,06 yüzde puan değişti. '
             'Saldırı bağlamı, zamanında tamamlanmayan gözlemlerin eksikliğini gidermedi. AttackAware değişim tanıma oranındaki artış ikincil ve keşifsel bir bulgudur.', '',
             'Değişim tanıma: değişimden sonraki en çok 8 kararda %80 güvenle 3 ardışık doğru tahmin. Tanınmayanlar sıfır olarak tutuldu. '
             'Kademeli düzende bilinen bölgeye giriş, ani düzende gerçek etiket değişimi ölçülür; bunlar aynı olay türü değildir.','',
             f'B3−B2 ilk 12 karar bellek etkisi 72 geliştirme hücresinin {len(changes)} tanesinde değişti. Ayrıntılar changed_memory_effects.csv dosyasında; '
             'her hücre yalnız 3 seed içerir. HMM doğruluğu ve boss isabeti ayrı ölçütlerdir.','',
             '## Yorum sınırı ve sonraki adım','',
             '301–310 doğrulama seed’leri önceki aşamada incelendi. Bu çalışma geliştirme karşılaştırmasıdır; yeni bağımsız nihai test değildir. '
             'Ayarlar bu sonuçlara göre seçilmedi ve yeni model varsayılan sahneye atanmadı. '
             'Saldırıya göre emisyon, oyuncu hızına bağlı eksik gözlemi tek başına çözmeyebilir. '
             'İnsan verisi veya genel başarı kanıtı yoktur. Sonraki adım eksik/zamanına yetişmeyen gözlemleri açıkça modellemek ve nihai testten önce protokolü sabitlemektir.']
    (root/'RESULTS_TR.md').write_text('\n'.join(report)+'\n',encoding='utf-8')
    audit=dict(status='passed',training=46080,validation=69120,development=124416,posterior_replay='reproduced',previous_pooled_replay='unchanged',B0_B1_trajectories='unchanged',changed_memory_cells=len(changes))
    (root/'independent_context_audit.json').write_text(json.dumps(audit,indent=2),encoding='utf-8')
    print(json.dumps(audit));print(json.dumps(summary,indent=2))


def start(title,subtitle):
    return ['<svg xmlns="http://www.w3.org/2000/svg" width="1160" height="650" viewBox="0 0 1160 650">',
            '<rect width="100%" height="100%" fill="#f5f7fb"/>',
            f'<text x="45" y="52" font-family="Arial" font-size="28" font-weight="bold" fill="#14253b">{escape(title)}</text>',
            f'<text x="45" y="88" font-family="Arial" font-size="17" fill="#516174">{escape(subtitle)}</text>']


def heatmap(path,groups):
    bits=start('HMM’ye ulaşan nötr gözlemler','46.080 eğitim kararı · Nötr = tamamlanmış yatay kaçınma gözlenmedi')
    labels=['Sağ hedef','Sol hedef','Alan darbesi','Doğrusal','Konum darbesi']
    for j,label in enumerate(labels):
        bits.append(f'<text x="{290+j*170}" y="145" text-anchor="middle" font-family="Arial" font-size="18">{label}</text>')
    for i,family in enumerate(sorted({k[0] for k in groups})):
        y=170+i*95
        bits.append(f'<text x="190" y="{y+43}" text-anchor="end" font-family="Arial" font-size="18">{family}</text>')
        for a in range(5):
            p=st.mean(groups[family,a]); color=f'rgb({int(229-200*p)},{int(240-130*p)},{int(244-110*p)})'
            x=210+a*170
            bits += [f'<rect x="{x}" y="{y}" width="158" height="78" rx="6" fill="{color}"/>',
                     f'<text x="{x+79}" y="{y+35}" text-anchor="middle" font-family="Arial" font-size="23" fill="{ "white" if p>.6 else "#14253b" }">%{p*100:.1f}</text>',
                     f'<text x="{x+79}" y="{y+60}" text-anchor="middle" font-family="Arial" font-size="14" fill="{ "white" if p>.6 else "#516174" }">n={len(groups[family,a])}</text>']
    bits += ['<text x="45" y="600" font-family="Arial" font-size="16" fill="#516174">Yavaş tepkilerde yatay kaçınma darbe anına yetişmeyebilir; nötr gözlem tek bir davranış değildir.</text>',
             '<text x="45" y="629" font-family="Arial" font-size="14" fill="#516174">Gözlemsel oranlar; saldırıların nedensel etkisi olarak yorumlanmamalıdır.</text></svg>']
    path.write_text('\n'.join(bits),encoding='utf-8')


def forest(path,rows):
    bits=start('Saldırı türünü bilmek strateji tanımayı iyileştiriyor mu?','Saldırıya bağlı HMM − ortak HMM · 10 seed · Eşlenik %95 t aralığı · Geliştirme karşılaştırması')
    low=min(-1,min(r['ci95_low']*100 for r in rows))-1; high=max(1,max(r['ci95_high']*100 for r in rows))+1
    def x(v):return 240+680*(v-low)/(high-low)
    bits.append(f'<line x1="{x(0)}" x2="{x(0)}" y1="140" y2="530" stroke="#93a1b4" stroke-dasharray="5 5"/>')
    for i,r in enumerate(rows):
        y=185+i*95; a,b=x(r['ci95_low']*100),x(r['ci95_high']*100);center=x(r['delta']*100)
        bits += [f'<text x="200" y="{y+6}" text-anchor="end" font-family="Arial" font-size="19">{r["family"]}</text>',
                 f'<line x1="{a}" x2="{b}" y1="{y}" y2="{y}" stroke="#147e87" stroke-width="4"/>',
                 f'<circle cx="{center}" cy="{y}" r="7" fill="#147e87"/>',
                 f'<text x="950" y="{y+6}" font-family="Arial" font-size="19">{r["delta"]*100:+.2f} puan</text>']
    for i in range(6):
        v=low+(high-low)*i/5
        bits.append(f'<text x="{x(v)}" y="557" text-anchor="middle" font-family="Arial" font-size="16">{v:+.1f}</text>')
    bits+=['<text x="240" y="601" font-family="Arial" font-size="16" fill="#516174">Negatif: ortak model daha doğru. Pozitif: saldırıya bağlı model daha doğru.</text>',
           '<text x="45" y="631" font-family="Arial" font-size="14" fill="#516174">Doğrulama seed’leri yeniden kullanıldı; nihai test değildir. Çoklu karşılaştırma düzeltmesi yoktur.</text></svg>']
    path.write_text('\n'.join(bits),encoding='utf-8')


if __name__=='__main__':
    analyze(Path(sys.argv[1]),Path(sys.argv[2]))
