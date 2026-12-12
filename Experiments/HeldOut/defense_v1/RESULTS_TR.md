# Dondurulmuş savunma testi v1

Boss'un oyuncu saldırılarına karşı savunması. Sentetik oyuncular; daha önce üretilmemiş 2101–2150 seed'leri. Kod, ayar ve bu analiz çalıştırmadan önce SHA256 ile kaydedildi. Tasarım: Experiments/DEFENSE_MEMORY.md.

- 7200 koşul, 1036800 savunma kararı; kural ihlali 0.
- Ölçüt: 3. karşılaşmanın ilk 12 savunmasında ortalama ödül (1 − alınan hasar / saldırı hasarı, +0,15 başarılı karşı saldırı). Farklar ödül ölçeğinde ×100 (puan).
- Her seed içinde 4 aile × 3 program eşit ağırlıklı; bağımsız birim 50 seed.

## Ortalama ödül (3. karşılaşma, ilk 12 savunma)

| Yöntem | A→B→A | A→B→C | Geri çağırma payı (ABA) |
|---|---:|---:|---:|
| D0 kural (yakına blok, mermiye kaçınma) | 0.772 | 0.634 | %0 |
| D1 öğrenen, belleksiz | 0.452 | 0.483 | %0 |
| D2 öğrenen + HMM sıfırlama | 0.439 | 0.443 | %0 |
| D3 HMM + tarza özgü bellek | 0.535 | 0.493 | %72 |
| D4 oyuncuya özgü tek bellek | 0.703 | 0.725 | %100 |
| D5 oracle + tarza özgü bellek | 0.734 | 0.483 | %85 |

## Önceden belirlenmiş karşılaştırmalar (puan, %95 t aralığı)

| Kod | Senaryo | Karşılaştırma | Fark | %95 aralık | +/− seed | Yorum |
|---|---|---|---:|---:|---:|---|
| C1 | ABA | D3_HMM_ProfileMemory - D2_HMM | +9.61 | [+7.93, +11.30] | 47/3 | Sıfırdan büyük |
| C2 | ABA | D3_HMM_ProfileMemory - D4_PlayerMemory | -16.82 | [-18.97, -14.67] | 1/49 | Sıfırdan küçük |
| C3 | ABA | D5_Oracle_ProfileMemory - D3_HMM_ProfileMemory | +19.86 | [+17.92, +21.80] | 50/0 | Sıfırdan büyük |
| C4 | ABA | D4_PlayerMemory - D2_HMM | +26.43 | [+24.42, +28.45] | 50/0 | Sıfırdan büyük |
| C5 | ABA | D3_HMM_ProfileMemory - D0_Rules | -23.70 | [-25.56, -21.83] | 0/50 | Sıfırdan küçük |
| H1 | ABC | D3_HMM_ProfileMemory - D2_HMM | +5.00 | [+2.69, +7.31] | 38/11 | Zarar sınırı karşılandı |
| H2 | ABC | D4_PlayerMemory - D2_HMM | +28.27 | [+25.70, +30.85] | 50/0 | Zarar sınırı karşılandı |

## Yorum kuralları (çalıştırmadan önce sabitlendi)

- C1 birincil: alt sınır > 0 ise tarza özgü savunma belleği dönüşte kazanç sağlar.
- C2: tarza özgü belleğin, tarz ayırmayan tek oyuncu belleğine (canlı oyundaki mevcut tasarım) göre farkı; işaret önceden öngörülmedi.
- C3: oracle ile fark, tanıma kaybını gösterir. C4, C5 betimsel.
- H1/H2: A→B→C'de alt sınır −2 puandan büyükse zarar sınırı karşılanır.

## Geliştirme pilotunda görülenler (seed 2001–2010, dondurmadan önce)

- Bellek, 3'ten az örnekli hücreleri yok sayınca boss bilinen kötü savunmaları yeniden deniyordu; eşik 1 örneğe indirildi (ağırlık yine en çok 3).
- Pilotta tek oyuncu belleği (D4) tarza özgü bellekten (D3) iyiydi: blok iki tarza karşı da güvenli bir seçenek. D3'ün geride kalmasının olası nedeni 4 gözlemlik tanıma gecikmesidir.
- Kural tabanlı D0, A tarzına karşı en iyi politikaya denk gelir; bu yüzden A karşılaşmalarında yüksek, B'de düşüktür.

## Sınırlar

Sentetik oyuncular ve iki tasarlanmış tarz. Savunma HMM'i eğitilmedi (elle ayarlı pilot parametreleri). Fizik canlı oyunun sabitleriyle yeniden uygulandı; canlı oyunla birebir eşdeğerlik doğrulanmadı.
