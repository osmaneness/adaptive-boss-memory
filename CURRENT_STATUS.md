# Tez demosu (12 Aralık 2026)

Builds/OgrenenBoss_TezDemo_20261212/OgrenenBoss_TezDemo.exe, kullanım: aynı klasörde DEMO_KULLANIM.md, ekran görüntüsü demo_ekran.png.
Ayrı sahne (Assets/Scenes/TezDemo.unity, ThesisDemo.cs); eski BossArena sahnesi değişmedi. B3 + D4 (M ile B2 + D2), bot A→B→A.
Başsız duman testi: bellek açıkken A dönüşünde saldırı %67-75 / savunma .90; kapalıyken %17-42 / .46-.69.

# Birleşik boss 2×2 - dondurulmuş test v1 (12 Aralık 2026)

Ayrıntı: Experiments/HeldOut/combined_v1/RESULTS_TR.md, tasarım Experiments/COMBINED_MEMORY.md.
Seed 2301-2350, 9.000 koşul, 1.296.000 tur, 0 ihlal. Saldırı belleği (B2/B3) × savunma belleği (D2/D4), aynı oyuncu.
- A→B→A bileşik puan: belleksiz .388 → tam bellekli .551; E1 +16,3 puan [+15,4, +17,2], 50/50 seed.
  Ana etkiler: savunma belleği +13,7, saldırı belleği +2,6. A→B→C +15,1, A→B→D +13,5 (savunma belleği taşıyor).
