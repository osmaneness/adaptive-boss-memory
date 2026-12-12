# Dondurulmuş test v5: yanıltıcı C (A→B→D)

Önceki A→B→C testinde C dikey kaçış yapıyordu; sağ/sol belleği orada büyük ölçüde etkisizdi. Bu testte D, A'nın sağa kaçma alışkanlığını korur (tanıyıcı onu A sanar) ama A'nın en zayıf olduğu sağ hedefli saldırı 0'ı okuyup sola kaçar ve doğrusal saldırı 3'e karşı aşağı eğilerek açık verir. D, saldırı/kaçış isabet tablosundan bilerek düşmanca tasarlandı.

- Seed 1501–1550 (daha önce üretilmedi; v4 rapor adımı çöktüğü için yeni seed'lerle tekrar, bkz. benchmark_v4/DEVIATION.md); 2400 koşul, 345600 karar; kural ihlali 0.
- B4: son 4 gözlem, eşik 0.60 (v3'te seçilen ayar, değiştirilmedi).
- D gerçek etikette "görülmemiş" sayılır; D'de yapılan her geri çağırma yanlıştır. B5 D için profil iddia etmez.

## Mutlak isabet oranları (D karşılaşması)

| Yöntem | İlk 12 karar | Bütün karşılaşma (48) | Geri çağırma payı |
|---|---:|---:|---:|
| B2 HMM (belleksiz) | 41.8 | 44.9 | %0 |
| B3 HMM+bellek | 41.2 | 43.2 | %44 |
| B4 pencere+bellek (ayarlı) | 37.8 | 39.2 | %44 |
| B5 oracle+bellek | 42.1 | 45.3 | %0 |

## Önceden belirlenmiş karşılaştırmalar (yüzde puan, %95 t aralığı, 50 seed)

| Kod | Ölçüt | Karşılaştırma | Fark | %95 aralık | +/− seed | Yorum |
|---|---|---|---:|---:|---:|---|
| H1 | ilk 12 | B3_HMM_Memory - B2_HMM | -0.62 | [-2.14, +0.89] | 21/26 | Zarar sınırı karşılanmadı |
| H2 | ilk 12 | B4_Window_Memory - B2_HMM | -3.94 | [-5.45, -2.44] | 10/39 | Zarar sınırı karşılanmadı |
| F1 | bütün karşılaşma | B3_HMM_Memory - B2_HMM | -1.77 | [-2.39, -1.15] | 9/41 | Sıfırdan küçük |
| F2 | bütün karşılaşma | B4_Window_Memory - B2_HMM | -5.76 | [-6.39, -5.12] | 1/49 | Sıfırdan küçük |
| O1 | ilk 12 | B5_Oracle_Memory - B2_HMM | +0.29 | [+0.05, +0.53] | 6/0 | Sıfırdan büyük |

## Yorum kuralları (çalıştırmadan önce sabitlendi)

- H1/H2 birincil: alt sınır −2 puandan büyükse zarar sınırı karşılanır; değilse bellek bu düşmanca oyuncuda önceden kabul edilen sınırın ötesinde zarar verir. İki sonuç da bulgu olarak raporlanır.
- F1/F2: zararın karşılaşmanın geri kalanında sürüp sürmediğini gösterir (betimsel).
- O1: oracle D'de geri çağırmaz; B2 ile farkı yalnız pencere sıfırlama davranışından gelir (betimsel).
- Aile kırılımları keşifseldir.

## Sınırlar

D tek bir düşmanca tasarımdır ve bilerek belleğin zayıf noktasına göre kurulmuştur; gerçek oyuncuların ne sıklıkla böyle davrandığını göstermez. Sentetik oyuncular; insan verisi yoktur.
