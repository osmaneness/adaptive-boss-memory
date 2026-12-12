"""Frozen analysis for heldout-defense-v1. Hash-locked before the run; do not edit after freezing.
Usage: python Experiments/analyze_defense_v1.py Experiments/HeldOut/defense_v1
"""
import csv
import hashlib
import json
import math
import sys
from collections import defaultdict
from pathlib import Path

T49 = 2.0095752344892093
MODES = ['D0_Rules', 'D1_UCB', 'D2_HMM', 'D3_HMM_ProfileMemory', 'D4_PlayerMemory', 'D5_Oracle_ProfileMemory']
LABEL = {'D0_Rules': 'D0 kural (yakına blok, mermiye kaçınma)', 'D1_UCB': 'D1 öğrenen, belleksiz', 'D2_HMM': 'D2 öğrenen + HMM sıfırlama',
         'D3_HMM_ProfileMemory': 'D3 HMM + tarza özgü bellek', 'D4_PlayerMemory': 'D4 oyuncuya özgü tek bellek', 'D5_Oracle_ProfileMemory': 'D5 oracle + tarza özgü bellek'}
CONTRASTS = [
    ('C1', 'ABA', 'D3_HMM_ProfileMemory', 'D2_HMM', 'primary'),
    ('C2', 'ABA', 'D3_HMM_ProfileMemory', 'D4_PlayerMemory', 'secondary'),
    ('C3', 'ABA', 'D5_Oracle_ProfileMemory', 'D3_HMM_ProfileMemory', 'secondary'),
    ('C4', 'ABA', 'D4_PlayerMemory', 'D2_HMM', 'secondary'),
    ('C5', 'ABA', 'D3_HMM_ProfileMemory', 'D0_Rules', 'secondary'),
    ('H1', 'ABC', 'D3_HMM_ProfileMemory', 'D2_HMM', 'harm'),
    ('H2', 'ABC', 'D4_PlayerMemory', 'D2_HMM', 'harm'),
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
    assert audit['violations'] == 0, 'rule violations'
    config = json.loads((root / 'frozen_config.json').read_text(encoding='utf-8'))
    rows = list(csv.DictReader((run / 'fights.csv').open(encoding='utf-8-sig', newline='')))
    cells = {}; recall = defaultdict(lambda: [0, 0]); f1 = defaultdict(dict)
    for r in rows:
        if r['fight'] == '1':
            assert int(r['recalls']) == 0, 'first-fight recall'
            if r['mode'] in ('D2_HMM', 'D3_HMM_ProfileMemory'):
                f1[(r['seed'], r['scenario'], r['family'], r['schedule'])][r['mode']] = r['mean_reward']
        if r['fight'] != '3':
            continue
        k = (r['scenario'], int(r['seed']), r['family'], r['schedule'], r['mode'])
        assert k not in cells
        cells[k] = float(r['early_mean_reward'])
        recall[(r['scenario'], r['mode'])][0] += int(r['recalls']); recall[(r['scenario'], r['mode'])][1] += int(r['attacks'])
    assert all(v['D2_HMM'] == v['D3_HMM_ProfileMemory'] for v in f1.values()), 'D2/D3 first-fight parity'
    seeds = sorted({k[1] for k in cells}); fams = sorted({k[2] for k in cells}); scheds = sorted({k[3] for k in cells})
    assert seeds == config['seeds'] and len(cells) == 2 * len(seeds) * len(fams) * len(scheds) * len(MODES)

    def diffs(s, a, b, fs=fams):
        return [sum(cells[(s, x, f, p, a)] - cells[(s, x, f, p, b)] for f in fs for p in scheds) / (len(fs) * len(scheds)) for x in seeds]

    res = []
    for cid, s, a, b, role in CONTRASTS:
        m, lo, hi = ci(diffs(s, a, b))
        d = diffs(s, a, b)
        v = ('Zarar sınırı karşılandı' if lo > -MARGIN else 'Zarar sınırı karşılanmadı') if role == 'harm' else \
            ('Sıfırdan büyük' if lo > 0 else 'Sıfırdan küçük' if hi < 0 else 'Sıfırdan ayrışmıyor')
        res.append(dict(id=cid, scenario=s, contrast=f'{a} - {b}', role=role, mean=m, ci95_low=lo, ci95_high=hi,
                        positive_seeds=sum(x > 0 for x in d), negative_seeds=sum(x < 0 for x in d), verdict=v))
    with (root / 'contrasts.csv').open('w', encoding='utf-8', newline='') as f:
        w = csv.DictWriter(f, fieldnames=list(res[0])); w.writeheader(); w.writerows(res)
    fam = []
    for cid, s, a, b, role in CONTRASTS:
        for fm in fams:
            m, lo, hi = ci(diffs(s, a, b, [fm])); fam.append(dict(id=cid, family=fm, mean=m, ci95_low=lo, ci95_high=hi))
    with (root / 'exploratory_family_contrasts.csv').open('w', encoding='utf-8', newline='') as f:
        w = csv.DictWriter(f, fieldnames=list(fam[0])); w.writeheader(); w.writerows(fam)

    def rate(s, m):
        v = [c for k, c in cells.items() if k[0] == s and k[4] == m]; return sum(v) / len(v)
    L = ['# Dondurulmuş savunma testi v1', '',
         'Boss\'un oyuncu saldırılarına karşı savunması. Sentetik oyuncular; daha önce üretilmemiş 2101–2150 seed\'leri. '
         'Kod, ayar ve bu analiz çalıştırmadan önce SHA256 ile kaydedildi. Tasarım: Experiments/DEFENSE_MEMORY.md.', '',
         f"- {audit['conditions']} koşul, {audit['decisions']} savunma kararı; kural ihlali {audit['violations']}.",
         '- Ölçüt: 3. karşılaşmanın ilk 12 savunmasında ortalama ödül (1 − alınan hasar / saldırı hasarı, +0,15 başarılı karşı saldırı). Farklar ödül ölçeğinde ×100 (puan).',
         '- Her seed içinde 4 aile × 3 program eşit ağırlıklı; bağımsız birim 50 seed.', '',
         '## Ortalama ödül (3. karşılaşma, ilk 12 savunma)', '', '| Yöntem | A→B→A | A→B→C | Geri çağırma payı (ABA) |', '|---|---:|---:|---:|']
    for m in MODES:
        rc = recall[('ABA', m)]
        L.append(f"| {LABEL[m]} | {rate('ABA', m):.3f} | {rate('ABC', m):.3f} | %{100 * rc[0] / rc[1]:.0f} |")
    L += ['', '## Önceden belirlenmiş karşılaştırmalar (puan, %95 t aralığı)', '',
          '| Kod | Senaryo | Karşılaştırma | Fark | %95 aralık | +/− seed | Yorum |', '|---|---|---|---:|---:|---:|---|']
    for r in res:
        L.append(f"| {r['id']} | {r['scenario']} | {r['contrast']} | {100 * r['mean']:+.2f} | [{100 * r['ci95_low']:+.2f}, {100 * r['ci95_high']:+.2f}] | "
                 f"{r['positive_seeds']}/{r['negative_seeds']} | {r['verdict']} |")
    L += ['', '## Yorum kuralları (çalıştırmadan önce sabitlendi)', '',
          '- C1 birincil: alt sınır > 0 ise tarza özgü savunma belleği dönüşte kazanç sağlar.',
          '- C2: tarza özgü belleğin, tarz ayırmayan tek oyuncu belleğine (canlı oyundaki mevcut tasarım) göre farkı; işaret önceden öngörülmedi.',
          '- C3: oracle ile fark, tanıma kaybını gösterir. C4, C5 betimsel.',
          '- H1/H2: A→B→C\'de alt sınır −2 puandan büyükse zarar sınırı karşılanır.', '',
          '## Geliştirme pilotunda görülenler (seed 2001–2010, dondurmadan önce)', '',
          '- Bellek, 3\'ten az örnekli hücreleri yok sayınca boss bilinen kötü savunmaları yeniden deniyordu; eşik 1 örneğe indirildi (ağırlık yine en çok 3).',
          '- Pilotta tek oyuncu belleği (D4) tarza özgü bellekten (D3) iyiydi: blok iki tarza karşı da güvenli bir seçenek. D3\'ün geride kalmasının olası nedeni 4 gözlemlik tanıma gecikmesidir.',
          '- Kural tabanlı D0, A tarzına karşı en iyi politikaya denk gelir; bu yüzden A karşılaşmalarında yüksek, B\'de düşüktür.', '',
          '## Sınırlar', '', 'Sentetik oyuncular ve iki tasarlanmış tarz. Savunma HMM\'i eğitilmedi (elle ayarlı pilot parametreleri). '
          'Fizik canlı oyunun sabitleriyle yeniden uygulandı; canlı oyunla birebir eşdeğerlik doğrulanmadı.']
    (root / 'RESULTS_TR.md').write_text('\n'.join(L) + '\n', encoding='utf-8')
    print(json.dumps(res, ensure_ascii=False, indent=2))


if __name__ == '__main__':
    analyze(sys.argv[1] if len(sys.argv) > 1 else 'Experiments/HeldOut/defense_v1')
