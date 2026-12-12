"""Independent count/replay audit and presentation figures. Stdlib only; SVG output."""
import csv
import hashlib
import json
import math
import statistics as st
import sys
from collections import defaultdict
from html import escape
from pathlib import Path


def read(path):
    with path.open(encoding='utf-8-sig', newline='') as f:
        return list(csv.DictReader(f))


def summarize(root, baseline):
    manifest = json.loads((root / 'split_manifest.json').read_text(encoding='utf-8-sig'))
    raw = (root / 'hmm_fitted.json').read_text(encoding='utf-8-sig')
    model = json.loads(raw)
    assert hashlib.sha256(raw.encode()).hexdigest() == manifest['modelSha256']
    assert set(manifest['trainingSeeds']).isdisjoint(manifest['validationSeeds'])
    assert set(manifest['trainingSeeds']).isdisjoint({101, 102, 103})
    train = read(root / 'training_decisions.csv')
    replay = read(root / 'validation_replay.csv')
    assert len(train) == manifest['trainingDecisions'] == 46080
    assert len(replay) == manifest['validationDecisions'] == 69120
    assert {int(r['seed']) for r in train} == set(manifest['trainingSeeds'])
    assert {int(r['seed']) for r in replay} == set(manifest['validationSeeds'])
    t, e, previous = [1.] * 4, [1.] * 6, {}
    for r in train:
        assert r['scenario'] == 'ABA' and r['schedule'] in ('Stationary', 'AbruptReturn')
        assert r['mode'] in ('B0_Rules', 'B1_SWUCB')
        s, d = int(r['known_truth']), int(r['observed_direction'])
        o = 0 if d > 0 else 1 if d < 0 else 2
        e[3 * s + o] += 1
        key = tuple(r[k] for k in ('seed', 'family', 'schedule', 'mode', 'scenario', 'window', 'fight'))
        if key in previous:
            ps, pd = previous[key]
            assert int(r['decision']) == pd + 1
            t[ps * 2 + s] += 1
        previous[key] = s, int(r['decision'])
    for values, fitted, width in [(t, model['transition'], 2), (e, model['emission'], 3)]:
        for row in range(2):
            total = sum(values[row * width:(row + 1) * width])
            for col in range(width):
                assert abs(values[row * width + col] / total - fitted[row * width + col]) < 1e-12
    # Recompute both forward filters from only observations; labels never enter the recursion.
    pilots = dict(transition=[.94, .06, .06, .94], emission=[.75, .10, .15, .10, .75, .15])
    state, metrics = {}, defaultdict(list)
    for r in replay:
        key = tuple(r[k] for k in ('seed', 'family', 'schedule', 'scenario', 'mode', 'fight'))
        prior = state.get(key, [.5, .5])
        d = int(r['observed_direction']); o = 0 if d > 0 else 1 if d < 0 else 2
        updated = []
        for i, (name, m) in enumerate([('pilot', pilots), ('fitted', model)]):
            p = m['transition'][0] * prior[i] + m['transition'][2] * (1 - prior[i])
            probability = p * m['emission'][o] + (1 - p) * m['emission'][3 + o]
            posterior = p * m['emission'][o] / probability
            assert abs(posterior - float(r[name + '_right'])) < 1e-12
            assert abs(-math.log(probability) - float(r[name + '_observation_nll'])) < 1e-12
            updated.append(posterior)
            truth = int(r['truth'])
            if truth >= 0:
                y = 1 if truth == 0 else 0
                for metric, value in [('accuracy', float((posterior >= .5) == (truth == 0))),
                                      ('brier', 2 * (posterior-y)**2),
                                      ('state_log_loss', -math.log(max(1e-12, posterior if y else 1-posterior)))]:
                    metrics[r['seed'], r['family'], r['schedule'], name, metric].append(value)
            metrics[r['seed'], r['family'], r['schedule'], name, 'observation_nll'].append(-math.log(probability))
        state[key] = updated
    # Independent unit is seed, balanced averaging across each family's three schedules.
    seed_metrics = {key: st.mean(values) for key, values in metrics.items()}
    summary = []
    for family in sorted({r['family'] for r in replay}):
        for metric in ('accuracy', 'brier', 'state_log_loss', 'observation_nll'):
            by_model = {}
            for name in ('pilot', 'fitted'):
                by_model[name] = [st.mean(seed_metrics[str(seed), family, schedule, name, metric]
                                          for schedule in ('Stationary', 'AbruptReturn', 'GradualSwitch'))
                                  for seed in manifest['validationSeeds']]
            diffs = [b-a for a,b in zip(by_model['pilot'], by_model['fitted'])]
            delta = st.mean(diffs); half = 2.262157 * st.stdev(diffs) / math.sqrt(len(diffs))
            summary.append(dict(family=family, metric=metric, n_seeds=len(diffs), pilot=st.mean(by_model['pilot']),
                                fitted=st.mean(by_model['fitted']), delta=delta, ci95_low=delta-half, ci95_high=delta+half))
    with (root / 'validation_summary.csv').open('w', encoding='utf-8', newline='') as f:
        w=csv.DictWriter(f, fieldnames=list(summary[0])); w.writeheader(); w.writerows(summary)
    new = read(root / 'FittedDevelopment' / 'decisions.csv'); old = read(baseline / 'decisions.csv')
    keys = ['seed','window','scenario','mode','fight','decision','action','allowed','observed_direction','hit',
            'select_time','resolve_time','complete_time','select_x','select_y','resolve_x','resolve_y']
    assert len(new) == len(old) == 124416
    # HMM fitting must never affect the HMM-independent B0/B1 decisions or outcomes.
    def fingerprint(rows):
        return [tuple(r[k] for k in keys) for r in rows if r['mode'] in ('B0_Rules','B1_SWUCB')]
    assert fingerprint(new) == fingerprint(old)
    old_pairs = read(baseline / 'paired_effects.csv'); new_pairs = read(root / 'FittedDevelopment' / 'paired_effects.csv')
    changed_cells=sum(abs(float(a['mean_B3_minus_B2'])-float(b['mean_B3_minus_B2']))>1e-8 for a,b in zip(old_pairs,new_pairs))
    figs=root/'figures'; figs.mkdir(exist_ok=True)
    for metric,title,scale in [('accuracy','HMM strateji tanıma doğruluğu',100),('brier','HMM olasılık hatası (Brier; düşük daha iyi)',1)]:
        rows=[r for r in summary if r['metric']==metric]
        bars_svg(figs/(metric+'.svg'),title,rows,scale)
    # One held-out trace, chosen by fixed identifiers rather than by performance.
    trace=[r for r in replay if r['seed']=='301' and r['family']=='Reference' and r['schedule']=='AbruptReturn'
           and r['scenario']=='ABA' and r['mode']=='B0_Rules' and r['fight']=='1']
    trace_svg(figs/'tracking_example.svg',trace)
    report=['# HMM parametre kestirimi — ilk sonuçlar', '',
            '16 Kasım 2026. Sentetik oyuncularla geliştirme ve doğrulama çalışması; nihai test değildir.', '',
            '## Tamamlanan işler', '',
            '- HMM parametreleri koddan ayrıldı; eski pilot varsayılanı korundu.',
            '- 201–220 seed’leriyle 46.080 eğitim kararı üretildi. Etiketli sayımlar ve Laplace α=1 ile geçiş/emisyon olasılıkları kestirildi.',
            '- Başlangıç dağılımı %50/%50 tutuldu. Karşılaşmalar arasında geçiş sayılmadı; eğitimde C veya belirsiz etiket kullanılmadı.',
            '- 301–310 seed’leriyle 69.120 ayrı doğrulama kararı üretildi. Her iki filtre aynı gözlem dizilerinde karşılaştırıldı.',
            '- Öğrenilen HMM ile 864 geliştirme koşulu, 2.592 karşılaşma ve 124.416 karar tekrar çalıştırıldı.',
            '- Bağımsız Python denetimi, parametre sayımlarını ve 69.120 kararın iki filtredeki posterior/olabilirlik hesabını doğruladı.',
            '- B0/B1 saldırı ve sonuç izleri önceki pilotla aynı kaldı.', '',
            '## Ayrı doğrulama kayıtlarında bulgular', '',
            'Tablo: her seed içinde senaryo/karşılaşma/kararlar birleştirilir; üç davranış düzeni eşit ağırlıkla ortalanır. '
            'Doğruluk/Brier/log loss yalnız bilinen A/B etiketlerinde hesaplanır; C ve kademeli geçişin belirsiz bölgesi dışarıda kalır. '
            'Aralıklar 10 seed’in eşlenik farkına ait %95 Student t aralığıdır; çoklu karşılaştırma düzeltmesi yoktur.', '',
            '| Oyuncu | Ölçüt | Pilot | Öğrenilen | Fark [%95 aralık] |', '|---|---|---:|---:|---:|']
    for r in summary:
        if r['metric'] not in ('accuracy','brier'): continue
        scale=100 if r['metric']=='accuracy' else 1
        report.append(f"| {r['family']} | {r['metric']} | {r['pilot']*scale:.3f} | {r['fitted']*scale:.3f} | {r['delta']*scale:+.3f} [{r['ci95_low']*scale:+.3f}, {r['ci95_high']*scale:+.3f}] |")
    report += ['', f'Öğrenilen model, geliştirme koşullarındaki B3−B2 ilk 12 karar farkını 72 hücrenin {changed_cells} tanesinde değiştirdi. '
               'HMM doğruluğundaki değişim, boss isabetindeki veya belleğin katkısındaki iyileşmeyle aynı şey değildir.', '',
               '## Sınırlar ve sonraki adım', '',
               'Bu, bilinen sentetik etiketlerle denetimli parametre kestirimidir; Baum–Welch veya insan verisiyle öğrenme değildir. '
               'Emisyonlar saldırıdan bağımsız tek matriste toplanmıştır. Tepki hızı, saldırıya göre yön değiştirme ve duvarlar gözlemleri etkiler. '
               'Model seçimi yapılmadı; öğrenilen model varsayılan oynanabilir modele otomatik geçirilmedi. '
               'Seed sayısı, eğitimden bağımsızlık ve simüle veri kısıtları sonuçlarla birlikte sunulmalıdır.', '',
               'Sonraki adım: emisyonları saldırı ve tepki bağlamına göre incelemek; geliştirme verisinde ayarları sabitlemek; '
               'ardından hiç kullanılmamış seed’lerle nihai test yapmak.', '',
               'Yeniden çalıştırma: Unity menüsü `Thesis/Train HMM and run development comparison`; '
               '`python Experiments/analyze_hmm_training.py RUN_DIRECTORY BASELINE_DIRECTORY`. '
               'Grafikler `figures/` klasöründe; doğrulama tablosu `validation_summary.csv`.']
    (root/'RESULTS_TR.md').write_text('\n'.join(report)+'\n',encoding='utf-8')
    result=dict(status='passed',training_decisions=len(train),validation_decisions=len(replay),development_decisions=len(new),
                count_estimates='reproduced',filter_replay='reproduced',baseline_B0_B1='unchanged',changed_memory_effect_cells=changed_cells)
    (root/'independent_training_audit.json').write_text(json.dumps(result,indent=2),encoding='utf-8')
    print(json.dumps(result)); print(json.dumps(summary,indent=2))


