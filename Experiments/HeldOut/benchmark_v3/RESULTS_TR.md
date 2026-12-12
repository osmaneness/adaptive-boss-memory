# Dondurulmuş test v3: ayarlanmış pencere ablation'ı

v2'de B4 yalnız pencere boyu ayarlanmış, güven eşiği HMM için seçilen %80'de tutulmuştu. Bu testte B4'ün pencere boyu ve güven eşiği birlikte geliştirme seed'lerinde ayarlandı; B3 değişmedi.

Sentetik oyuncular; daha önce hiç üretilmemiş 1201–1250 seed'leri. Protokol, model, kod ve bu analiz çalıştırmadan önce SHA256 ile kaydedildi (yerel kayıt, dış ön kayıt değil).

- 3600 koşul, 10800 karşılaşma, 518400 karar; kural ihlali: 0.
- B4: son 4 gözlem, güven eşiği 0.60 (geliştirme seed'leri 1001–1020'de birlikte seçildi). B3 eşiği 0,80.
- Ölçüt: üçüncü karşılaşmanın ilk 12 kararında isabet oranı. Her seed içinde 4 aile × 3 program eşit ağırlıklı; bağımsız birim 50 seed.

## Mutlak isabet oranları (3. karşılaşma, ilk 12 karar)

| Yöntem | ABA | ABC |
|---|---:|---:|
| B2 HMM | 34.1 | 36.6 |
| B3 HMM+bellek | 39.0 | 36.1 |
| B4 pencere+bellek | 39.0 | 35.9 |

## Önceden belirlenmiş karşılaştırmalar (yüzde puan, %95 t aralığı)

| Kod | Senaryo | Karşılaştırma | Fark | %95 aralık | +/− seed | Yorum |
|---|---|---|---:|---:|---:|---|
| C1 | ABA | B3_HMM_Memory - B4_Window_Memory | -0.00 | [-0.92, +0.92] | 20/23 | Pratik olarak eşdeğer (±2 puan içinde) |
| C3 | ABA | B3_HMM_Memory - B2_HMM | +4.94 | [+3.89, +6.00] | 46/4 | Sıfırdan büyük |
| C4 | ABA | B4_Window_Memory - B2_HMM | +4.94 | [+3.79, +6.10] | 47/3 | Sıfırdan büyük |
| H1 | ABC | B3_HMM_Memory - B2_HMM | -0.51 | [-0.98, -0.05] | 1/7 | Zarar sınırı karşılandı |
| H2 | ABC | B4_Window_Memory - B2_HMM | -0.72 | [-1.88, +0.44] | 5/12 | Zarar sınırı karşılandı |

Ayarlanmış B4'ün B3 bellek kazancından aldığı pay, (B4−B2)/(B3−B2): 1.00 (betimsel nokta tahmini).

## Yorum kuralları (çalıştırmadan önce sabitlendi)

- C1 birincil: alt sınır > 0 ise HMM katkısı desteklenir; üst sınır < 0 ise pencere daha iyi; aralık tamamen ±2 puan içindeyse pratik eşdeğerlik; diğer durumlar kararsız.
- C3 ve C4 ikincil ve betimseldir.
- H1–H2: ABC'de alt sınır −2 puandan büyükse zarar sınırı karşılanır.
- Aile kırılımları keşifseldir (exploratory_family_contrasts.csv); çoklu karşılaştırma düzeltmesi yoktur.

## Sınırlar

Oyuncular sentetiktir ve önceki politika ailelerini kullanır. İnsanlara, yeni oyunlara veya yeni strateji ailelerine genelleme kanıtı değildir. B4 penceresi ve eşiği geliştirme verisinde seçildi; HMM parametreleri ayrı eğitim seed'lerinde kestirildi. B3'ün %80 eşiği daha önceki geliştirme aşamasında belirlenmişti ve bu testte yeniden ayarlanmadı.
