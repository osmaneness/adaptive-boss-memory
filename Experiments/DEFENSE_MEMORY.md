# Savunma tarafında oyuncuya özgü bellek (tasarım) - 12 Aralık 2026

Amaç: saldırı tarafında gösterilen bellek etkisinin ikinci bir karar katmanında, boss'un oyuncunun
saldırılarına karşı savunmasında da görülüp görülmediğini sınamak. Böylece "öğrenen boss" iki yönlü olur.

## Neden yeni simülatör

Canlı `BossArenaDefense` fiziği `Time.deltaTime` ile oyun döngüsüne bağlıdır; seed'li eşlenik tekrar yapılamaz.
`DefenseExperiment` aynı kuralları sabit adımla (1/60 sn) yeniden uygular. Sabitler canlı oyundan alınmıştır:
boss tepkisi 0,16 sn; yakın saldırı 0,34 sn'de, menzil 2,1, hasar 7; mermi 0,28 sn'de, hız 11, isabet yarıçapı 0,9,
hasar 4; blok 1,1 sn boyunca hasarın %70'ini keser; kaçınma 0,27 sn × 7 birim/sn (yakına karşı uzağa, mermiye karşı
yana); karşı saldırı 0,65 sn uyarılı, yarıçap 1,2 + oyuncu yarıçapı, hasar 5. Ödül canlı oyundaki gibi
`1 − alınan hasar / saldırının hasarı` (+0,15 başarılı karşı saldırı), [0, 1] aralığına kırpılır.

## Gizli oyuncu tarzları

Görünen saldırı türü (yakın/mermi) iki tarzda da %50/%50'dir; tarz yalnız davranıştan anlaşılır.

| | Yakın saldırıda | Mermide | En iyi savunma |
|---|---|---|---|
| A "üstüne gelen" | Hazırlık sırasında boss'a doğru atılır | Doğrudan boss'a nişan alır | Yakın: blok; mermi: kaçınma |
| B "temkinli / önden nişan" | Yerinde kalır, sonra geri çekilir | Boss'un kaçacağı yana önden nişan alır | Yakın: kaçınma; mermi: bekle veya blok |

Yani aynı görünen saldırıya karşı en iyi savunma tarza göre değişir; bu, saldırı tarafındaki
"aynı saldırı, farklı kaçınma alışkanlığı" yapısının karşılığıdır. Oyuncu aileleri (Reference, FastConsistent,
SlowNoisy, AttackAware) aynı tercih/karşı tercih oranlarıyla tarzına uyar. C (A→B→C) her saldırıda rastgele
A ya da B gibi davranır ve "görülmemiş" sayılır.

Tanıma gözlemi (saldırı bittikten sonra, savunmadan bağımsız): yakın saldırıda atılma (+1, A) veya geri çekilme
(−1, B); mermide nişanın boss'a uzaklığı küçükse +1 (A), büyükse −1 (B); aksi hâlde nötr.

## Yöntemler

| Kod | Öğrenme | Strateji tanıma | Bellek | Saldırı tarafındaki karşılığı |
|---|---|---|---|---|
| D0 | Yok: yakına blok, mermiye kaçınma | — | — | B0 |
| D1 | İndirimli bağlamsal UCB (canlı oyundaki öğrenici) | — | — | B1 |
| D2 | D1 + tanınan tarz değişiminde sıfırlama | HMM (elle ayarlı pilot parametreleri) | — | B2 |
| D3 | D2 + tarza özgü geçmiş savunma sonuçları | HMM | Tarza özgü | B3 |
| D4 | D1 + oyuncuya özgü tek bellek (canlı oyundaki mevcut tasarım) | — | Tek profil | — |
| D5 | D3 ile aynı, tarz etiketi simülatörden | Oracle | Tarza özgü | B5 |

Bellek kuralları B3 ile aynıdır: en az 4 gözlem, %80 güven, son 8 gözlemde 3 yönlü kanıt, hücre başına en az 3 eski
örnek, hücre başına en çok 3 sözde gözlem. Fark: 16 bağlam/eylem hücresi olduğu için geçmiş örnekler keşif şartını
karşılar (saldırı tarafında 5 eylemin her biri pencerede bir kez denenmek zorundaydı). Bu, 12 kararda 16 hücreyi
keşfetmenin imkânsız olmasından kaynaklanan bilinçli bir tasarım farkıdır.

## Ölçütler (dondurmadan önce kesinleştirilecek)

- Birincil: A→B→A, 3. karşılaşmanın ilk 12 savunmasında ortalama ödül; D3 − D2.
- İkincil: D3 − D4 (tarza özgü bellek, tek belleğe karşı), D5 − D3, D3 − D1.
- Zarar: A→B→C'de D3/D4 − D2, alt sınır > −2 puan (ödül ölçeğinde 0,02).
- Bağımsız birim 50 seed; aile × program her seed içinde eşit ağırlıklı.

Seed'ler: geliştirme pilotu 2001–2010 (yalnız tasarımın çalıştığını görmek için), test 2101–2150.
