"""Frozen analysis for heldout-combined-v1. Hash-locked before the run; do not edit after freezing.
Usage: python Experiments/analyze_combined_v1.py Experiments/HeldOut/combined_v1
"""
import csv, hashlib, json, math, sys
from collections import defaultdict
from pathlib import Path

T49 = 2.0095752344892093
CELLS = ['B2xD2', 'B2xD4', 'B3xD2', 'B3xD4', 'B3SxD4']
LABEL = {'B2xD2': 'Belleksiz boss', 'B2xD4': 'Yalnız savunma belleği', 'B3xD2': 'Yalnız saldırı belleği',
         'B3xD4': 'Tam bellekli boss', 'B3SxD4': 'Tam bellek + paylaşılan tanıma'}
# (id, scenario, metric, plus cells, minus cells, role)
CONTRASTS = [
    ('X1', 'ABA', 'attack_early_rate', ['B3SxD4'], ['B3xD4'], 'primary'),
    ('H1', 'ABC', 'attack_early_rate', ['B3SxD4'], ['B2xD4'], 'harm'),
    ('H2', 'ABD', 'attack_early_rate', ['B3SxD4'], ['B2xD4'], 'harm'),
    ('X2', 'ABC', 'attack_early_rate', ['B3SxD4'], ['B3xD4'], 'secondary'),
    ('X3', 'ABD', 'attack_early_rate', ['B3SxD4'], ['B3xD4'], 'secondary'),
    ('E1', 'ABA', 'combined_early', ['B3xD4'], ['B2xD2'], 'descriptive'),
    ('E2', 'ABA', 'combined_early', ['B3xD4', 'B3xD2'], ['B2xD4', 'B2xD2'], 'descriptive'),
    ('E3', 'ABA', 'combined_early', ['B3xD4', 'B2xD4'], ['B3xD2', 'B2xD2'], 'descriptive'),
    ('E4', 'ABC', 'combined_early', ['B3xD4'], ['B2xD2'], 'descriptive'),
    ('E5', 'ABD', 'combined_early', ['B3xD4'], ['B2xD2'], 'descriptive'),
]
MARGIN = 0.02


def sha(p):
    return hashlib.sha256(Path(p).read_bytes()).hexdigest()


def ci(v):
    n = len(v); m = sum(v) / n
    sd = math.sqrt(sum((x - m) ** 2 for x in v) / (n - 1))
    h = (T49 if n == 50 else 1.96) * sd / math.sqrt(n)
    return m, m - h, m + h


