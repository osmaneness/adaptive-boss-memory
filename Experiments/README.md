# Kontrollü boss deneyleri

Güncel v2 oyuncu çeşitliliği deneyi için [PLAYER_DIVERSITY.md](PLAYER_DIVERSITY.md).
Aşağıdaki 72 koşullu açıklama ilk pilotun Reference/Stationary alt kümesidir;
güncel varsayılan batch 864 koşul çalıştırır.

Unity'de `Assets/Scenes/BossArena_BatchTest.unity` sahnesini açıp Play'e bas.
Varsayılan pilot: seed 101/102/103 × pencere 5/10/15 × ABA/ABC × B0/B1/B2/B3.
Her koşul üç karşılaşmadan, her karşılaşma 48 karardan oluşur.
Sahne her çalıştırıldığında `Experiments/Development` altında yeni bir klasör açılır.
Yarım kalan koşular `INCOMPLETE.txt`, tamamlananlar `COMPLETE.txt` taşır.
Oynanabilir sahne `Assets/Scenes/BossArena.unity` olarak korunur.

Oyuncu ve boss hareket/isabet kuralları `BossCombatRules.cs` üzerinden paylaşılır.
Simülasyon sabit 1/60 saniye adımlarıyla çalışır; oyuncu konumu kararlar arasında
korunur. Oyuncu saldırı uyarısına gecikmeyle tepki verir, kaçınır ve toparlanmada
bir dinlenme konumuna yürür. Saldırıların sonucu geometrik çarpışmadan çıkar;
saldırı başarısı için önceden hazırlanmış ödül matrisi kullanılmaz.

Bu kontrollü deneyde cana bağlı erken bitiş ve oyuncunun boss'a saldırıları
kapalıdır; amaç sabit 48 boss kararı bütçesinde yöntemlerin isabetini karşılaştırmaktır.
Bu koşul normal oynanabilir sahnenin birebir oyuncu deneyimi testi değildir.

A sağa, B sola kaçınmayı tercih eder. Tercih dağılımı %80 baskın yön,
%13 diğer yön, %7 kaçınmama; ayrıca bağımsız %6 tepki kaçırma olasılığı vardır.
C %80 dikey kaçınma, %10 sağ, %10 sol kullanır. Bu oranlar HMM emisyonları
değildir. Tepki gecikmesi ve toparlanma hedefi ayrıca örneklenir; saldırı türü
tepki gecikmesini etkileyebilir. Oyuncu politikaları el yapımı bir pilot ailesidir,
HMM'nin henüz öğrenilmemiş parametrelerine veya gelecekteki ödüllere erişmez.

Rastgele sayılar seed/karşılaşma/karar/kanal anahtarından türetilir. Böylece bir
yöntemin farklı saldırı seçmesi sonraki rastgele örnekleri kaydırmaz. Konum ve ödül
yöntemlerin eylemlerine bağlı olarak ayrışabilir; bu, etkileşimli karşılaştırmanın parçasıdır.
Bellek her seed/yöntem/pencere/senaryo dizisinin başında boştur, sadece B3'te
önceki tamamlanmış karşılaşmalardan taşınır. Manuel oyun profilleri okunmaz/yazılmaz.

## Çıktılar ve yorum

- `protocol.json`: seed'ler, zaman adımı, karar bütçesi, pilot uyarıları ve kaynak kod özeti.
- `decisions.csv`: her karar için saldırı, öncesi/sonrası posterior, gerçekleşmiş
  kaçınma, isabet, seçim/sonuç zamanları, konumlar ve bellek ağırlığı.
- `fights.csv`: karşılaşma toplamları, ilk 12 karar, bellek çağrıları ve bilinen
  stratejiler için posterior doğruluğu, iki sınıf toplam Brier skoru ve log loss.
- `paired_effects.csv`: üçüncü karşılaşmanın ilk 12 kararında eşlenik B3−B2 isabet
  oranı farkı ve seed düzeyinde %95 Student t aralığı.
- `RESULTS.md`: karşılaştırma tablosu, kapsam ve yorum sınırları.

C için bilinen HMM durum etiketi atanmaz; doğruluk/Brier/log loss boş bırakılır.
C'deki her bellek çağrısı yanlış geri çağırma vekil ölçütüne girer. Bilinen A/B'de
en yüksek karar öncesi posteriora ait profil gerçek durumla karşılaştırılır.
Bu vekil ölçüt, iki profilin tüm karışım ağırlıklarını açıklamaz.

Üç seed ve elle belirlenmiş HMM ile sonuçlar keşifseldir. Üç eşlenik farkın eşit
olduğu satırda t aralığı sıfır genişlikli olabilir; bu, popülasyondaki belirsizliğin
sıfır olduğu anlamına gelmez. Geliştirme verisinden pencere seçildikten sonra ayrı
test seed'leri, HMM eğitim kayıtları ve yeni oyuncu politika aileleri gerekir.

## 15 Kasım 2026 doğrulaması

`20261115_015125_75aa5c` koşusu: 72 koşul, 216 karşılaşma, 10.368 karar.
Kural denetiminde ihlal yok; her karşılaşma yaklaşık 89.95 simülasyon saniyesi.
Çekirdeğin 9 kontrolü ve deneyin 12 kontrolü geçti. CSV'ler ayrıca bağımsız
Python denetiminden geçti: satır sayıları, tamamlanmış gözlem zamanları, minimum
uyarı/sonuç süreleri, ilk karşılaşmada bellek kullanılmaması ve C etiket ayrımı.

ABA dönüşündeki ilk 12 kararın ortalama isabet oranında B3−B2 farkı:
pencere 5 için 0; pencere 10 ve 15 için +0.1111 (11.11 yüzde puan).
Son iki koşulda %95 t aralığı yaklaşık −0.0084 ile +0.2306 arasındadır ve sıfırı içerir.
ABC'nin aynı ilk-12-karar ölçütünde tüm pencerelerde fark 0'dır; tüm karşılaşmanın
eşit olduğu veya yanlış geri çağırmanın imkânsız olduğu sonucu çıkarılamaz.

Tekrar doğrulamak için Unity menüsü: `Thesis > Validate learning core` ve
`Thesis > Validate experiment core`. Aynı seed ile deterministik izler eşleşir;
duvar saati seçim süreleri, klasör adları ve oluşturulma tarihleri değişir.
