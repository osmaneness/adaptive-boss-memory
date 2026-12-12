# Pencere ablation'ı (B4) ve oracle üst sınırı (B5)

Amaç: v1 testinde B3−B2 (bellek) farkı +6,3 puan çıktı, ama B2 ile B1 aynıydı.
Bu yüzden iki soru açık kaldı:

1. Kazancı HMM'nin strateji tanıması mı sağlıyor, yoksa aynı belleği basit bir tanıyıcı da kullanabilir mi? → **B4**
2. B3, kusursuz strateji tanımayla elde edilebilecek kazancın ne kadarını yakalıyor? → **B5**

## Yöntemler

| Kod | Strateji tanıma | Bellek | Not |
|---|---|---|---|
| B3 | Eğitilmiş 2 durumlu HMM, çevrim içi filtre | Var | Ana yöntem |
| B4 | Son N gözlemdeki sağ kaçınma payı, Laplace düzeltmeli: (sağ+1)/(sağ+sol+2) | Aynı | HMM yok |
| B5 | Simülatörün gerçek strateji etiketi, karar öncesi | Aynı | Gerçek oyunda mümkün değil; yalnız üst sınır |

B3, B4 ve B5 aynı SW-UCB'yi (pencere 15), aynı bellek ağırlığı sınırını (en çok 3 sözde gözlem),
aynı %80 güven eşiğini ve aynı pencere sıfırlama kuralını kullanır. Tek fark strateji tanıyıcıdır.
B4/B5 için de en az 4 gözlem ve son 8 gözlemde 3 yönlü kaçınma şartı geçerlidir; B5 bu kanıt
şartlarından muaftır, çünkü stratejiyi ilk karardan bilir. Karışık geçiş bölgesinde (%20–%80) ve
görülmemiş C stratejisinde B5 hiçbir profil iddia etmez (olasılık 0,5), dolayısıyla geri çağırma yapmaz.

Kod: `Assets/Thesis/Scripts/BossLearning.cs` (`WindowEstimator`, `OracleEstimator`),
`BossExperiment.cs` (`modes`, `estimatorWindow`), `Assets/Thesis/Editor/WindowOracleStudy.cs`.
Canlı arenada (F1–F4) yalnız B0–B3 vardır.

## Doğrulama

`Thesis/Window-oracle/Validate`: önceki 9 + 12 çekirdek kontrol, B4/B5 birim kontrolleri
(nötr gözlem, pencere kayması, oracle etiketleri, gerçek etiketin B5 dışına sızmaması, tekrarlanabilirlik,
ilk karşılaşmada geri çağırma olmaması, ortak adillik maskesi) ve **regresyon**: B0–B3'ün
benchmark_v1 kararlarını 48 koşul / 6.912 kararda birebir yeniden üretmesi. 12 Aralık 2026'da geçti.

## B4 pencere seçimi (geliştirme)