- Katmanlar fiziksel etkileşmez; etkileşim tanım gereği sıfır (analizde doğrulandı).
- Paylaşılan tanıma (B3S, savunma ipuçları saldırı HMM'ine): X1 +0,03 [−0,67, +0,73] kazanç yok;
  A→B→C'de B2'ye göre −2,7 [−4,7, −0,7] zarar sınırı aşıldı. Sonuç: tanıyıcıya daha çok kanıt vermek, kanıt seçici
  değilse yanlış güveni artırıyor. Tezde "olumsuz ama öğretici" sonuç olarak yazılacak.

# Savunma katmanı - dondurulmuş test v1 (12 Aralık 2026)

Ayrıntı: Experiments/HeldOut/defense_v1/RESULTS_TR.md, tasarım Experiments/DEFENSE_MEMORY.md.
Seed 2101-2150, 1.036.800 savunma kararı, 0 ihlal. 3. karşılaşma ilk 12 savunma, ortalama ödül (A→B→A):
D0 kural .772, D1 .452, D2 .439, D3 tarza özgü bellek .535, D4 tek oyuncu belleği .703, D5 oracle .734.
- C1 D3−D2 +9,6 puan [+7,9, +11,3]: tarza özgü bellek dönüşte kazandırıyor (birincil hipotez desteklendi).
- C2 D3−D4 −16,8: basit oyuncu belleği daha iyi; C3 D5−D3 +19,9: kayıp HMM tanıma gecikmesinden.
- H1/H2 (A→B→C) zarar yok; ikisi de D2'den iyi.
- D0 en yüksek çünkü kural A tarzının en iyi cevabıyla çakışıyor (tasarım sonucu); A→B→C'de D4 D0'ı geçiyor (.725 vs .634).
- Belleksiz öğrenen 16 hücreyi 12 kararda keşfedemiyor; savunmada bellek olmadan öğrenme kural tabanlıdan kötü.

# Güncel aşama: zor C testi (A→B→D) - 12 Aralık 2026

Yanıltıcı D oyuncusu (A gibi sağa kaçar, A'nın zayıf olduğu saldırı 0'dan sola kaçar), seed 1501–1550:
B3 − B2 ilk 12 karar −0,62 [−2,14, +0,89], bütün karşılaşma −1,77 [−2,39, −1,15];
ayarlı B4 − B2 −3,94 [−5,45, −2,44], bütün karşılaşma −5,76. −2 puan zarar sınırını ikisi de karşılamadı;
B3'ün zararı küçük, B4'ünki belirgin. HMM'nin katkısı kazançta değil sağlamlıkta.
v4 rapor adımında çöktü, sonuçlarına bakılmadı (benchmark_v4/DEVIATION.md). Ayrıntı: Experiments/WINDOW_ORACLE.md.

---

# Güncel aşama: pencere ablation'ı, eşik ayarı ve oracle - 12 Aralık 2026

**Ana sonuç (v3, seed 1201–1250):** B4'e kendi pencere boyu ve güven eşiği ayrıca ayarlanınca
(son 4 gözlem, eşik 0,60) B3 − B4 = 0,00 puan [%95: −0,92, +0,92] → pratik olarak eşdeğer.
Bellek kazancı yine güçlü: B3 − B2 = +4,94 [+3,89, +6,00]; B4 − B2 = +4,94 [+3,79, +6,10].
Yani kazancı strateji tanıyıcının türü değil, belleğin kendisi sağlıyor; HMM'nin v2'deki
üstünlüğü büyük ölçüde güven eşiğinin HMM'ye göre seçilmiş olmasından geliyordu.

v2 (seed 1101–1150, B4 eşiği 0,80'de sabit): B3 − B4 = +3,93 [+2,63, +5,23]; B5 (oracle) − B3 = +0,93;
B3 oracle kazancının ~%86'sını yakalıyor. v2'nin C1 bulgusu v3 ile birlikte raporlanmalı, tek başına değil.
ABC'de bütün yöntemler −2 puan zarar sınırını karşıladı. Seçilen B4 ayarı ızgaranın kenarında (en küçük pencere, en düşük eşik).

Yöntem: Experiments/WINDOW_ORACLE.md · Sonuçlar: Experiments/HeldOut/benchmark_v2/ ve benchmark_v3/RESULTS_TR.md
Geri dönüş kopyaları: Backups/WindowOracle_20261212_135047/, Backups/Threshold_20261212_141252/.

---

# Güncel aşama: hareket ve saldırı örüntüleri - 30 Kasım 2026

Oyuncunun görünür hareket/saldırı olaylarından 1-3 olaylık kısa örüntüler
öğreniliyor. F11 öğrenilen kaçınma yönüne göre saldırı seçimini aç/kapatır.
F12 kombo oyuncusu, P kombo tarzı. Model iki konumda da gözlem yapar;
F11 yalnız karşı hamleyi kapatır. Manuel oyunda F6 ve F12 kapalı olmalı.

52 çekirdek kontrol geçti. 20 seed / 3 profil / 2 modelde 9.600 tahmin sorgusu
bağımsız olarak geçmiş olaylardan yeniden yürütüldü. Canlı pilotta 518 olay,
192 boss seçimi ve 192 fiziksel isabet sonucu denetlendi.

Canlı pilot B0 temel yöntem + örüntü hedeflemesi açık/kapalı; savunma ve ritim
kapalı, can sabit, her koşul 48 boss kararıdır. Sağ çıkış oyuncusunda 16/48 ->
26/48 isabet; 10 gerçek saldırı seçimi değişimi ve 10 ilgili isabet.
Koşullu sağ/sol oyuncusunda 19/48 -> 19/48: model yönleri öğrendi fakat karar
anında çoğunlukla sonraki yakın saldırıyı tahmin etti. Tek olaydan öteye
iki adımlı bakış henüz yok; bu nedenle o tarzda karşı hamle değişmedi.
Bu tek canlı pilot insan veya tam B3 sistemine genelleme kanıtı değildir.

Yöntem: Experiments/SEQUENCE_LEARNING.md
Olay dizisi çalışması: Experiments/Sequences/20261130_203204/
Canlı pilot: Experiments/SequenceCombat/20261130_203445/
Rapor ve anlatım: Reports/20261130/Sequence/

Örüntü belleği oyuncu/profil bazında SequencePatterns_v1 altında. N, savunma
ve örüntü belleğini kaydedip yeni karşılaşma açar. Yeni etkin olay geçmişi
boştur; eski bağlam en fazla iki örnek ağırlığıyla geri çağrılır. F8 yeni boş
örüntü/savunma profili açar; eski dosyaları silmez. R kesilen karşılaşmayı kaydetmez.
Önceki aşama geri dönüş kopyası: Backups/Sequence_20261130_232158/.

---

## Önceki aşamaların tarihsel notları

# Güncel aşama: ritme göre önlem - 30 Kasım 2026

Boss artık geçmişte gözlenen saldırı aralıklarından öğrendiği ritme göre,
saldırı başlamadan fiziksel mesafe açmayı deneyebiliyor. F9 bu katmanı
açar/kapatır; F5 tepkisel öğrenmesi açık olmalı. F10 demo ritmini değiştirir.
En az beş tutarlı aralık gerekir; saldırı gelmezse tahmin bir kez boşa sayılır.
Yeni gerçek saldırı görülmeden aynı varsayımdan hayali tekrar üretilmez.

Yöntem: Experiments/RHYTHM_PREPARATION.md
Pilot: Experiments/Rhythm/20261130_171820/
Yeni rapor ve demo notları: Reports/20261130/Rhythm/

14 yeni ritim + 11 savunma + 9 önceki çekirdek kontrolü geçti.
96 gerçek sahne saldırısı ve 15 fiziksel önlem kaydı denetlendi; tahminler
yalnız geçmiş gözlemlerden yeniden hesaplandı ve saldırıdan önce verildiği doğrulandı.
Tek pilotta hasar (önlem kapalı/açık): düzenli 61,6/44,8; değişen 52,5/45,5;
düzensiz 52,5/59,5. Düzensiz koşulda iki tarafta da önlem üretilmedi.
Birebir eşlenik kare/konum tekrarları yoktur; bu fark ritim katmanına atfedilemez.
Bağımsız tekrarlı veya insan değerlendirmesi değildir.

Savunma v2 belleği ayrı AdaptiveDefense_v2Rhythm alanında. Ritim zamanları
karşılaşmalar arasında saklanmaz; her karşılaşmada yeniden öğrenilir.
Önceki aşama geri dönüş kopyası: Backups/Rhythm_20261130_201248/.

---

## Önceki savunma v1 aşamasının tarihsel notları

# Güncel durum - 30 Kasım 2026

Ana sahne: `Assets/Scenes/BossArena.unity`.
Yeni iş: oyuncunun saldırılarından öğrenen savunma katmanı.
Yöntem ve kontroller: `Experiments/ADAPTIVE_DEFENSE.md`.
Konuşma notları: `Reports/20261130/Sunum_Anlatim_Notlari.md`.
Canlı pilot verileri: `Experiments/AdaptiveDefense/20261130_164352/`.

HMM kaçınma yönü kestirimi ve saldırı seçimi korunuyor. Yeni katman, oyuncunun
görünür saldırı türünü ve tekrar bağlamını izliyor; dört savunma seçeneğinin
hasar sonuçlarını kullanarak indirimli, bağlama bağlı UCB ile öğreniyor.
Kaçınma gerçek hareket; blok hasar azaltma; karşı saldırı kaçınılabilir uyarılı alan.
Ritim tahmini gösteriliyor; şu anda önleyici zamanlama kararına bağlanmış değil.

Yeni katman 11 çekirdek kontrolden, eski çekirdek 9 kontrolden geçti.
Canlı Play Mode'da kare ilerlemesi doğrulandı. Canlı pilot henüz küçük kapsamlıdır;
sonuçlarını eski HMM bağımsız testiyle birleştirip nihai doğrulama olarak sunma.

Yeni savunma belleği eski HMM dosyalarından ayrı, oyuncu ve profil bazındadır.
R/F5/F6 kesilen karşılaşmanın yeni sonuçlarını kaydetmez. N ile tamamlanmış
savunma sonuçları kaydedilerek yeni karşılaşma başlatılır. F8 yeni boş profil açar;
mevcut dosyaları silmez.

F1-F4 eski saldırı yöntemini değiştirir. F5 yalnız yeni savunma öğrenmesini
açıp kapatır. F6 otomatik oyuncu, F7 oyuncu tarzı değişimi içindir. Otomatik demo
canı sabit tutar; tam oyun kazanma/kaybetme değerlendirmesi değildir.

Tez tamamlanmış değildir. Sıradaki araştırma işi, daha çeşitli hareket/saldırı
örüntüleri, savunma seçiminin eşlenik tekrarlı deneyleri ve insan oyuncularda
oynanabilirlik/adillik değerlendirmesidir. Bu sürüm PPO veya derin pekiştirmeli
öğrenme kullanmaz; eski HMM sonuçları yeni savunma katmanını doğrulamaz.

Canlı pilotta alınan hasar (kapalı / açık): yakın 105 / 43,4; uzak 64 / 15,6;
değişen tarz 67 / 26,5. Her koşul 16 tamamlanmış saldırıdır. Altı ham CSV'deki
96 sonucun sayıları ve hasar toplamları bağımsız olarak yeniden toplandı.
JSON'a yazma ve geri çağırma kontrolü geçti. Bu sayılar tek açıklayıcı koşuya aittir.

Geri dönüş kopyası: `Backups/AdaptiveDefense_20261130_193710/`.
