# Tez çerçevesi: oyuncuya özgü saldırı belleği

12 Aralık 2026. 30 Ekim danışman raporunun güncellenmiş çerçevesidir. Sayılar dondurulmuş testlerden
(benchmark_v1, v2, v3) alınmıştır; hepsi sentetik oyuncular üzerindedir.

## 1. Neden çerçeve değişiyor

30 Ekim raporu iki iddiayı birlikte sınıyordu: (a) geçmiş saldırı belleği dönüşte kazanç sağlar,
(b) HMM strateji tanıma için basit yöntemden fazla değer üretir. Üç bağımsız test şunu gösterdi:

- (a) güçlü ve üç kez tekrarlandı.
- (b) desteklenmedi: basit kayan pencere, kendi pencere boyu ve güven eşiği ayarlandığında HMM ile
  pratik olarak eşdeğer çıktı. HMM'nin ilk görünen üstünlüğü (v2) güven eşiğinin HMM için seçilmiş
  olmasından kaynaklanıyordu.

Raporun 3. bölümü zaten "basit kayan pencere aynı düzeyde veya daha başarılı olursa bu sonuç da
kaydedilecektir" diyordu. Bu nedenle değişiklik bir yön değişikliği değil, önceden öngörülmüş
sonuçlardan birinin gerçekleşmesidir.

## 2. Başlık önerileri

1. **Tekrarlayan Oyuncu Stratejilerinde Oyuncuya Özgü Saldırı Belleğinin Adaptif Boss Yapay Zekâsına Etkisi**
2. Adaptif Boss Yapay Zekâsında Kalıcı Saldırı Belleği: HMM ve Kayan Pencere Tabanlı Strateji Tanımanın Karşılaştırılması
3. Oyuncunun Geri Dönen Stratejisini Hatırlayan Boss: Az Gözlemli Savaşlarda Saldırı Belleğinin Etkisi ve Sınırları

Öneri: 1 numara. HMM'yi başlıktan çıkarır ama yöntemden çıkarmaz; ikinci başlık danışman HMM'nin
görünür kalmasını isterse uygundur.

## 3. Araştırma soruları ve mevcut cevaplar

| Soru | Karşılaştırma | Sonuç | Durum |
|---|---|---|---|
| **AS1** Oyuncuya özgü geçmiş saldırı belleği, aynı stratejiye dönüşte ilk kararların isabetini artırır mı? | B3 − B2, A→B→A, 3. karşılaşma ilk 12 karar | v1: +6,35 [+5,55, +7,14]; v2: +5,88 [+4,57, +7,18]; v3: +4,94 [+3,89, +6,00] (puan, %95 t, 50 seed) | Destekleniyor, 3 tekrar |
| **AS2** Kazanç strateji tanıyıcının türüne bağlı mı? | B3 (HMM) − B4 (pencere), aynı bellek | Eşik HMM'ye göre sabitken +3,93 [+2,63, +5,23] (v2); B4'e kendi eşiği ayarlanınca 0,00 [−0,92, +0,92] (v3); yanıltıcı D'de ayarlı B4 B3'ten belirgin biçimde daha fazla zarar verdi (v5) | Dönüş kazancında fark yok; yanıltıcı oyuncuda HMM daha sağlam |
| **AS3** Kusursuz tanımaya göre ne kadar kazanç kaçıyor? | B5 (oracle) − B3 | +0,93 [+0,35, +1,51]; B3 oracle kazancının ~%86'sını yakalıyor (v2) | Tanıma kaybı küçük |
| **AS4** Görülmemiş stratejide yanlış geri çağırma zarar verir mi? | A→B→C (dikey C) ve A→B→D (yanıltıcı D), −2 puan sınırı | C: bütün testlerde sınır karşılandı. D: B3 −0,62 [−2,14, +0,89], bütün karşılaşmada −1,77; ayarlı B4 −3,94 [−5,45, −2,44] | Zararsız C'de destekleniyor; yanıltıcı D'de sınır karşılanmadı: B3'te küçük, B4'te belirgin zarar |
| **AS5** Adillik ve gerçek zamanlılık korunuyor mu? | Kural ihlali, seçim süresi | 3 testte 2.246.400 kararda 0 ihlal; seçim çağrısı p95 < 0,003 ms | Destekleniyor (yalnız seçim çağrısı) |

Hipotez değişikliği: H2 ("HMM pencereden daha güvenilir tanır") yerine
**H2′: Belleğin kazancı, tanıyıcı kendi verisinde ayarlandığında tanıyıcı türüne duyarlı değildir.**
Bu, sonuç görüldükten sonra yazılmış bir yorumdur; tezde öyle belirtilmelidir. Önceden kayıtlı olan,
v3'teki ±2 puan eşdeğerlik kuralıdır.

## 4. Katkı cümlesi (tez özeti için taslak)

