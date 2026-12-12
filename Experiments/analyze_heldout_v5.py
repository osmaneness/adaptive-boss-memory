"""Frozen analysis for heldout-synthetic-benchmark-v5-hard-c (A -> B -> D, adversarial counter player D).

Hash-locked in FROZEN_PROTOCOL.json before the run; do not edit after freezing.
Standard library only. Usage: python Experiments/analyze_heldout_v5.py Experiments/HeldOut/benchmark_v5
"""
import csv
import hashlib
import json
import math
import sys
from collections import defaultdict
from pathlib import Path

T49 = 2.0095752344892093
MODES = ['B2_HMM', 'B3_HMM_Memory', 'B4_Window_Memory', 'B5_Oracle_Memory']
LABEL = {'B2_HMM': 'B2 HMM (belleksiz)', 'B3_HMM_Memory': 'B3 HMM+bellek',
         'B4_Window_Memory': 'B4 pencere+bellek (ayarlı)', 'B5_Oracle_Memory': 'B5 oracle+bellek'}
# (id, endpoint, minuend, subtrahend, role); endpoint 'early' = first 12 decisions, 'fight' = all decisions of fight 3.
CONTRASTS = [
    ('H1', 'early', 'B3_HMM_Memory', 'B2_HMM', 'primary harm'),
    ('H2', 'early', 'B4_Window_Memory', 'B2_HMM', 'primary harm'),
    ('F1', 'fight', 'B3_HMM_Memory', 'B2_HMM', 'secondary'),
    ('F2', 'fight', 'B4_Window_Memory', 'B2_HMM', 'secondary'),
    ('O1', 'early', 'B5_Oracle_Memory', 'B2_HMM', 'descriptive'),
]
MARGIN = 0.02


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def ci(values):
    n = len(values)
    mean = sum(values) / n
    sd = math.sqrt(sum((v - mean) ** 2 for v in values) / (n - 1))
    half = (T49 if n == 50 else 1.96) * sd / math.sqrt(n)
    return mean, mean - half, mean + half


