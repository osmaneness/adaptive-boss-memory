# Öğrenen savunma - 30 Kasım 2026

Mevcut `BossArena` oyununa eklenen bir oynanış uzantısıdır. Yeni Unity projesi
oluşturulmadı. 16 Kasım HMM bağımsız testinin dosyaları değiştirilmedi.

## Öğrenilen bilgi

- Görülebilir oyuncu saldırısının türü: yakın saldırı veya mermi.
- Son saldırılardan üstel ağırlıkla hesaplanan yakın/uzak tercih oranı.
- Aynı saldırı türünün tekrar sayısı.
- Saldırı aralıklarının ortalaması ve değişkenliği. Ritim şu anda ekranda
  açıklayıcı bir ölçüdür; gelecekteki saldırıyı bilme veya önceden savunma garantisi değildir.
- Dört bağlamda savunmaların sonuçları: saldırı türü × tekrarlı/tekrarsız.

## Karar ve fiziksel sonuç

Oyuncu saldırısı artık önce görünür bir hazırlık evresine girer. Boss, hazırlığın
başlamasından 0,16 saniye sonra karar verir. Yakın saldırı 0,34 saniyede, atış
0,28 saniyede başlar. Atış yönü hazırlık başında kilitlenir. Oyuncu her yeni
saldırıda tek bir tamamlanmış savunma sonucu üretir.

Seçenekler: bekleme, fiziksel kaçınma, blok ve uyarılı karşı saldırı.
Kaçınma ışınlanma veya dokunulmazlık vermez; gerçek konum değiştirir. Blok
gelen hasarın %70'ini engeller. Karşı saldırının hedefi kilitlenir ve 0,65 saniye
görünür uyarıdan sonra çözülür; oyuncu konum değiştirerek veya kaçarak kurtulabilir.
Kaçınma ve karşı saldırının bekleme süreleri vardır.

Savunma seçici, bağlama bağlı ve eski sonuçları unutan UCB kullanır.
Her tamamlanmış sonuçta aynı bağlamdaki sayımlar 0,94 ile azaltılır.
Ödül, `1 - alınan hasar / saldırının temel hasarı` değeridir. Başarılı karşı
saldırıya 0,15 eklenir; sonuç [0,1] aralığına kırpılır. Hazır bir savunma başarı
tablosu veya oyuncunun gelecekteki girdileri kullanılmaz. Sistem savunma
başarısını fiziksel isabet sonucundan öğrenir. Soğuk başlangıçta seçenekleri
denemesi nedeniyle boss hemen en iyi savunmayı seçmez.

## Bellek

Oyuncuya ve yeni savunma profiline özel ayrı JSON kullanılır:
`Application.persistentDataPath/ThesisBoss/AdaptiveDefense_v1/`.
Önceki tamamlanmış karşılaşmanın her bağlam/eylem hücresi en çok 2 örnek
ağırlığıyla geri çağrılır. Eski HMM bellek dosyaları bu uzantı tarafından yazılmaz.
Yarım kalan saldırıların sonuçları belleğe eklenmez. N tuşu, tamamlanmış
sonuçlarla bir karşılaşma sınırı oluşturur. R ve F5/F6 yeniden başlatmaları
kesilen karşılaşmanın yeni sonuçlarını kaydetmez.

## Demo

`Assets/Scenes/BossArena.unity` sahnesinde Play:

- J / sol tık: hazırlıklı yakın saldırı.
- K / sağ tık: hazırlıklı, yönü kilitlenen mermi.
- F5: sadece yeni savunma öğrenmesini aç/kapat; karşılaşma yeniden başlar.
  Eski HMM saldırı yöntemi ayrı kalır. Bu tuş bütün yapay zekâyı kapatmaz.
- F6: otomatik demo. Can her karede sabitlenir; kazanma/kaybetme testi değildir.
- F7: otomatik oyuncu tarzı; yakın, uzak, her 9 saniyede değişen tarz.
- F8: eski dosyaları silmeden yeni boş savunma profili aç.
- N: savunma belleğini kaydet ve yeni karşılaşma. Bir saldırı sürüyorsa
  istek sıraya alınır ve sonuç tamamlanınca uygulanır.
- R: yeni sonuçları kaydetmeden karşılaşmayı yeniden başlat.

F7 mevcut karşılaşmada tarz değiştirir; sıfırdan eğitim yapmaz. Ritim ve tür oranı
gibi ölçülerin değişmesini, ardından savunma sonuçlarını gözlemle.

## Doğrulama ve ölçüm

`Thesis/Validate adaptive defense`: 11 çekirdek kontrolü. Birim testindeki yapay
ödül fikstürü oynanış deneyi sonucu değildir. Eski `Thesis/Validate learning core`
kontrolleri de ayrıca çalıştırıldı.

`DefensePilotRunner`, gerçek `BossArena` üzerinde 3 oyuncu tarzı × öğrenme
açık/kapalı koşullarını yürütür. Her koşul yeni boş ödül belleğiyle başlar ve
16 oyuncu saldırısının tamamlanmasını bekler. Gerçek konum, mermi, blok ve hasar
kodları çalışır. Ham sonuçlar `Experiments/AdaptiveDefense/<zaman>/` altındadır.
Can sabittir; eski boss saldırıları her iki koşulda çalışır. Oyuncu boss hareketine
göre mesafesini düzeltir; koşullar aynı hareket kaydının birebir tekrarı değildir.

Bu tek canlı koşu açıklayıcı oynanış pilotudur. Bağımsız seed tekrarları, insan
deneyi, güven aralığı veya nihai tez sonucu değildir. Sonraki iş daha fazla
oyuncu örüntüsü, eşlenik tekrarlı deney ve insan değerlendirmesidir.

## Geri dönüş

Değişiklik öncesi kopya `Backups/AdaptiveDefense_20261130_193710/` altındadır.
`Thesis` klasörü ve o andaki iki proje notunu içerir. Çalışan projeye geri dönmek
için önce Unity'yi durdurup bu kopyayla yeni değişiklikleri karşılaştır.
