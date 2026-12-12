# Hocaya anlatım ve canlı demo

## Açılış - yaklaşık 30 saniye

“Amacım oyuncunun alışkanlıklarını öğrenip buna göre saldırı ve savunma
davranışını değiştiren bir boss geliştirmek. Önceki prototip kaçınma yönünü
tahmin ederek saldırı seçiyordu. Şimdi oyuncunun saldırı tercihlerini de
izleyen ve aldığı hasara göre savunma seçimini güncelleyen bir katman ekledim.”

## Ne değişti?

“Oyuncunun yakın mı uzak mı saldırdığı, aynı saldırıyı tekrarlaması ve saldırı
aralıkları izleniyor. Bossun bekleme, kaçınma, blok ve karşı saldırı seçenekleri
var. Kararlarının ne kadar hasar önlediğini gerçek oyun geometrisinden ölçüyor.
Başarılı savunmaların seçim puanı, bağlama göre güncelleniyor.”

“Savunma katmanı bağlama bağlı, eski sonuçları unutan UCB kullanıyor. HMM
önceki prototipteki kaçınma yönü kestiriminde kullanılmaya devam ediyor.
İkisi aynı algoritma değildir. Saldırı aralığı tahmini bu sürümde açıklayıcı
telemetridir; önceden saldırı bilme iddiasında bulunmuyorum.”

## Canlı demo - yaklaşık 3 dakika

1. BossArena sahnesini aç, Play'e bas. Sağdaki profil ve savunma panelini göster.
2. F6 ile otomatik oyuncuyu aç. Gerekirse F5 ile savunma öğrenmesini kapat.
   Yakın saldırılarda bossun aldığı hasarı göster. Demo canı sabittir.
3. F5 ile öğrenmeyi aç. Yeni karşılaşmada birkaç savunma denemesini bekle.
   Kaçınma, blok, karşı saldırı ve hasar sayacını göster.
4. F7 ile uzak saldırı tarzına geç. Yakın/uzak tercih oranının değişmesini göster.
   Bir önceki tepkilerin yeni bağlamda otomatik olarak kusursuz olmadığını anlat.
5. Belleği göstermek için saldırı tamamlandıktan sonra N tuşuna bas.
   Yeni karşılaşmada sağ panelde eski savunma karşılaşması sayısını göster.

## Sonuçları anlatırken

Canlı pilot dosyalarından üretilen güncel rapordaki sayıları kullan.
Yeni savunma pilotu tek koşu, her koşul 16 saldırıdır. Tek başına genel başarı
iddiası veya istatistiksel kanıt değildir. Eski HMM çalışmasının A-B-A sonucunu
yeni savunma sisteminin sonucu gibi anlatma.

## “Proje tamamlandı mı?”

“Oynanabilir prototipte hem saldırı seçimi hem öğrenen savunma var. Tezin bütün
değerlendirmeleri tamamlanmadı. Daha çeşitli oyuncu örüntüleri, tekrarlı bağımsız
testler ve insan oyuncularla değerlendirme sonraki aşama.”

## “Bu sadece if-else mi?”

“Saldırıların süreleri, hareket sınırları ve blok kuralları oyun mekaniği olarak
tanımlı. Hangi savunmanın hangi bağlamda iyi olduğu hazır bir tabloda verilmedi.
Seçici bunu tamamlanmış saldırıların hasar sonuçlarından güncelliyor.”

## “Neden seed ve tekrar gerekiyor?”

“Tek bir rastgele koşudaki iyi sonuç şans olabilir. Eşlenik seed'lerle aynı
başlangıç koşullarında farklı yöntemleri karşılaştırır, tekrarlar arasındaki
değişkenliği ölçeriz. Yeni savunma katmanında bu geniş değerlendirme henüz yapılmadı.”