> Bu çalışma, 2D bir boss savaşında oyuncuya özgü geçmiş saldırı sonuçlarının, oyuncu daha önce görülen
> bir stratejiye döndüğünde yeniden kullanılmasının etkisini ölçer. Ortak adillik kurallarına bağlı,
> eşlenik ve önceden dondurulmuş üç sentetik testte bellek, belleksiz değişime duyarlı bandit'e göre
> dönüş sonrası ilk 12 kararda isabeti 4,9–6,3 puan artırmış ve kusursuz strateji tanımayla elde
> edilebilecek kazancın yaklaşık %86'sına ulaşmıştır. HMM ve kayan pencere tanıyıcıları, her biri kendi
> güven eşiğiyle ayarlandığında eşdeğer sonuç vermiştir; bu, kazancın kaynağının tanıma yöntemi değil
> belleğin kendisi olduğunu ve tanıyıcılar karşılaştırılırken güven eşiği kalibrasyonunun belirleyici
> olduğunu göstermektedir. Ancak A'yı taklit edip A'nın zayıf noktasını kapatan yanıltıcı bir oyuncuda
> tanıyıcılar ayrışmıştır: HMM tabanlı bellek küçük bir zarar verirken (bütün karşılaşmada −1,8 puan),
> dönüş kazancı için ayarlanmış pencere tanıyıcısı belirgin zarar vermiştir (−5,8 puan). HMM'nin katkısı
> kazançta değil, yanıltıcı durumlardaki sağlamlıktadır.

## 5. Sonuçlar bölümü taslağı

1. Deney düzeni: arena, 5 saldırı, adillik kuralları, 4 sentetik oyuncu ailesi, 3 savaş içi program, A→B→A / A→B→C.
2. Yöntemler: B0 kural, B1 SW-UCB, B2 HMM + SW-UCB, B3 HMM + bellek, B4 pencere + bellek, B5 oracle + bellek.
3. Protokol: eğitim (201–220), geliştirme (101–103, 1001–1020) ve test (901–950, 1101–1150, 1201–1250) seed'lerinin ayrılması; dondurma ve hash kaydı; bağımsız birim = seed.
4. AS1 bellek etkisi: üç testin yan yana tablosu ve grafiği.
5. AS2 tanıyıcı karşılaştırması: v2 ve v3 birlikte. v2 tek başına sunulmaz; eşik kalibrasyonu bulgusu açıkça anlatılır.
6. AS3 oracle üst sınırı.
7. AS4 A→B→C zarar analizi.
8. Keşifsel: aile kırılımı (SlowNoisy'de bellek etkisi zayıf), B0'ın A→B→C'deki yüksek isabeti.
9. AS5 adillik ve süre.

## 6. Sınırlılıklar (tezde yazılacak)

- Bütün sonuçlar sentetik oyunculardır; insan oyuncu çalışması yoktur.
- Testler aynı dört politika ailesini farklı seed'lerle kullanır; yeni oyuncu türlerine genelleme kanıtı değildir.
- A→B→C'deki C stratejisi dikey kaçıştır ve belleği zorlamaz. Bunu kapatmak için yanıltıcı D test edildi (v5); ancak D tek bir, bilerek düşmanca tasarlanmış oyuncudur ve gerçek oyuncuların ne sıklıkla böyle davrandığını göstermez. B4'ün temkinli ayarları D'de denenmedi.
- Seçilen B4 ayarı (pencere 4, eşik 0,60) ızgaranın kenarındadır. B3'ün %80 eşiği yeniden ayarlanmadı.
- Dondurma kayıtları yereldir; dış ön kayıt değildir. Bazı model seçimleri geliştirme sonuçları görüldükten sonra yapılmıştır (FROZEN_PROTOCOL dosyalarında yazılı).
- Kural tabanlı B0, A→B→C'nin üçüncü karşılaşmasında öğrenen yöntemlerden daha yüksek isabet alır (%44,7); bu, C stratejisinin sabit kurala denk gelmesinden kaynaklanır ve açıklanmalıdır.
- Seçim süresi yalnız `Select` çağrısını ölçer; tam oyun döngüsü runtime ölçümü değildir.

## 7. 30 Ekim raporunda değişecek yerler

- Başlık ve özet: HMM'den belleğe kayış.
- 2.5 karşılaştırma tablosu: "Bizim sınayacağımız fark" sütununa tanıyıcıdan bağımsızlık ve eşik kalibrasyonu eklenir.
- 4. bölüm: AS/H tablosu yukarıdaki 3. bölümle değiştirilir.
- 6. bölüm: B4 (ablation) ve B5 (oracle) eklenir; "Ablation" satırı B4 olur.

## 8. Kalan işler

1. **Savunma katmanı** (plan: 2. hafta): oyuncunun saldırılarına karşı öğrenen savunma; aynı bellek fikrinin ikinci bir karar katmanında tekrarı. Tezin "öğrenen boss" tarafını tamamlar ve AS1 bulgusunun genelliğini sınar.
2. Tamamlandı: yanıltıcı D ile A→B→D testi (benchmark_v5). Katkı cümlesine sağlamlık bulgusu eklenmeli.
3. Tez yazımı (4. hafta).

Kaynak dosyalar: `Experiments/HeldOut/benchmark_v1|v2|v3/RESULTS_TR.md`, `Experiments/WINDOW_ORACLE.md`.
