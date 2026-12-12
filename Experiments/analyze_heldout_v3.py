"""Frozen analysis for heldout-synthetic-benchmark-v3-tuned-window (B4 with jointly tuned window and threshold).

Hash-locked in FROZEN_PROTOCOL.json before the run; do not edit after freezing.
Standard library only. Usage: python Experiments/analyze_heldout_v3.py Experiments/HeldOut/benchmark_v3
"""
import csv
import hashlib
import json
import math
import sys
from collections import defaultdict
from pathlib import Path

T49 = 2.0095752344892093  # two-sided 95% Student t, df=49
MODES = ['B2_HMM', 'B3_HMM_Memory', 'B4_Window_Memory']
LABEL = {'B0_Rules': 'B0 kural', 'B1_SWUCB': 'B1 SW-UCB', 'B2_HMM': 'B2 HMM',
         'B3_HMM_Memory': 'B3 HMM+bellek', 'B4_Window_Memory': 'B4 pencere+bellek', 'B5_Oracle_Memory': 'B5 oracle+bellek'}
# (id, scenario, minuend, subtrahend, role)
CONTRASTS = [
    ('C1', 'ABA', 'B3_HMM_Memory', 'B4_Window_Memory', 'primary'),
    ('C3', 'ABA', 'B3_HMM_Memory', 'B2_HMM', 'secondary'),
    ('C4', 'ABA', 'B4_Window_Memory', 'B2_HMM', 'secondary'),
    ('H1', 'ABC', 'B3_HMM_Memory', 'B2_HMM', 'harm'),
    ('H2', 'ABC', 'B4_Window_Memory', 'B2_HMM', 'harm'),
]
MARGIN = 0.02  # practical equivalence / harm margin, 2 percentage points


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def load(run):
    rows = list(csv.DictReader((run / 'fights.csv').open(encoding='utf-8-sig', newline='')))
    assert rows, 'empty fights.csv'
    return rows


def fight3_early(rows):
    """(scenario, seed, family, schedule, mode) -> fight-3 first-k hit rate."""
    out = {}
    for r in rows:
        if r['fight'] != '3':
            continue
        key = (r['scenario'], int(r['seed']), r['family'], r['schedule'], r['mode'])
        assert key not in out, 'duplicate cell ' + str(key)
        out[key] = int(r['early_hits']) / int(r['early_count'])
    return out


def ci(values):
    n = len(values)
    mean = sum(values) / n
    sd = math.sqrt(sum((v - mean) ** 2 for v in values) / (n - 1)) if n > 1 else 0.0
    half = (T49 if n == 50 else 1.96) * sd / math.sqrt(n)
    return mean, mean - half, mean + half


def seed_differences(cells, scenario, a, b, family=None):
    seeds = sorted({k[1] for k in cells})
    families = sorted({k[2] for k in cells}) if family is None else [family]
    schedules = sorted({k[3] for k in cells})
    diffs = []
    for seed in seeds:
        d = [cells[(scenario, seed, f, s, a)] - cells[(scenario, seed, f, s, b)] for f in families for s in schedules]
        diffs.append(sum(d) / len(d))  # equal weight per family x schedule inside a seed
    return diffs


