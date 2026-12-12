# Ritime göre önceden hazırlık - 30 Kasım 2026

Bu aşama, önceki öğrenen savunma prototipine saldırı başlamadan mesafe açma
davranışı ekler. Yeni proje oluşturulmadı. Eski 96 saldırılık savunma pilotu ve
HMM bağımsız deneyleri kendi sürümlerinin sonuçları olarak korunur.

## Tahminci neyi görüyor?

`AttackRhythm`, yalnızca başlamış ve görünür hâle gelmiş oyuncu saldırılarının
zaman damgalarını alır. Klavye girdisi, saldırı niyeti, demo takvimi, seed veya
gelecekteki saldırı türü tahminciye verilmez. Gözlem aralığı ortalaması en son
altı aralıktan hesaplanır; en az beş aralık gerekir. Bu geçmiş zamanlara dayalı
kısa ufuklu bir tahmindir; oyuncunun kesin olarak ne yapacağını bilmez.

Aralıkların değişim katsayısı en çok 0,12 olduğunda ve ortalama en az 1,25 sn
olduğunda ritim hazır sayılır. Bunlar tasarım eşikleridir, öğrenilmiş parametre
veya kalibre edilmiş olasılık değildir. Daha hızlı saldırılarda mevcut sonuç
evresi bitmediği için yeni bir önlem başlatılmayabilir.

## Boss ne yapıyor?

Yakın saldırı tercihi %65'in üzerindeyse, oyuncu uygun mesafedeyse ve ortak
kaçınma bekleme süresi dolmuşsa, tahmini saldırıdan 0,28 ile 0,04 saniye önce
tek bir fiziksel geri adım atabilir. Hareket 0,24 saniye sürer; mevcut kaçınmayla
aynı 7 birim/sn hareketi ve 1,05 sn bekleme süresini paylaşır. Dokunulmazlık
veya ışınlanma verilmez. Yeni saldırı hazırlığı başlamışsa bu önlem başlatılmaz.

Görünür saldırı başlangıçları, o karedeki önlem kararından önce işlenir. Böylece
aynı karede başlayan saldırıya verilmiş tepki geçmişe dönük tahmin diye sayılmaz.

## Yanlış tahmin ve ritim değişimi

Her gözlenen saldırıdan sonra yalnız bir tahmin kullanılabilir. Beklenen zamandan
0,20 sn sonra saldırı gelmediyse tahmin boşa sayılır. Yeni bir gerçek saldırı
gözlenene kadar aynı varsayımdan tekrar tekrar kaçınma üretilmez. Oyuncu bir anda
aralığı eski ortalamanın 1,35 katından fazla uzatır veya 0,70 katından kısa tutarsa
eski aralık penceresi bırakılır. Yeni ritim için yeniden yeterli gözlem gerekir.

Zamanında sayılan tahmin, yeni saldırının beklenen zamana ±0,20 sn içinde
başlamasıdır. Bu, saldırıdan kaçınıldığı anlamına gelmez. Hasar ve hasarsız sonuç
ayrıca gerçek geometriden ölçülür. Yanlış bir önlem bekleme süresini tükettiği
için sonraki tepkisel kaçınmayı da sınırlayabilir.

Ön hazırlığın ilişkili olduğu bir saldırının hasarsız sonucunu, sonradan seçilen
tepkisel UCB eylemine ödül diye yazmıyoruz. Son 0,9 saniyede fiziksel önlem
başlatılmış saldırılarda tepkisel UCB güncellemesi atlanır; sonuç telemetride
korunur. Bu, değerlendirilen yeni politikanın açık bir parçasıdır.

## Kullanım

- F5: tepkisel savunma öğrenmesi. Önlem için bunun da açık olması gerekir.
- F9: ritme göre önlem açık/kapalı. Öğrenilmiş ritmi sıfırlamaz.
- F6: otomatik demo. Yeni sürümün varsayılan düzenli aralığı 2,5 sn.
- F7: oyuncunun yakın/uzak/değişen saldırı türü.
- F10: düzenli / sekizinci saldırı sonrası 3,8 sn'ye değişen / düzensiz demo ritmi.
- N: sürmekteki saldırıyı tamamladıktan sonra savunma belleğini kaydet ve yeni
  karşılaşma başlat. Ritim zamanları her yeni karşılaşmada sıfırdan öğrenilir.

Yeni sürüm `AdaptiveDefense_v2Rhythm` altında ayrı savunma belleği ve günlük
kullanır. Eski v1 bellek dosyaları değiştirilmez. HMM saldırı belleği ayrıdır.
Ritmin karşılaşmalar arası saklanması bu aşamada uygulanmadı.

## Doğrulama

`Thesis/Validate attack rhythm`: 14 çekirdek kontrolü. Bunlar soğuk başlangıç,
yeterli veri, önceden verilen tahmin, tek önlem, geciken saldırı, hayali tekrar
engeli, ritim değişiminde bırakma, yeni ritmi öğrenme, düzensizlikte çekimserlik
ve geçersiz zaman damgalarını kapsar. Önceki 11 savunma ve 9 öğrenme kontrolü
ayrıca geçti. Birim testleri oynanış başarı oranı olarak sunulmaz.

`RhythmPilotRunner` gerçek BossArena üzerinde üç ritim × önlem açık/kapalı,
koşul başına 16 tamamlanmış yakın saldırı uygular. Tepkisel öğrenme iki koşulda
da açıktır; her koşul yeni sahne ve boş savunma belleğiyle başlar. Oyuncu bossun
hareketine göre mesafesini düzeltir. Dolayısıyla iki koşul birebir aynı konum
kaydının tekrarları değildir. Can sabit, nominal takvim aynıdır. Bu küçük canlı
pilot, bağımsız seed tekrarları veya insan oyunculara genelleme kanıtı değildir.

Ham saldırı ve tahmin günlükleri, protokol ve o koşuda çalışan kaynak kopyaları
`Experiments/Rhythm/<zaman>/` altındadır. Pilot tamamlanmadan INCOMPLETE dosyası
silinmez. Eski deneyin sonuçları bu yeni katmanı doğruluyor diye sunulmaz.