Seed 1001–1020, N ∈ {4, 6, 8, 12, 16}. Kural (önceden): B4'ün tüm koşul ve karşılaşmalardaki ortalama
isabet/karar oranı en yüksek olan N; eşitlikte küçük N. v1'deki SW-UCB pencere seçimiyle aynı mantık;
B3−B4 farkını kullanmaz. Seçilen N = 16. Ayrıntı: `HeldOut/benchmark_v2/FROZEN_PROTOCOL.json`.
Not: Birincil ölçütte (ABA 3. karşılaşma ilk 12) geliştirmede en yüksek B4 değeri N = 4'teydi
(%37,3; N = 16'da %36,9). Bu seçim ölçütü değildi; şeffaflık için kaydedildi.

## Dondurulmuş test v2

Seed 1101–1150 (daha önce hiç üretilmedi), 4 aile × 3 program × ABA/ABC × B0–B5 = 7.200 koşul.
Kod/ayar/analiz özetleri çalıştırmadan önce `HeldOut/benchmark_v2/FROZEN_PROTOCOL.json` içine yazıldı.
Birincil: C1 = B3 − B4 (ABA, 3. karşılaşma, ilk 12 karar). Yorum kuralları ve ikincil/zarar ölçütleri
protokol dosyasında ve `RESULTS_TR.md` içinde.

Çalıştırma (Unity kapalıyken):

```powershell
powershell -File Experiments\run_unity_batch.ps1 BatchValidate
python Experiments/freeze_heldout_v2.py
python Experiments/analyze_heldout_v2.py Experiments/HeldOut/benchmark_v2
```

## v2 sonucu ve neden v3 yapıldı

v2'de B3 − B4 = +3,93 puan [+2,63, +5,23] çıktı. Ancak B4, 3. karşılaşmada kararların yalnız %22'sinde
geri çağırma yaptı (B3: %69). B4'ün güven eşiği HMM için seçilmiş %80'de sabitti; Laplace düzeltmeli
pencere oranı bu eşiğe güçlükle ulaşır. Bu yüzden B4'e kendi eşiği de ayarlanarak test tekrarlandı.

## v3: pencere × eşik birlikte ayarlı B4

- Eşik yalnız B4 için ayarlanabilir (`estimatorThreshold`); B2/B3/B5 0,80'de kaldı. Eşik tanıma, pencere sıfırlama ve bellek yazımında birlikte kullanılır.
- Geliştirme ızgarası (seed 1001–1020): pencere {4, 6, 8, 12, 16} × eşik {0,60, 0,65, 0,70, 0,75, 0,80}. Kural aynı: B4'ün tüm koşullardaki ortalama isabeti. Seçilen: **pencere 4, eşik 0,60**.
- Dondurulmuş test: seed 1201–1250, B2/B3/B4, 3.600 koşul. Regresyon: v1'in B0–B3 ve v2'nin B3–B5 kararları birebir yeniden üretildi.
- Bir doğrulama hatası yakalandı ve düzeltildi: ayar dosyasındaki `float` 0,8 değeri 0,80000001 olarak okunup 12/15 = 0,8 gibi sınır durumlarını değiştiriyordu; eşik artık 4 basamağa yuvarlanıyor.

**Sonuç:** B3 − B4 = 0,00 puan [−0,92, +0,92] → pratik olarak eşdeğer. B3 − B2 = +4,94, B4 − B2 = +4,94.
Ayarlanmış B4 geri çağırma sıklığında da B3'e yaklaştı (%66 ve %68). Keşifsel aile kırılımında yalnız
SlowNoisy'de pencere hafifçe önde (−1,7 puan, aralık sıfırı kapsıyor).

**Yorum:** Bu oyunda ve bu sentetik oyuncularda kazancı belleğin kendisi sağlıyor; tanıyıcının HMM ya da
basit pencere olması, kendi ayarı yapıldığında fark etmiyor. v2'deki HMM üstünlüğü eşik kalibrasyonundan
geliyordu. Seçilen B4 ayarı ızgaranın kenarındadır; daha küçük pencere/eşik denenmedi.
Ayrıntı: `HeldOut/benchmark_v3/RESULTS_TR.md`, `FROZEN_PROTOCOL.json`.

## Zor C testi: A→B→D (benchmark_v5)

Önceki A→B→C testinde C dikey kaçıyordu; sağ/sol belleği orada etkisizdi, "zarar yok" sonucu zayıf bir sınavdı.
D, A'nın sağa kaçma alışkanlığını korur (tanıyıcılar onu A sanar), ama A'nın en zayıf olduğu saldırı 0'ı okuyup
sola kaçar ve doğrusal saldırı 3'e karşı aşağı eğilerek açık verir. D, v3 B2 kararlarındaki saldırı × kaçış isabet
tablosundan, ABD sonucu görülmeden tasarlandı (`SimulatedPlayerPolicy.cs`, `baseTruth=-3`).

- v4 (seed 1301–1350) veri üretildikten sonra Unity rapor adımında çöktü (tablo kodu yalnız ABA/ABC varsayıyordu).
  Sonuçlarına bakılmadı; `benchmark_v4/DEVIATION.md`. Kod düzeltildi, aynı tasarım v5 olarak seed 1501–1550 ile koşuldu.
- B2, B3, B4 (v3 ayarı: pencere 4, eşik 0,60), B5. Ölçüt ve −2 puan zarar sınırı önceden sabitlendi.

| | İlk 12 karar | Bütün karşılaşma |
|---|---:|---:|
| B3 − B2 | −0,62 [−2,14, +0,89] | −1,77 [−2,39, −1,15] |
| B4 − B2 | −3,94 [−5,45, −2,44] | −5,76 [−6,39, −5,12] |
| B5 − B2 | +0,29 [+0,05, +0,53] | — |

Önceden konan kurala göre iki yöntem de zarar sınırını **karşılamadı**. B3'ün nokta tahmini küçük (−0,6) ve alt
sınır sınırın hemen ötesinde (−2,14); karşılaşmanın tamamında −1,8 puanlık küçük ama kesin bir zarar var.
Ayarlanmış B4 ise açıkça zarar veriyor (−3,9 / −5,8). İki yöntem D'de aynı sıklıkta geri çağırıyor (%44);
farkın olası açıklaması, 4 gözlemlik pencerenin profil etiketini sık değiştirmesi ve her değişimde SW-UCB
penceresini sıfırlamasıdır (doğrulanmış bir mekanizma değil, ayrıca test edilmedi).

**Yorum:** A→B→A'da eşdeğer olan iki tanıyıcı, yanıltıcı oyuncuda ayrışıyor: B4'ü A→B→A'da HMM'ye yetiştiren
"hızlı ve cesur" ayar, yanlış geri çağırmanın maliyetini büyütüyor. HMM'nin değeri kazançta değil,
yanıltıcı durumlardaki sağlamlıktadır. Bu karşılaştırma tek bir düşmanca oyuncuya dayanır; B4'ün daha
temkinli ayarları (ör. v2'deki pencere 16 / eşik 0,80) bu testte denenmedi.