def verdict(cid, low, high):
    if cid == 'C1':
        if low > 0:
            return 'HMM, aynı bellekle pencere yönteminden daha iyi'
        if high < 0:
            return 'Pencere yöntemi HMM\'den daha iyi'
        if low >= -MARGIN and high <= MARGIN:
            return 'Pratik olarak eşdeğer (±2 puan içinde)'
        return 'Kararsız'
    if cid.startswith('H'):
        return 'Zarar sınırı karşılandı' if low > -MARGIN else 'Zarar sınırı karşılanmadı'
    return 'Sıfırdan büyük' if low > 0 else 'Sıfırdan küçük' if high < 0 else 'Sıfırdan ayrışmıyor'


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
    rows = load(run)
    cells = fight3_early(rows)
    seeds = sorted({k[1] for k in cells})
    assert seeds == config['seeds'], 'seed set differs from frozen configuration'
    expected = len(config['scenarios']) * len(seeds) * len(config['families']) * len(config['schedules']) * len(MODES)
    assert len(cells) == expected, f'expected {expected} fight-3 cells, found {len(cells)}'
    # With an empty archive B3 must behave exactly like B2 in fight 1.
    f1 = defaultdict(dict)
    for r in rows:
        if r['fight'] == '1' and r['mode'] in ('B2_HMM', 'B3_HMM_Memory'):
            f1[(r['scenario'], r['seed'], r['family'], r['schedule'])][r['mode']] = r['hits']
    assert all(v['B2_HMM'] == v['B3_HMM_Memory'] for v in f1.values()), 'B2/B3 first-fight parity failed'
    assert all(int(r['recalls']) == 0 for r in rows if r['fight'] == '1'), 'first-fight recall found'

    results = []
    for cid, scenario, a, b, role in CONTRASTS:
        d = seed_differences(cells, scenario, a, b)
        mean, low, high = ci(d)
        results.append(dict(id=cid, scenario=scenario, contrast=f'{a} - {b}', role=role, n_seeds=len(d), mean=mean,
                            ci95_low=low, ci95_high=high, positive_seeds=sum(x > 0 for x in d),
                            negative_seeds=sum(x < 0 for x in d), verdict=verdict(cid, low, high)))
    with (root / 'contrasts.csv').open('w', encoding='utf-8', newline='') as f:
        w = csv.DictWriter(f, fieldnames=list(results[0].keys()))
        w.writeheader(); w.writerows(results)

    families = sorted(config['families'])
    fam_rows = []
    for cid, scenario, a, b, role in CONTRASTS:
        for fam in families:
            mean, low, high = ci(seed_differences(cells, scenario, a, b, fam))
            fam_rows.append(dict(id=cid, scenario=scenario, family=fam, mean=mean, ci95_low=low, ci95_high=high))
    with (root / 'exploratory_family_contrasts.csv').open('w', encoding='utf-8', newline='') as f:
        w = csv.DictWriter(f, fieldnames=list(fam_rows[0].keys()))
        w.writeheader(); w.writerows(fam_rows)

    rates = defaultdict(list)
    recall = defaultdict(lambda: [0, 0, 0])
    for r in rows:
        if r['fight'] != '3':
            continue
        rates[(r['scenario'], r['mode'])].append(int(r['early_hits']) / int(r['early_count']))
        x = recall[(r['scenario'], r['mode'])]
        x[0] += int(r['recalls']); x[1] += int(r['wrong_recalls']); x[2] += int(r['decisions'])
    with (root / 'mode_rates.csv').open('w', encoding='utf-8', newline='') as f:
        w = csv.writer(f)
        w.writerow(['scenario', 'mode', 'fight3_first12_hit_rate', 'fight3_recall_share', 'fight3_wrong_recall_share_of_recalls'])
        for scenario in ('ABA', 'ABC'):
            for m in MODES:
                v = rates[(scenario, m)]; rc = recall[(scenario, m)]
                w.writerow([scenario, m, sum(v) / len(v), rc[0] / rc[2], rc[1] / rc[0] if rc[0] else ''])

    gap_b3 = next(r for r in results if r['id'] == 'C3')['mean']
    gap_b4 = next(r for r in results if r['id'] == 'C4')['mean']
    captured = gap_b4 / gap_b3 if gap_b3 > 0 else float('nan')
    write_report(root, config, audit, results, rates, recall, captured)
    write_figure(root, rates)
    print(json.dumps(dict(contrasts=results, b4_share_of_b3_memory_gain=captured), ensure_ascii=False, indent=2))


def pp(x):
    return f'{x * 100:+.2f}'


