"""Descriptive secondary metrics; average within seed before comparing seeds."""
import csv
import json
import statistics
import sys
from collections import defaultdict
from pathlib import Path


def analyze(root):
    seed_count = len(json.loads((root / "protocol.json").read_text(encoding="utf-8"))["seeds"])
    def read(name):
        with (root / name).open(encoding="utf-8-sig", newline="") as stream:
            return list(csv.DictReader(stream))
    fights, events = read("fights.csv"), read("adaptation_events.csv")
    by_seed = defaultdict(list)
    for rows, keys, field, metric in [
        ([r for r in fights if r["fight"] == "3"], ["family", "schedule", "scenario", "window", "seed", "fight"], "hits", "F3_total_hits"),
        (events, ["family", "schedule", "scenario", "window", "seed", "fight", "event_decision"], "first8_hit_rate", "post_change_hit_rate"),
    ]:
        paired = defaultdict(dict)
        for r in rows:
            paired[tuple(r[k] for k in keys)][r["mode"]] = r
        for key, modes in paired.items():
            assert "B2_HMM" in modes and "B3_HMM_Memory" in modes
            by_seed[key[0], key[1], key[2], key[4], metric].append(float(modes["B3_HMM_Memory"][field]) - float(modes["B2_HMM"][field]))
    stats = defaultdict(list)
    with (root / "secondary_by_seed.csv").open("w", newline="", encoding="utf-8") as stream:
        writer = csv.writer(stream)
        writer.writerow(["family", "schedule", "scenario", "seed", "metric", "paired_within_seed_items", "mean_B3_minus_B2"])
        for key, values in sorted(by_seed.items()):
            value = statistics.mean(values)
            writer.writerow([*key, len(values), f"{value:.6f}"])
            stats[key[0], key[1], key[2], key[4]].append(value)
    lines = ["# İkincil ölçütler — betimsel geliştirme analizi", "",
        f"Her seed içinde pencereler ve değişim olayları ortalanır, sonra {seed_count} seed eşit ağırlıkla özetlenir. Pencere/olay sayısı bağımsız n sayılmaz. Bunlar birincil ilk-12-karar ölçütüne ek, keşifsel ölçütlerdir; anlamlılık veya üstünlük kararı verilmez.", "",
        "| Aile | Program | Senaryo | F3 toplam isabet B3−B2 | Değişim sonrası 8 karar isabet oranı farkı |", "|---|---|---|---:|---:|"]
    conditions = sorted({k[:3] for k in stats})
    for key in conditions:
        total = statistics.mean(stats[*key, "F3_total_hits"])
        post = stats.get((*key, "post_change_hit_rate"))
        lines.append(f"| {' | '.join(key)} | {total:+.3f} | {statistics.mean(post):+.4f} |" if post else f"| {' | '.join(key)} | {total:+.3f} | — |")
    lines += ["", "Değişim sonrası oran farkları 0–1 ölçeğindedir; 0.01 fark 1 yüzde puandır. Savaş içi değişim tablosu üç karşılaşmadaki ilgili olayları kapsar. ABC'de görülmeyen C için bilinen strateji değişimi olayı tanımlanmaz; ABC olay ölçütü ilk iki karşılaşmanın olaylarıdır.", "",
        "Negatif ve sıfır farklar da korunur. Tek bir olumlu hücre, tüm oyuncu aileleri veya strateji değişimleri için bellek avantajı olarak yorumlanamaz.", "",
        "## Tanıma doğrulaması", "", "Aşağıdaki sayılar tüm senaryo/pencere/seed olaylarının BETİMSEL sayımlarıdır; bağımsız örnek sayısı değildir. Censored olaylar paydada kalır. Gecikme boş olduğunda sıfır kabul edilmez.", "",
        "| Aile | Program | Yöntem | ≤8 kararda doğrulanan / tüm olay |", "|---|---|---|---:|"]
    groups = defaultdict(list)
    for r in events:
        if r["mode"] in {"B2_HMM", "B3_HMM_Memory"}:
            groups[r["family"], r["schedule"], r["mode"]].append(r)
    for key, rows in sorted(groups.items()):
        lines.append(f"| {' | '.join(key)} | {sum(r['censored']=='0' for r in rows)} / {len(rows)} |")
    lines += ["", "HMM halen elle belirlenen parametrelerle çalışır. Yavaş/geç tepkiler tamamlanmamış kaçınmalar üretebildiğinden gözlemler nötrleşir; bu koşullarda HMM eğitimi ve güven kalibrasyonu sonraki aşamada ayrıca incelenmelidir.", ""]
    (root / "SECONDARY_RESULTS.md").write_text("\n".join(lines), encoding="utf-8")
    print(f"Secondary analysis saved: {root}")


if __name__ == "__main__":
    analyze(Path(sys.argv[1]))