def analyze(root):
    root = Path(root); run = root / 'Run'
    frozen = json.loads((root / 'FROZEN_PROTOCOL.json').read_text(encoding='utf-8'))
    assert frozen['configSha256'] == sha(root / 'frozen_config.json'), 'config changed'
    assert frozen['analysisSha256'] == sha(Path(__file__)), 'analysis changed'
    assert (run / 'COMPLETE.txt').exists(), 'run not complete'
    audit = json.loads((run / 'audit.json').read_text(encoding='utf-8-sig'))
    assert audit['violations'] == 0
    config = json.loads((root / 'frozen_config.json').read_text(encoding='utf-8'))
    rows = list(csv.DictReader((run / 'fights.csv').open(encoding='utf-8-sig', newline='')))
    cells = {}; rec = defaultdict(lambda: [0, 0, 0])
    for r in rows:
        if r['fight'] == '1':
            assert int(r['attack_recalls']) == 0 and int(r['defense_recalls']) == 0, 'first-fight recall'
        if r['fight'] != '3':
            continue
        for m in ('attack_early_rate', 'defense_early_reward', 'combined_early'):
            cells[(r['scenario'], int(r['seed']), r['family'], r['schedule'], r['cell'], m)] = float(r[m])
        x = rec[(r['scenario'], r['cell'])]; x[0] += int(r['attack_recalls']); x[1] += int(r['attack_wrong_recalls']); x[2] += int(r['decisions'])
    seeds = sorted({k[1] for k in cells}); fams = sorted({k[2] for k in cells}); scheds = sorted({k[3] for k in cells})
    assert seeds == config['seeds'] and len(cells) == 3 * 3 * len(seeds) * len(fams) * len(scheds) * len(CELLS)

    def val(s, x, cs, m, fs):
        return sum(cells[(s, x, f, p, c, m)] for c in cs for f in fs for p in scheds) / (len(cs) * len(fs) * len(scheds))

    def diffs(s, m, plus, minus, fs=fams):
        return [val(s, x, plus, m, fs) - val(s, x, minus, m, fs) for x in seeds]

    res = []
    for cid, s, m, plus, minus, role in CONTRASTS:
        d = diffs(s, m, plus, minus); mean, lo, hi = ci(d)
        v = ('Zarar sınırı karşılandı' if lo > -MARGIN else 'Zarar sınırı karşılanmadı') if role == 'harm' else \
            ('Sıfırdan büyük' if lo > 0 else 'Sıfırdan küçük' if hi < 0 else 'Sıfırdan ayrışmıyor')
        res.append(dict(id=cid, scenario=s, metric=m, contrast='+'.join(plus) + ' - ' + '+'.join(minus), role=role, mean=mean,
                        ci95_low=lo, ci95_high=hi, positive_seeds=sum(x > 0 for x in d), negative_seeds=sum(x < 0 for x in d), verdict=v))
    # Layers do not interact by construction; verify the interaction is zero on the combined score.
    inter = max(abs(val(s, x, ['B3xD4'], 'combined_early', fams) - val(s, x, ['B3xD2'], 'combined_early', fams)
                    - val(s, x, ['B2xD4'], 'combined_early', fams) + val(s, x, ['B2xD2'], 'combined_early', fams)) for s in ('ABA', 'ABC', 'ABD') for x in seeds)
    assert inter < 1e-5, 'layers interact'  # CSV values carry 6 decimals
    with (root / 'contrasts.csv').open('w', encoding='utf-8', newline='') as f:
        w = csv.DictWriter(f, fieldnames=list(res[0])); w.writeheader(); w.writerows(res)
    fam = []
    for cid, s, m, plus, minus, role in CONTRASTS[:5]:
        for fm in fams:
            mean, lo, hi = ci(diffs(s, m, plus, minus, [fm])); fam.append(dict(id=cid, family=fm, mean=mean, ci95_low=lo, ci95_high=hi))
    with (root / 'exploratory_family_contrasts.csv').open('w', encoding='utf-8', newline='') as f:
        w = csv.DictWriter(f, fieldnames=list(fam[0])); w.writeheader(); w.writerows(fam)

    def mean(s, c, m):
        v = [x for k, x in cells.items() if k[0] == s and k[4] == c and k[5] == m]; return sum(v) / len(v)
    L = ['# Dondurulmuş birleşik boss testi v1', '',
         'Aynı sentetik oyuncuya karşı boss hem saldırır hem savunur. Seed 2301–2350 (daha önce üretilmedi). '
         'Kod, ayar ve bu analiz çalıştırmadan önce SHA256 ile kaydedildi. Tasarım: Experiments/COMBINED_MEMORY.md.', '',
         f"- {audit['conditions']} koşul, {audit['rounds']} tur; kural ihlali {audit['violations']}.",
         '- 3. karşılaşmanın ilk 12 turu. Saldırı: isabet oranı. Savunma: ortalama ödül. Bileşik: ikisinin ortalaması. Farklar ×100 (puan).',
         '- Katmanlar fiziksel olarak etkileşmez; bileşik puanda etkileşimin sıfır olduğu analizde doğrulandı.', '']
    for s, name in (('ABA', 'A→B→A'), ('ABC', 'A→B→C'), ('ABD', 'A→B→D')):
        L += [f'## {name}', '', '| Hücre | Saldırı isabeti | Savunma ödülü | Bileşik | Yanlış geri çağırma / geri çağırma |', '|---|---:|---:|---:|---:|']
        for c in CELLS:
            r = rec[(s, c)]
            L.append(f"| {LABEL[c]} ({c}) | {mean(s, c, 'attack_early_rate'):.3f} | {mean(s, c, 'defense_early_reward'):.3f} | {mean(s, c, 'combined_early'):.3f} | {r[1]}/{r[0]} |")
        L.append('')
    L += ['## Önceden belirlenmiş karşılaştırmalar (puan, %95 t aralığı)', '',
          '| Kod | Senaryo | Ölçüt | Karşılaştırma | Fark | %95 aralık | +/− seed | Yorum |', '|---|---|---|---|---:|---:|---:|---|']
    for r in res:
        L.append(f"| {r['id']} | {r['scenario']} | {r['metric']} | {r['contrast']} | {100 * r['mean']:+.2f} | [{100 * r['ci95_low']:+.2f}, {100 * r['ci95_high']:+.2f}] | "
                 f"{r['positive_seeds']}/{r['negative_seeds']} | {r['verdict']} |")
    L += ['', '## Yorum kuralları (çalıştırmadan önce sabitlendi)', '',
          '- X1 birincil: alt sınır > 0 ise savunma ipuçlarını paylaşmak saldırı tarafında dönüş kazancı sağlar.',
          '- H1/H2: alt sınır −2 puandan büyükse paylaşılan tanıma, belleksiz saldırıya göre zarar sınırını aşmaz.',
          '- E2 saldırı belleğinin, E3 savunma belleğinin bileşik puandaki ana etkisi; E1/E4/E5 tam bellekli boss ile belleksiz boss. Betimsel.', '',
          '## Geliştirme pilotunda görülenler (seed 2201–2210, dondurmadan önce; ayar değiştirilmedi)', '',
          '- A→B→A\'da B3S − B3 yalnız +0,4 puan; yanlış geri çağırmalar yaklaşık yarıya indi.',
          '- A→B→C\'de B3S, B2\'den yaklaşık 3 puan geride: rastgele savunma ipuçları HMM\'i yanlış güvene itiyor.', '',
          '## Sınırlar', '', 'Sentetik oyuncular. Katmanlar ortak oyuncu üzerinden bağlı, fiziksel etkileşim yok. '
          'Saldırı HMM\'i savunma ipuçları için uydurulmadı. Savunmada D4 seçimi defense_v1 sonucuna dayanır.']
    (root / 'RESULTS_TR.md').write_text('\n'.join(L) + '\n', encoding='utf-8')
    print(json.dumps(res, ensure_ascii=False, indent=2))


if __name__ == '__main__':
    analyze(sys.argv[1] if len(sys.argv) > 1 else 'Experiments/HeldOut/combined_v1')