def write_report(root, config, audit, results, rates, recall, captured):
    L = ['# Dondurulmuş test v3: ayarlanmış pencere ablation\'ı', '',
         'v2\'de B4 yalnız pencere boyu ayarlanmış, güven eşiği HMM için seçilen %80\'de tutulmuştu. Bu testte B4\'ün pencere boyu ve güven eşiği birlikte geliştirme seed\'lerinde ayarlandı; B3 değişmedi.', '',
         'Sentetik oyuncular; daha önce hiç üretilmemiş 1201–1250 seed\'leri. Protokol, model, kod ve bu analiz '
         'çalıştırmadan önce SHA256 ile kaydedildi (yerel kayıt, dış ön kayıt değil).', '',
         f"- {audit['conditions']} koşul, {audit['fights']} karşılaşma, {audit['decisions']} karar; kural ihlali: {audit['violations']}.",
         f"- B4: son {config['estimatorWindow']} gözlem, güven eşiği {config['estimatorThreshold']:.2f} (geliştirme seed'leri 1001–1020'de birlikte seçildi). B3 eşiği 0,80.",
         '- Ölçüt: üçüncü karşılaşmanın ilk 12 kararında isabet oranı. Her seed içinde 4 aile × 3 program eşit ağırlıklı; bağımsız birim 50 seed.',
         '',
         '## Mutlak isabet oranları (3. karşılaşma, ilk 12 karar)', '',
         '| Yöntem | ABA | ABC |', '|---|---:|---:|']
    for m in MODES:
        a = rates[('ABA', m)]; c = rates[('ABC', m)]
        L.append(f'| {LABEL[m]} | {100 * sum(a) / len(a):.1f} | {100 * sum(c) / len(c):.1f} |')
    L += ['', '## Önceden belirlenmiş karşılaştırmalar (yüzde puan, %95 t aralığı)', '',
          '| Kod | Senaryo | Karşılaştırma | Fark | %95 aralık | +/− seed | Yorum |', '|---|---|---|---:|---:|---:|---|']
    for r in results:
        L.append(f"| {r['id']} | {r['scenario']} | {r['contrast']} | {pp(r['mean'])} | [{pp(r['ci95_low'])}, {pp(r['ci95_high'])}] | "
                 f"{r['positive_seeds']}/{r['negative_seeds']} | {r['verdict']} |")
    L += ['', f'Ayarlanmış B4\'ün B3 bellek kazancından aldığı pay, (B4−B2)/(B3−B2): {captured:.2f} (betimsel nokta tahmini).', '',
          '## Yorum kuralları (çalıştırmadan önce sabitlendi)', '',
          '- C1 birincil: alt sınır > 0 ise HMM katkısı desteklenir; üst sınır < 0 ise pencere daha iyi; aralık tamamen ±2 puan içindeyse pratik eşdeğerlik; diğer durumlar kararsız.',
          '- C3 ve C4 ikincil ve betimseldir.',
          '- H1–H2: ABC\'de alt sınır −2 puandan büyükse zarar sınırı karşılanır.',
          '- Aile kırılımları keşifseldir (exploratory_family_contrasts.csv); çoklu karşılaştırma düzeltmesi yoktur.', '',
          '## Sınırlar', '',
          'Oyuncular sentetiktir ve önceki politika ailelerini kullanır. İnsanlara, yeni oyunlara veya yeni strateji ailelerine '
          'genelleme kanıtı değildir. B4 penceresi ve eşiği geliştirme verisinde seçildi; HMM parametreleri ayrı eğitim seed\'lerinde kestirildi. '
          'B3\'ün %80 eşiği daha önceki geliştirme aşamasında belirlenmişti ve bu testte yeniden ayarlanmadı.']
    (root / 'RESULTS_TR.md').write_text('\n'.join(L) + '\n', encoding='utf-8')


def write_figure(root, rates):
    """Plain SVG bar chart; no third-party dependencies."""
    W, H, left, top, bar = 760, 360, 180, 40, 18
    scale = 480 / 0.6
    parts = [f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" font-family="sans-serif" font-size="12">',
             f'<text x="{left}" y="22" font-size="14" font-weight="bold">3. karşılaşma, ilk 12 karar isabet oranı</text>']
    colors = {'ABA': '#2f6fb2', 'ABC': '#c7832d'}
    for i, m in enumerate(MODES):
        y = top + i * 48
        parts.append(f'<text x="{left - 8}" y="{y + 22}" text-anchor="end">{LABEL[m]}</text>')
        for j, s in enumerate(('ABA', 'ABC')):
            v = sum(rates[(s, m)]) / len(rates[(s, m)])
            parts.append(f'<rect x="{left}" y="{y + j * (bar + 2)}" width="{v * scale:.1f}" height="{bar}" fill="{colors[s]}"/>')
            parts.append(f'<text x="{left + v * scale + 6:.1f}" y="{y + j * (bar + 2) + 13}">{s} %{100 * v:.1f}</text>')
    parts.append('</svg>')
    (root / 'figures').mkdir(exist_ok=True)
    (root / 'figures' / 'mode_rates.svg').write_text('\n'.join(parts), encoding='utf-8')


if __name__ == '__main__':
    analyze(sys.argv[1] if len(sys.argv) > 1 else 'Experiments/HeldOut/benchmark_v3')
