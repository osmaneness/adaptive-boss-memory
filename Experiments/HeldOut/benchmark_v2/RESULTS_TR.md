# Dondurulmuş test v2: pencere ablation'ı ve oracle üst sınırı

Sentetik oyuncular; daha önce hiç üretilmemiş 1101–1150 seed'leri. Protokol, model, kod ve bu analiz çalıştırmadan önce SHA256 ile kaydedildi (yerel kayıt, dış ön kayıt değil).

- 7200 koşul, 21600 karşılaşma, 1036800 karar; kural ihlali: 0.
- B4 tanıma penceresi: son 16 gözlem (geliştirme seed'lerinde 1001–1020 seçildi).
- Ölçüt: üçüncü karşılaşmanın ilk 12 kararında isabet oranı. Her seed içinde 4 aile × 3 program eşit ağırlıklı; bağımsız birim 50 seed.
- B5 gerçek oyunda mümkün değildir: simülatörün gerçek strateji etiketini görür. Yalnız üst sınır olarak kullanılır.

## Mutlak isabet oranları (3. karşılaşma, ilk 12 karar)

| Yöntem | ABA | ABC |
|---|---:|---:|
| B0 kural | 22.8 | 44.7 |
| B1 SW-UCB | 35.8 | 35.8 |
| B2 HMM | 35.7 | 35.6 |
| B3 HMM+bellek | 41.5 | 35.5 |
| B4 pencere+bellek | 37.6 | 35.8 |
| B5 oracle+bellek | 42.5 | 35.8 |

## Önceden belirlenmiş karşılaştırmalar (yüzde puan, %95 t aralığı)

| Kod | Senaryo | Karşılaştırma | Fark | %95 aralık | +/− seed | Yorum |
|---|---|---|---:|---:|---:|---|
| C1 | ABA | B3_HMM_Memory - B4_Window_Memory | +3.93 | [+2.63, +5.23] | 40/9 | HMM, aynı bellekle pencere yönteminden daha iyi |
| C2 | ABA | B5_Oracle_Memory - B3_HMM_Memory | +0.93 | [+0.35, +1.51] | 34/14 | Sıfırdan büyük |
| C3 | ABA | B3_HMM_Memory - B2_HMM | +5.88 | [+4.57, +7.18] | 45/4 | Sıfırdan büyük |
| C4 | ABA | B4_Window_Memory - B2_HMM | +1.94 | [+1.43, +2.46] | 40/3 | Sıfırdan büyük |
| C5 | ABA | B5_Oracle_Memory - B2_HMM | +6.81 | [+5.36, +8.25] | 45/5 | Sıfırdan büyük |
| H1 | ABC | B3_HMM_Memory - B2_HMM | -0.07 | [-0.20, +0.06] | 1/3 | Zarar sınırı karşılandı |
| H2 | ABC | B4_Window_Memory - B2_HMM | +0.21 | [-0.04, +0.45] | 3/0 | Zarar sınırı karşılandı |
| H3 | ABC | B5_Oracle_Memory - B2_HMM | +0.21 | [-0.04, +0.45] | 3/0 | Zarar sınırı karşılandı |

B3'ün yakaladığı oracle kazancı payı, (B3−B2)/(B5−B2): 0.86 (betimsel nokta tahmini).

## Yorum kuralları (çalıştırmadan önce sabitlendi)

- C1 birincil: alt sınır > 0 ise HMM katkısı desteklenir; üst sınır < 0 ise pencere daha iyi; aralık tamamen ±2 puan içindeyse pratik eşdeğerlik; diğer durumlar kararsız.
- C2–C5 ikincil ve betimseldir; C3, v1 birincil bulgusunun yeni seed'lerde tekrarıdır.
- H1–H3: ABC'de alt sınır −2 puandan büyükse zarar sınırı karşılanır.
- Aile kırılımları keşifseldir (exploratory_family_contrasts.csv); çoklu karşılaştırma düzeltmesi yoktur.

## Sınırlar

Oyuncular sentetiktir ve önceki politika ailelerini kullanır. İnsanlara, yeni oyunlara veya yeni strateji ailelerine genelleme kanıtı değildir. B4 penceresi geliştirme verisinde seçildi; HMM parametreleri ayrı eğitim seed'lerinde kestirildi.
