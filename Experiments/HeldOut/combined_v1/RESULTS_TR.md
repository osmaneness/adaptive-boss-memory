# Dondurulmuş birleşik boss testi v1

Aynı sentetik oyuncuya karşı boss hem saldırır hem savunur. Seed 2301–2350 (daha önce üretilmedi). Kod, ayar ve bu analiz çalıştırmadan önce SHA256 ile kaydedildi. Tasarım: Experiments/COMBINED_MEMORY.md.

- 9000 koşul, 1296000 tur; kural ihlali 0.
- 3. karşılaşmanın ilk 12 turu. Saldırı: isabet oranı. Savunma: ortalama ödül. Bileşik: ikisinin ortalaması. Farklar ×100 (puan).
- Katmanlar fiziksel olarak etkileşmez; bileşik puanda etkileşimin sıfır olduğu analizde doğrulandı.

## A→B→A

| Hücre | Saldırı isabeti | Savunma ödülü | Bileşik | Yanlış geri çağırma / geri çağırma |
|---|---:|---:|---:|---:|
| Belleksiz boss (B2xD2) | 0.355 | 0.421 | 0.388 | 0/0 |
| Yalnız savunma belleği (B2xD4) | 0.355 | 0.695 | 0.525 | 0/0 |
| Yalnız saldırı belleği (B3xD2) | 0.407 | 0.421 | 0.414 | 1239/19334 |
| Tam bellekli boss (B3xD4) | 0.407 | 0.695 | 0.551 | 1239/19334 |
| Tam bellek + paylaşılan tanıma (B3SxD4) | 0.407 | 0.695 | 0.551 | 716/21566 |

## A→B→C

| Hücre | Saldırı isabeti | Savunma ödülü | Bileşik | Yanlış geri çağırma / geri çağırma |
|---|---:|---:|---:|---:|
| Belleksiz boss (B2xD2) | 0.360 | 0.423 | 0.391 | 0/0 |
| Yalnız savunma belleği (B2xD4) | 0.360 | 0.731 | 0.546 | 0/0 |
| Yalnız saldırı belleği (B3xD2) | 0.353 | 0.423 | 0.388 | 1895/1895 |
| Tam bellekli boss (B3xD4) | 0.353 | 0.731 | 0.542 | 1895/1895 |
| Tam bellek + paylaşılan tanıma (B3SxD4) | 0.333 | 0.731 | 0.532 | 11292/11292 |

## A→B→D

| Hücre | Saldırı isabeti | Savunma ödülü | Bileşik | Yanlış geri çağırma / geri çağırma |
|---|---:|---:|---:|---:|
| Belleksiz boss (B2xD2) | 0.415 | 0.421 | 0.418 | 0/0 |
| Yalnız savunma belleği (B2xD4) | 0.415 | 0.695 | 0.555 | 0/0 |
| Yalnız saldırı belleği (B3xD2) | 0.411 | 0.421 | 0.416 | 12765/12765 |
| Tam bellekli boss (B3xD4) | 0.411 | 0.695 | 0.553 | 12765/12765 |
| Tam bellek + paylaşılan tanıma (B3SxD4) | 0.404 | 0.695 | 0.549 | 18820/18820 |

## Önceden belirlenmiş karşılaştırmalar (puan, %95 t aralığı)

| Kod | Senaryo | Ölçüt | Karşılaştırma | Fark | %95 aralık | +/− seed | Yorum |
|---|---|---|---|---:|---:|---:|---|
| X1 | ABA | attack_early_rate | B3SxD4 - B3xD4 | +0.03 | [-0.67, +0.73] | 21/24 | Sıfırdan ayrışmıyor |
| H1 | ABC | attack_early_rate | B3SxD4 - B2xD4 | -2.71 | [-4.71, -0.70] | 15/33 | Zarar sınırı karşılanmadı |
| H2 | ABD | attack_early_rate | B3SxD4 - B2xD4 | -1.10 | [-2.81, +0.62] | 19/30 | Zarar sınırı karşılanmadı |
| X2 | ABC | attack_early_rate | B3SxD4 - B3xD4 | -2.06 | [-4.10, -0.01] | 15/31 | Sıfırdan küçük |
| X3 | ABD | attack_early_rate | B3SxD4 - B3xD4 | -0.69 | [-1.79, +0.41] | 18/30 | Sıfırdan ayrışmıyor |
| E1 | ABA | combined_early | B3xD4 - B2xD2 | +16.31 | [+15.43, +17.20] | 50/0 | Sıfırdan büyük |
| E2 | ABA | combined_early | B3xD4+B3xD2 - B2xD4+B2xD2 | +2.60 | [+2.09, +3.10] | 48/2 | Sıfırdan büyük |
| E3 | ABA | combined_early | B3xD4+B2xD4 - B3xD2+B2xD2 | +13.72 | [+12.85, +14.58] | 50/0 | Sıfırdan büyük |
| E4 | ABC | combined_early | B3xD4 - B2xD2 | +15.09 | [+13.86, +16.33] | 50/0 | Sıfırdan büyük |
| E5 | ABD | combined_early | B3xD4 - B2xD2 | +13.51 | [+12.33, +14.69] | 50/0 | Sıfırdan büyük |

## Yorum kuralları (çalıştırmadan önce sabitlendi)

- X1 birincil: alt sınır > 0 ise savunma ipuçlarını paylaşmak saldırı tarafında dönüş kazancı sağlar.
- H1/H2: alt sınır −2 puandan büyükse paylaşılan tanıma, belleksiz saldırıya göre zarar sınırını aşmaz.
- E2 saldırı belleğinin, E3 savunma belleğinin bileşik puandaki ana etkisi; E1/E4/E5 tam bellekli boss ile belleksiz boss. Betimsel.

## Geliştirme pilotunda görülenler (seed 2201–2210, dondurmadan önce; ayar değiştirilmedi)

- A→B→A'da B3S − B3 yalnız +0,4 puan; yanlış geri çağırmalar yaklaşık yarıya indi.
- A→B→C'de B3S, B2'den yaklaşık 3 puan geride: rastgele savunma ipuçları HMM'i yanlış güvene itiyor.

## Sınırlar

Sentetik oyuncular. Katmanlar ortak oyuncu üzerinden bağlı, fiziksel etkileşim yok. Saldırı HMM'i savunma ipuçları için uydurulmadı. Savunmada D4 seçimi defense_v1 sonucuna dayanır.
