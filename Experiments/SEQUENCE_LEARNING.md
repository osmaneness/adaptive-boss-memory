# Hareket ve saldırı dizilerinden öğrenme

30 Kasım 2026. Mevcut BossArena'ya eklenen oyuncu modeli ve saldırı hedefleme
katmanı. Yeni Unity projesi oluşturulmadı. HMM, savunma ve ritim aşamaları kendi
sürümlerinin ölçümleri olarak korunur.

## Gözlem ve model

Yedi görünür olay: yaklaşma, uzaklaşma, yakın saldırı hazırlığı, atış hazırlığı,
tamamlanmış sağ/sol/diğer kaçınma. Yaklaşma/uzaklaşma oyuncunun gerçek konum
değişiminden, kaçınma yönü tamamlanmış fiziksel yer değiştirmeden çıkarılır.
Boşluk tuşuna basılması veya botun planladığı yön tek başına gözlem sayılmaz.

SequenceLearner, son 1-3 olay bağlamından sonraki olayı tahmin eden çevrim içi,
değişken dereceli bir Markov olay modelidir. Bağlam başına yedi olay sayımı
tutulur. Her yeni sonuçta ilgili bağlam sayımları 0,88 ile azaltılır. Düzeltilmiş
frekans `(en büyük sayım + 0,25)/(toplam sayım + 7×0,25)` olarak hesaplanır.
Bu, kalibre edilmiş insan davranışı olasılığı değildir.

En uzun uygun bağlamdan başlanır; en az 6 gözlem sayımı, 4 toplam etkin ağırlık
ve 0,72 tahmin puanı gerekir. Uygun değilse daha kısa bağlam denenir veya sistem
çekimser kalır. Son olaydan 2,5 saniye geçmişse etkin dizi kullanılmaz. En fazla
192 bağlam tutulur; en eski kullanılan bağlamlar elenir. Sayımlar ve eşikler
oyuncunun gelecekteki girdilerinden üretilmez.

## Boss nasıl karşılık veriyor?

Sonraki olay sağa kaçınma olarak tahmin edilirse mevcut sağa kaydırılmış alan
saldırısı; sola kaçınma tahmin edilirse mevcut sola kaydırılmış alan saldırısı
aday olur. Adayın bekleme süresi dolmamışsa temel saldırı korunur. Diğer tahmin
türleri bu sürümde saldırıyı değiştirmez. Yönü saldırıya eşleyen mekanik tanımlı;
hangi diziden sonra hangi kaçınma geldiği gözlemlerden öğrenilir.

Hedef mevcut 0,8 saniyelik uyarının başında kilitlenir. Gelecekteki konum okunmaz;
uyarı başladıktan sonra hedef oyuncuya göre yeniden yönlendirilmez. Geometri,
hasar, oyuncu kaçınma süresi ve saldırı beklemeleri mevcut kuralları kullanır.

Temel yöntemin zaten aynı saldırıyı seçtiği durumlarla, örüntü katmanının seçimi
gerçekten değiştirdiği durumlar ayrı sayılır. Tahminin doğru çıkması, saldırının
isabet etmesi ve oyunu kazanmak ayrı ölçütlerdir.

## Bellek

Oyuncu ve savunma profili bazında ayrı `SequencePatterns_v1` JSON dosyası kullanılır.
Tamamlanan görünür olaylardan öğrenilen koşullu sayımlar N ile veya normal
karşılaşma bitişinde saklanır. Yeni karşılaşmada etkin olay geçmişi sıfırlanır;
her eski bağlam en çok 2 örnek ağırlığı ve 2 gözlem sayımıyla geri çağrılır.
Yeni kanıt gerekir. Eski savunma/HMM JSON dosyaları bu katman tarafından yazılmaz.
N sürmekteki oyuncu saldırısını tamamladıktan sonra kayıt ve yeni karşılaşma yapar.
R/F12 yeniden başlatmaları kesilen karşılaşmanın yeni örüntü bilgisini kaydetmez.

## Kontroller ve demo

- F11: örüntüye göre saldırı hedeflemesini aç/kapat. Model iki durumda da görünür
  olayları gözler; bu, yalnız karşı hamlenin katkısını gösterir.
- F12: iki saldırı ardından bossun görünür uyarısına kaçınan kombo oyuncusu.
- P: sağ çıkış / sol çıkış / koşullu sağ-sol / sekiz kombodan sonra tarz değişimi.
- Koşullu tarz: iki yakın saldırı sonrası sağ; atış-yakın saldırı sonrası sol.
- F8 yeni boş örüntü ve savunma profili açar; eski dosyaları silmez.
- N savunma ve örüntü belleğini kaydeder; R kaydetmeden yeniden başlatır.

Kombo demosunda can sabittir. Manuel oyunda F12 ve F6 kapalı olmalıdır.
Manuel denemede iki yakın saldırı yapıp sağa kaçınmayı birkaç kez tekrarla;
soğuk model için aynı bağlamda en az altı gözlem gerekir. Yeterli tekrar, uygun
zaman ve saldırı izni birlikte sağlandığında boss o çıkışı hedefleyebilir.
Oyuncu uyarıya farklı hareketle cevap vererek tahmini bozabilir.

## Ölçümler

18 yeni çekirdek kontrolü; önceki 14 ritim, 11 savunma ve 9 öğrenme kontrolü geçti.
Bellek JSON dönüşümü, sınırlı geri çağırma, alışkanlık değişimi, çekimserlik,
kapasite sınırı ve saldırı izin maskesi doğrulandı.

Olay dizisi geliştirme çalışması: seed 1401-1420; koşullu, yön eşlemesi değişen
ve rastgele çıkış profilleri; her profilde/seed'de 80 sorgu. Aynı gerçekleşmiş
olay dizisi 1 olay ve en çok 3 olay geçmişli modellere verilir. Tahmin sorgusu
gerçek kaçınma modele eklenmeden yapılır. Kapsama, tahmin verilenlerde doğruluk
ve tüm sorgularda doğru yön oranı ayrı raporlanır. Bu bir oyun isabet deneyi değildir.

Canlı oyun pilotu: temel saldırı B0 sabit kurallı, öğrenen hedefleme kapalı/açık;
tepkisel savunma ve ritim kapalı, can sabit. İki oyuncu tarzı ve koşul başına 48
boss kararı. Her koşul yeni sahne ve boş örüntü modeliyle başlar. Oyuncu gerçek
hareket eder ve yalnız tamamlanan kaçınma gözlenir. İki canlı koşu birebir aynı
kare/konum tekrarları değildir; tek pilot insanlara veya bütün stratejilere
genellenmez. Tam sistemin B3 karşılaştırması sonraki değerlendirme konusudur.

Ham kayıtlar, protokol ve kullanılan kaynak kopyaları `Experiments/Sequences/`
ve `Experiments/SequenceCombat/` altındadır. Önceki aşamanın geri dönüş kopyası
`Backups/Sequence_20261130_232158/` klasöründedir.