def analyze(root):
    root = Path(root)
    run = root / 'Run'
    frozen = json.loads((root / 'FROZEN_PROTOCOL.json').read_text(encoding='utf-8'))
    assert frozen['configSha256'] == sha(root / 'frozen_config.json'), 'config changed after freezing'
    assert frozen['analysisSha256'] == sha(Path(__file__)), 'analysis changed after freezing'
    assert (run / 'COMPLETE.txt').exists(), 'run not complete'
    audit = json.loads((run / 'audit.json').read_text(encoding='utf-8-sig'))
    assert audit['violations'] == 0, 'fairness/timing violations present'
    config = json.loads((root / 'frozen_config.json').read_text(encoding='utf-8'))
    rows = list(csv.DictReader((run / 'fights.csv').open(encoding='utf-8-sig', newline='')))
    cells = {}
    recall = defaultdict(lambda: [0, 0])
    for r in rows:
        if r['fight'] == '1':
            assert int(r['recalls']) == 0, 'first-fight recall found'
        if r['fight'] != '3':
            continue
        key = (int(r['seed']), r['family'], r['schedule'], r['mode'])
        assert key not in cells, 'duplicate cell'
        cells[key] = dict(early=int(r['early_hits']) / int(r['early_count']), fight=int(r['hits']) / int(r['decisions']))
        recall[r['mode']][0] += int(r['recalls']); recall[r['mode']][1] += int(r['decisions'])
    seeds = sorted({k[0] for k in cells}); families = sorted({k[1] for k in cells}); schedules = sorted({k[2] for k in cells})
    assert seeds == config['seeds'] and len(cells) == len(seeds) * len(families) * len(schedules) * len(MODES), 'incomplete design'

    def diffs(endpoint, a, b, fams=families):
        return [sum(cells[(s, f, p, a)][endpoint] - cells[(s, f, p, b)][endpoint] for f in fams for p in schedules) / (len(fams) * len(schedules))
                for s in seeds]

    results = []
    for cid, endpoint, a, b, role in CONTRASTS:
        d = diffs(endpoint, a, b)
        mean, low, high = ci(d)
        v = ('Zarar sınırı karşılandı' if low > -MARGIN else 'Zarar sınırı karşılanmadı') if cid.startswith('H') else \
            ('Sıfırdan büyük' if low > 0 else 'Sıfırdan küçük' if high < 0 else 'Sıfırdan ayrışmıyor')
        results.append(dict(id=cid, endpoint=endpoint, contrast=f'{a} - {b}', role=role, n_seeds=len(d), mean=mean,
                            ci95_low=low, ci95_high=high, positive_seeds=sum(x > 0 for x in d), negative_seeds=sum(x < 0 for x in d), verdict=v))
    with (root / 'contrasts.csv').open('w', encoding='utf-8', newline='') as f:
        w = csv.DictWriter(f, fieldnames=list(results[0].keys())); w.writeheader(); w.writerows(results)
    fam = []
    for cid, endpoint, a, b, role in CONTRASTS:
        for fm in families:
            mean, low, high = ci(diffs(endpoint, a, b, [fm]))
            fam.append(dict(id=cid, family=fm, mean=mean, ci95_low=low, ci95_high=high))
    with (root / 'exploratory_family_contrasts.csv').open('w', encoding='utf-8', newline='') as f:
        w = csv.DictWriter(f, fieldnames=list(fam[0].keys())); w.writeheader(); w.writerows(fam)

    def mean_rate(mode, endpoint):
        v = [c[endpoint] for k, c in cells.items() if k[3] == mode]
        return sum(v) / len(v)

    L = ['# Dondurulmuş test v5: yanıltıcı C (A→B→D)', '',
         'Önceki A→B→C testinde C dikey kaçış yapıyordu; sağ/sol belleği orada büyük ölçüde etkisizdi. Bu testte D, '
         'A\'nın sağa kaçma alışkanlığını korur (tanıyıcı onu A sanar) ama A\'nın en zayıf olduğu sağ hedefli saldırı 0\'ı okuyup sola kaçar '
         've doğrusal saldırı 3\'e karşı aşağı eğilerek açık verir. D, saldırı/kaçış isabet tablosundan bilerek düşmanca tasarlandı.', '',
         f"- Seed 1501–1550 (daha önce üretilmedi; v4 rapor adımı çöktüğü için yeni seed'lerle tekrar, bkz. benchmark_v4/DEVIATION.md); {audit['conditions']} koşul, {audit['decisions']} karar; kural ihlali {audit['violations']}.",
         f"- B4: son {config['estimatorWindow']} gözlem, eşik {config['estimatorThreshold']:.2f} (v3'te seçilen ayar, değiştirilmedi).",
         '- D gerçek etikette "görülmemiş" sayılır; D\'de yapılan her geri çağırma yanlıştır. B5 D için profil iddia etmez.', '',
         '## Mutlak isabet oranları (D karşılaşması)', '', '| Yöntem | İlk 12 karar | Bütün karşılaşma (48) | Geri çağırma payı |', '|---|---:|---:|---:|']
    for m in MODES:
        L.append(f"| {LABEL[m]} | {100 * mean_rate(m, 'early'):.1f} | {100 * mean_rate(m, 'fight'):.1f} | %{100 * recall[m][0] / recall[m][1]:.0f} |")
    L += ['', '## Önceden belirlenmiş karşılaştırmalar (yüzde puan, %95 t aralığı, 50 seed)', '',
          '| Kod | Ölçüt | Karşılaştırma | Fark | %95 aralık | +/− seed | Yorum |', '|---|---|---|---:|---:|---:|---|']
    for r in results:
        L.append(f"| {r['id']} | {'ilk 12' if r['endpoint'] == 'early' else 'bütün karşılaşma'} | {r['contrast']} | {r['mean'] * 100:+.2f} | "
                 f"[{r['ci95_low'] * 100:+.2f}, {r['ci95_high'] * 100:+.2f}] | {r['positive_seeds']}/{r['negative_seeds']} | {r['verdict']} |")
    L += ['', '## Yorum kuralları (çalıştırmadan önce sabitlendi)', '',
          '- H1/H2 birincil: alt sınır −2 puandan büyükse zarar sınırı karşılanır; değilse bellek bu düşmanca oyuncuda önceden kabul edilen sınırın ötesinde zarar verir. İki sonuç da bulgu olarak raporlanır.',
          '- F1/F2: zararın karşılaşmanın geri kalanında sürüp sürmediğini gösterir (betimsel).',
          '- O1: oracle D\'de geri çağırmaz; B2 ile farkı yalnız pencere sıfırlama davranışından gelir (betimsel).',
          '- Aile kırılımları keşifseldir.', '',
          '## Sınırlar', '', 'D tek bir düşmanca tasarımdır ve bilerek belleğin zayıf noktasına göre kurulmuştur; gerçek oyuncuların ne sıklıkla böyle davrandığını göstermez. Sentetik oyuncular; insan verisi yoktur.']
    (root / 'RESULTS_TR.md').write_text('\n'.join(L) + '\n', encoding='utf-8')
    print(json.dumps(results, ensure_ascii=False, indent=2))


if __name__ == '__main__':
    analyze(sys.argv[1] if len(sys.argv) > 1 else 'Experiments/HeldOut/benchmark_v5')