def bars_svg(path,title,rows,scale):
    width,height=1120,640; left,top,span=180,130,790
    maxval=100 if scale==100 else max(r[m] for r in rows for m in ('pilot','fitted'))*1.18
    bits=[f'<svg xmlns="http://www.w3.org/2000/svg" width="{width}" height="{height}" viewBox="0 0 {width} {height}">',
          '<rect width="100%" height="100%" fill="#f5f7fb"/>',
          f'<text x="50" y="54" font-family="Arial" font-size="28" font-weight="bold" fill="#14253b">{escape(title)}</text>',
          '<text x="50" y="90" font-family="Arial" font-size="17" fill="#516174">10 ayrı doğrulama seed’i · Bilinen A/B durumları · Sentetik oyuncular</text>']
    for i in range(6):
        x=left+span*i/5
        bits += [f'<line x1="{x}" x2="{x}" y1="{top}" y2="535" stroke="#dce2ec"/>',
                 f'<text x="{x}" y="558" text-anchor="middle" font-family="Arial" font-size="15" fill="#516174">{maxval*i/5:.2f}</text>']
    for i,r in enumerate(rows):
        y=top+i*100
        bits.append(f'<text x="165" y="{y+32}" text-anchor="end" font-family="Arial" font-size="18" fill="#14253b">{r["family"]}</text>')
        for j,(name,color) in enumerate([('pilot','#8193aa'),('fitted','#147e87')]):
            val=r[name]*scale; bar=span*val/maxval
            bits += [f'<rect x="{left}" y="{y+j*34}" width="{bar}" height="25" rx="4" fill="{color}"/>',
                     f'<text x="{left+bar+8}" y="{y+j*34+19}" font-family="Arial" font-size="17" fill="#14253b">{val:.2f}</text>']
    bits += ['<text x="180" y="600" font-family="Arial" font-size="17" fill="#8193aa">■ Elle verilen pilot</text>',
             '<text x="430" y="600" font-family="Arial" font-size="17" fill="#147e87">■ Veriden kestirilen HMM</text>',
             '<text x="50" y="628" font-family="Arial" font-size="14" fill="#516174">Üç davranış düzeni eşit ağırlıkla ortalandı. Belirsizlik aralıkları sonuç tablosunda; nihai test değildir.</text></svg>']
    path.write_text('\n'.join(bits),encoding='utf-8')


