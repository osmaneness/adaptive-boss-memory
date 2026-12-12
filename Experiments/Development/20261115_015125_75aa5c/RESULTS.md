# Kontrollü geliştirme pilota ait sonuçlar

Bu çıktılar elle belirlenmiş HMM ve yalnızca geliştirme seed'leriyle üretilmiştir. Ana deney veya yöntem üstünlüğü kanıtı değildir.

Her yöntem/seed için A-B-A veya A-B-C boyunca üç karşılaşma; karşılaşma başına 48 karar. Ödül fiziksel isabet geometrisinden gelir. Can bitişi ve oyuncu saldırıları bu kontrollü deneyde kapalıdır.

Birincil pilot ölçüt: üçüncü karşılaşmanın ilk 12 kararındaki isabet oranı. Bellek etkisi B3−B2, eşlenik seed farkları üzerinden hesaplanır. C yeni bir dikey kaçınma politikasıdır; C için HMM doğru durum etiketi yoktur.

| Senaryo | Pencere | Yöntem | F3 ilk kararlar isabet oranı | F3 toplam isabet | F3 bellek çağrısı |
|---|---:|---|---:|---:|---:|
| ABA | 5 | B0_Rules | 0.139 | 10.33 | 0.00 |
| ABA | 5 | B1_SWUCB | 0.306 | 17.00 | 0.00 |
| ABA | 5 | B2_HMM | 0.306 | 17.00 | 0.00 |
| ABA | 5 | B3_HMM_Memory | 0.306 | 17.67 | 36.67 |
| ABC | 5 | B0_Rules | 0.556 | 25.67 | 0.00 |
| ABC | 5 | B1_SWUCB | 0.417 | 17.00 | 0.00 |
| ABC | 5 | B2_HMM | 0.417 | 18.00 | 0.00 |
| ABC | 5 | B3_HMM_Memory | 0.417 | 18.00 | 0.00 |
| ABA | 10 | B0_Rules | 0.139 | 10.33 | 0.00 |
| ABA | 10 | B1_SWUCB | 0.333 | 16.67 | 0.00 |
| ABA | 10 | B2_HMM | 0.333 | 17.33 | 0.00 |
| ABA | 10 | B3_HMM_Memory | 0.444 | 21.00 | 38.67 |
| ABC | 10 | B0_Rules | 0.556 | 25.67 | 0.00 |
| ABC | 10 | B1_SWUCB | 0.417 | 17.67 | 0.00 |
| ABC | 10 | B2_HMM | 0.417 | 17.33 | 0.00 |
| ABC | 10 | B3_HMM_Memory | 0.417 | 17.33 | 0.33 |
| ABA | 15 | B0_Rules | 0.139 | 10.33 | 0.00 |
| ABA | 15 | B1_SWUCB | 0.333 | 19.67 | 0.00 |
| ABA | 15 | B2_HMM | 0.333 | 20.00 | 0.00 |
| ABA | 15 | B3_HMM_Memory | 0.444 | 22.33 | 39.33 |
| ABC | 15 | B0_Rules | 0.556 | 25.67 | 0.00 |
| ABC | 15 | B1_SWUCB | 0.417 | 19.67 | 0.00 |
| ABC | 15 | B2_HMM | 0.417 | 18.00 | 0.00 |
| ABC | 15 | B3_HMM_Memory | 0.417 | 18.00 | 0.33 |

| Senaryo | Pencere | Eşlenik n | B3−B2 ilk isabet oranı farkı | %95 t alt | %95 t üst |
|---|---:|---:|---:|---:|---:|
| ABA | 5 | 3 | 0.000000 | 0.000000 | 0.000000 |
| ABA | 10 | 3 | 0.111111 | -0.008417 | 0.230639 |
| ABA | 15 | 3 | 0.111111 | -0.008417 | 0.230639 |
| ABC | 5 | 3 | 0.000000 | 0.000000 | 0.000000 |
| ABC | 10 | 3 | 0.000000 | 0.000000 | 0.000000 |
| ABC | 15 | 3 | 0.000000 | 0.000000 | 0.000000 |

Kural ihlali sayısı: 0. Ortalama seçim süresi: 0.0004 ms; p95: 0.0007 ms. Süreler yalnızca seçim çağrısını kapsar, tüm oyun döngüsünü kapsamaz.

Üç seed ile güven aralıkları keşifseldir; pencere seçimi aynı veride yapılırsa sonuçlar bağımsız test olarak raporlanamaz. HMM yeniden eğitilmedi. Yanlış hatırlama, saldırının tahmini baskın profili ile bilinen strateji etiketi üzerinden bir vekil ölçüttür; iki profilin karışım ağırlıklarını bütünüyle açıklamaz.

Rastgele tepkiler yöntemler arasında seed/fight/decision/channel anahtarıyla eşlenir; konumlar ve ödüller önceki saldırılardan etkilenerek yöntemler arasında ayrışabilir. Gerçek kayıt tekrarından karşı-olgusal ödül türetilmez.

Kaynak SHA256: `2b16161d60b3496e63cd0520ef0ea47b76aa527416b40b8644ec04e4e8a05267`.