def trace_svg(path,rows):
    bits=['<svg xmlns="http://www.w3.org/2000/svg" width="1120" height="600" viewBox="0 0 1120 600">',
          '<rect width="100%" height="100%" fill="#f5f7fb"/>',
          '<text x="50" y="50" font-family="Arial" font-size="28" fill="#14253b">Savaş içinde sağ → sol → sağ değişimi</text>',
          '<text x="50" y="85" font-family="Arial" font-size="17" fill="#516174">Önceden sabitlenen örnek: seed 301 · Reference · B0 · ABA ilk karşılaşma</text>']
    for y,p in [(130,1),(310,.5),(490,0)]:
        bits += [f'<line x1="80" x2="1040" y1="{y}" y2="{y}" stroke="#dce2ec"/>',
                 f'<text x="65" y="{y+5}" text-anchor="end" font-family="Arial" font-size="16">{p}</text>']
    for name,color in [('truth','#d79a21'),('pilot_right','#8193aa'),('fitted_right','#147e87')]:
        pts=[]
        for r in rows:
            p=1-int(r['truth']) if name=='truth' else float(r[name])
            pts.append(f"{80+(int(r['decision'])-1)*960/47:.2f},{490-p*360:.2f}")
        bits.append(f'<polyline points="{" ".join(pts)}" fill="none" stroke="{color}" stroke-width="3"/>')
    bits += ['<text x="80" y="525" font-family="Arial" font-size="17">1</text>',
             '<text x="1000" y="525" font-family="Arial" font-size="17">48 karar</text>',
             '<text x="80" y="560" font-family="Arial" font-size="17" fill="#d79a21">■ Gerçek sağ eğilimi</text>',
             '<text x="370" y="560" font-family="Arial" font-size="17" fill="#8193aa">■ Pilot P(sağ)</text>',
             '<text x="610" y="560" font-family="Arial" font-size="17" fill="#147e87">■ Öğrenilen P(sağ)</text>',
             '<text x="50" y="590" font-family="Arial" font-size="14" fill="#516174">Tek iz açıklama içindir; toplu üstünlük kanıtı değildir. Eğriler tamamlanan karar sonrası posterioru gösterir.</text></svg>']
    path.write_text('\n'.join(bits),encoding='utf-8')


if __name__=='__main__':
    summarize(Path(sys.argv[1]),Path(sys.argv[2]))
